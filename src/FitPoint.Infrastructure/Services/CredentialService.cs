using FitPoint.Application.Common;
using FitPoint.Application.Features.Credentials;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>Verwaltet Zugangsdaten. Das Client-Secret wird verschlüsselt gespeichert und nie an die Oberfläche zurückgegeben.</summary>
internal sealed class CredentialService(
    FitPointDbContext db,
    IValidator<SaveCredentialRequest> validator,
    ISecretProtector protector,
    TimeProvider clock,
    ILogger<CredentialService> logger) : ICredentialService
{
    public async Task<IReadOnlyList<CredentialDto>> ListAsync(CancellationToken ct) =>
        await db.Credentials
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CredentialDto(
                c.Id, c.Name, c.Environment, c.ClientId, db.DeliveryPoints.Count(d => d.CredentialId == c.Id), c.CreatedAt))
            .ToListAsync(ct);

    public async Task<Result<CredentialDto>> CreateAsync(SaveCredentialRequest request, CancellationToken ct)
    {
        if (await ValidateAsync(request, id: null, ct) is { } error)
        {
            return error;
        }

        if (string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            return ValidationErrors.Field("clientSecret", "Bitte das Client-Secret angeben.");
        }

        FitConnectCredential credential = new()
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            Environment = request.Environment,
            ClientId = request.ClientId.Trim(),
            ProtectedClientSecret = protector.Protect(request.ClientSecret),
            CreatedAt = clock.GetUtcNow(),
        };
        db.Credentials.Add(credential);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Zugangsdaten {CredentialId} ({Environment}) angelegt", credential.Id, credential.Environment);
        return ToDto(credential, deliveryPointCount: 0);
    }

    public async Task<Result<CredentialDto>> UpdateAsync(Guid id, SaveCredentialRequest request, CancellationToken ct)
    {
        FitConnectCredential? credential = await db.Credentials.FindAsync([id], ct);
        if (credential is null)
        {
            return NotFound();
        }

        if (await ValidateAsync(request, id, ct) is { } error)
        {
            return error;
        }

        credential.Name = request.Name.Trim();
        credential.Environment = request.Environment;
        credential.ClientId = request.ClientId.Trim();
        // Leer heißt unverändert: Die Oberfläche kennt das gespeicherte Secret nicht.
        if (!string.IsNullOrWhiteSpace(request.ClientSecret))
        {
            credential.ProtectedClientSecret = protector.Protect(request.ClientSecret);
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Zugangsdaten {CredentialId} geändert", id);

        int count = await db.DeliveryPoints.CountAsync(d => d.CredentialId == id, ct);
        return ToDto(credential, count);
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct)
    {
        FitConnectCredential? credential = await db.Credentials.FindAsync([id], ct);
        if (credential is null)
        {
            return NotFound();
        }

        if (await db.DeliveryPoints.AnyAsync(d => d.CredentialId == id, ct))
        {
            return Error.Conflict("credential-in-use", "Die Zugangsdaten werden von Zustellpunkten verwendet und können nicht gelöscht werden.");
        }

        db.Credentials.Remove(credential);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Zugangsdaten {CredentialId} gelöscht", id);
        return null;
    }

    private async Task<Error?> ValidateAsync(SaveCredentialRequest request, Guid? id, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Zugangsdaten sind ungültig.");
        }

        string name = request.Name.Trim();
        bool duplicate = await db.Credentials.AnyAsync(
            c => c.Id != id && c.Name == name && c.Environment == request.Environment, ct);
        return duplicate
            ? Error.Conflict("credential-exists", "Für diese Umgebung gibt es bereits Zugangsdaten mit diesem Namen.")
            : null;
    }

    private static CredentialDto ToDto(FitConnectCredential c, int deliveryPointCount) =>
        new(c.Id, c.Name, c.Environment, c.ClientId, deliveryPointCount, c.CreatedAt);

    private static Error NotFound() => Error.NotFound("credential-not-found", "Die Zugangsdaten wurden nicht gefunden.");
}
