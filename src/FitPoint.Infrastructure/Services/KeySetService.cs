using FitPoint.Application.Common;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.KeySets;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using FitPoint.Infrastructure.Security;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class KeySetService(
    FitPointDbContext db,
    IValidator<CreateKeySetRequest> validator,
    ISecretProtector protector,
    IDeliveryPointService deliveryPoints,
    TimeProvider clock,
    ILogger<KeySetService> logger) : IKeySetService
{
    private const int CertificateYears = 2;

    public async Task<IReadOnlyList<KeySetDto>> ListAsync(CancellationToken ct) =>
        await db.KeySets.AsNoTracking()
            .OrderByDescending(k => k.CreatedAt)
            .Select(k => new KeySetDto(
                k.Id,
                k.Name,
                k.CreatedAt,
                k.CertificatesValidUntil,
                new PublicKeyDto(k.EncryptionPublicJwk, k.EncryptionCertificatePem),
                new PublicKeyDto(k.SignaturePublicJwk, k.SignatureCertificatePem)))
            .ToListAsync(ct);

    public async Task<Result<KeySetDto>> CreateAsync(CreateKeySetRequest request, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Angaben sind ungültig.");
        }

        string name = request.Name.Trim();
        DateTimeOffset now = clock.GetUtcNow();
        DateTimeOffset from = now.AddMinutes(-5); // Toleranz für abweichende Uhren
        DateTimeOffset until = now.AddYears(CertificateYears);

        // 4096 Bit zu erzeugen dauert Sekunden; beide Schlüssel parallel und außerhalb des Request-Threads.
        Task<GeneratedKey> encryptionTask = Task.Run(
            () => FitConnectKeyFactory.CreateEncryptionKey(name, request.Organization, from, until), ct);
        Task<GeneratedKey> signatureTask = Task.Run(
            () => FitConnectKeyFactory.CreateSignatureKey(name, request.Organization, from, until), ct);
        GeneratedKey encryption = await encryptionTask;
        GeneratedKey signature = await signatureTask;

        KeySet keySet = new()
        {
            Id = Guid.CreateVersion7(),
            Name = name,
            CertificatesValidUntil = until,
            EncryptionPublicJwk = encryption.PublicJwk,
            EncryptionCertificatePem = encryption.CertificatePem,
            ProtectedDecryptionJwk = protector.Protect(encryption.PrivateJwk),
            SignaturePublicJwk = signature.PublicJwk,
            SignatureCertificatePem = signature.CertificatePem,
            ProtectedSignatureJwk = protector.Protect(signature.PrivateJwk),
            CreatedAt = now,
        };
        db.KeySets.Add(keySet);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Schlüsselsatz {KeySetId} erzeugt", keySet.Id);

        return new KeySetDto(
            keySet.Id,
            keySet.Name,
            keySet.CreatedAt,
            keySet.CertificatesValidUntil,
            new PublicKeyDto(keySet.EncryptionPublicJwk, keySet.EncryptionCertificatePem),
            new PublicKeyDto(keySet.SignaturePublicJwk, keySet.SignatureCertificatePem));
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct)
    {
        if (await db.KeySets.FindAsync([id], ct) is not { } keySet)
        {
            return NotFound();
        }

        db.KeySets.Remove(keySet);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Schlüsselsatz {KeySetId} gelöscht", id);
        return null;
    }

    public async Task<Result<DeliveryPointDetailsDto>> CreateDeliveryPointAsync(
        Guid id, CreateDeliveryPointFromKeySetRequest request, CancellationToken ct)
    {
        if (await db.KeySets.FindAsync([id], ct) is not { } keySet)
        {
            return NotFound();
        }

        // Alles oder nichts: kein Zustellpunkt ohne Schlüssel, kein gelöschter Schlüsselsatz ohne Zustellpunkt.
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(ct);
        Result<DeliveryPointDetailsDto> result = await deliveryPoints.CreateAsync(
            new SaveDeliveryPointRequest(
                request.Name, request.DestinationId, DeliveryPointType.Administration, request.CredentialId, IsActive: true),
            ct);
        if (!result.IsSuccess)
        {
            return result;
        }

        result = await HandOverKeysAsync(keySet, result.Value!.Id, ct);
        if (result.IsSuccess)
        {
            await transaction.CommitAsync(ct);
        }

        return result;
    }

    public async Task<Result<DeliveryPointDetailsDto>> AssignAsync(Guid id, Guid deliveryPointId, CancellationToken ct)
    {
        if (await db.KeySets.FindAsync([id], ct) is not { } keySet)
        {
            return NotFound();
        }

        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync(ct);
        Result<DeliveryPointDetailsDto> result = await HandOverKeysAsync(keySet, deliveryPointId, ct);
        if (result.IsSuccess)
        {
            await transaction.CommitAsync(ct);
        }

        return result;
    }

    /// <summary>Hinterlegt beide Schlüssel am Zustellpunkt und entfernt den Schlüsselsatz. Nur innerhalb einer Transaktion aufrufen.</summary>
    private async Task<Result<DeliveryPointDetailsDto>> HandOverKeysAsync(KeySet keySet, Guid deliveryPointId, CancellationToken ct)
    {
        Result<DeliveryPointDetailsDto> result = await deliveryPoints.AddKeyAsync(
            deliveryPointId,
            new AddKeyRequest(
                KeyPurpose.Decryption, protector.Unprotect(keySet.ProtectedDecryptionJwk), keySet.CertificatesValidUntil),
            ct);
        if (result.IsSuccess)
        {
            result = await deliveryPoints.AddKeyAsync(
                deliveryPointId,
                new AddKeyRequest(
                    KeyPurpose.Signature, protector.Unprotect(keySet.ProtectedSignatureJwk), keySet.CertificatesValidUntil),
                ct);
        }

        if (!result.IsSuccess)
        {
            return result;
        }

        db.KeySets.Remove(keySet);
        await db.SaveChangesAsync(ct);
        return result;
    }

    private static Error NotFound() => Error.NotFound("key-set-not-found", "Der Schlüsselsatz wurde nicht gefunden.");
}
