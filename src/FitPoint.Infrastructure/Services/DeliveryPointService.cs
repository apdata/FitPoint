using FitPoint.Application.Common;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class DeliveryPointService(
    FitPointDbContext db,
    IValidator<SaveDeliveryPointRequest> validator,
    ISecretProtector protector,
    FitConnectConnectionLoader connectionLoader,
    IFitConnectGateway gateway,
    TimeProvider clock,
    ILogger<DeliveryPointService> logger) : IDeliveryPointService
{
    public async Task<IReadOnlyList<DeliveryPointListItemDto>> ListAsync(string? search, bool includeInactive, CancellationToken ct)
    {
        IQueryable<DeliveryPoint> query = db.DeliveryPoints.AsNoTracking();
        if (!includeInactive)
        {
            query = query.Where(d => d.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(d => d.Name.ToLower().Contains(term) || d.DestinationId.ToString().ToLower().Contains(term));
        }

        return await query
            .OrderBy(d => d.Name)
            .Select(d => new DeliveryPointListItemDto(
                d.Id,
                d.Name,
                d.DestinationId,
                d.Type,
                d.Credential!.Name,
                d.Credential.Environment,
                d.IsActive,
                d.LastSuccessfulSyncAt,
                d.LastSyncError,
                d.Keys.Count(k => k.Purpose == KeyPurpose.Decryption),
                d.Keys.Any(k => k.Purpose == KeyPurpose.Signature)))
            .ToListAsync(ct);
    }

    public async Task<Result<DeliveryPointDetailsDto>> GetAsync(Guid id, CancellationToken ct) =>
        await LoadDetailsAsync(id, ct) is { } details ? details : NotFound();

    public async Task<Result<DeliveryPointDetailsDto>> CreateAsync(SaveDeliveryPointRequest request, CancellationToken ct)
    {
        if (await ValidateAsync(request, id: null, ct) is { } error)
        {
            return error;
        }

        DeliveryPoint deliveryPoint = new()
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            CreatedAt = clock.GetUtcNow(),
        };
        Apply(deliveryPoint, request);
        db.DeliveryPoints.Add(deliveryPoint);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Zustellpunkt {DeliveryPointId} für Destination {DestinationId} angelegt", deliveryPoint.Id, deliveryPoint.DestinationId);
        return (await LoadDetailsAsync(deliveryPoint.Id, ct))!;
    }

    public async Task<Result<DeliveryPointDetailsDto>> UpdateAsync(Guid id, SaveDeliveryPointRequest request, CancellationToken ct)
    {
        DeliveryPoint? deliveryPoint = await db.DeliveryPoints.FindAsync([id], ct);
        if (deliveryPoint is null)
        {
            return NotFound();
        }

        if (await ValidateAsync(request, id, ct) is { } error)
        {
            return error;
        }

        if (request.Type != deliveryPoint.Type && await db.DeliveryPointKeys.AnyAsync(k => k.DeliveryPointId == id, ct))
        {
            return Error.Conflict("delivery-point-has-keys", "Der Typ kann nicht geändert werden, solange Schlüssel hinterlegt sind.");
        }

        Apply(deliveryPoint, request);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Zustellpunkt {DeliveryPointId} geändert (aktiv: {IsActive})", id, deliveryPoint.IsActive);
        return (await LoadDetailsAsync(id, ct))!;
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct)
    {
        DeliveryPoint? deliveryPoint = await db.DeliveryPoints.FindAsync([id], ct);
        if (deliveryPoint is null)
        {
            return NotFound();
        }

        if (await db.Messages.AnyAsync(m => m.DeliveryPointId == id, ct))
        {
            return Error.Conflict(
                "delivery-point-in-use", "Zum Zustellpunkt gibt es Nachrichten. Er kann nur deaktiviert, nicht gelöscht werden.");
        }

        db.DeliveryPoints.Remove(deliveryPoint);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Zustellpunkt {DeliveryPointId} gelöscht", id);
        return null;
    }

    public async Task<Result<DeliveryPointDetailsDto>> AddKeyAsync(Guid id, AddKeyRequest request, CancellationToken ct)
    {
        DeliveryPoint? deliveryPoint = await db.DeliveryPoints.Include(d => d.Keys).FirstOrDefaultAsync(d => d.Id == id, ct);
        if (deliveryPoint is null)
        {
            return NotFound();
        }

        if (deliveryPoint.Type != DeliveryPointType.Administration)
        {
            return Error.Unprocessable("keys-not-supported", "Schlüssel werden nur für Verwaltungs-Zustellpunkte (Typ A) hinterlegt.");
        }

        if (!Enum.IsDefined(request.Purpose))
        {
            return ValidationErrors.Field("purpose", "Unbekannter Verwendungszweck.");
        }

        (string? keyId, string? problem) = PrivateJwk.Inspect(request.Jwk);
        if (keyId is null)
        {
            return ValidationErrors.Field("jwk", problem!);
        }

        if (deliveryPoint.Keys.Any(k => k.KeyId == keyId))
        {
            return Error.Conflict("key-exists", $"Ein Schlüssel mit der ID \"{keyId}\" ist bereits hinterlegt.");
        }

        // Es gibt genau einen Signaturschlüssel; ein neuer ersetzt den alten.
        if (request.Purpose == KeyPurpose.Signature)
        {
            db.DeliveryPointKeys.RemoveRange(deliveryPoint.Keys.Where(k => k.Purpose == KeyPurpose.Signature));
        }

        db.DeliveryPointKeys.Add(new DeliveryPointKey
        {
            Id = Guid.CreateVersion7(),
            DeliveryPointId = id,
            Purpose = request.Purpose,
            KeyId = keyId,
            ProtectedJwk = protector.Protect(request.Jwk),
            CreatedAt = clock.GetUtcNow(),
            CertificateValidUntil = request.CertificateValidUntil ?? JwkCertificate.ReadValidUntil(request.Jwk),
        });
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Schlüssel {KeyId} ({Purpose}) für Zustellpunkt {DeliveryPointId} hinterlegt", keyId, request.Purpose, id);
        return (await LoadDetailsAsync(id, ct))!;
    }

    public async Task<Result<DeliveryPointDetailsDto>> RemoveKeyAsync(Guid id, Guid keyId, CancellationToken ct)
    {
        DeliveryPointKey? key = await db.DeliveryPointKeys.FirstOrDefaultAsync(k => k.Id == keyId && k.DeliveryPointId == id, ct);
        if (key is null)
        {
            return Error.NotFound("key-not-found", "Der Schlüssel wurde nicht gefunden.");
        }

        db.DeliveryPointKeys.Remove(key);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Schlüssel {KeyId} von Zustellpunkt {DeliveryPointId} entfernt", key.KeyId, id);
        return (await LoadDetailsAsync(id, ct))!;
    }

    public async Task<Result<ConnectionTestResultDto>> TestConnectionAsync(Guid id, CancellationToken ct)
    {
        DateTimeOffset now = clock.GetUtcNow();
        FitConnectConnection? connection;
        try
        {
            connection = await connectionLoader.LoadAsync(id, ct);
        }
        catch (FitConnectGatewayException ex)
        {
            return new ConnectionTestResultDto(false, ex.Message, null, now);
        }

        if (connection is null)
        {
            return NotFound();
        }

        try
        {
            DestinationInfoDto destination = await gateway.GetDestinationAsync(connection, connection.DestinationId, ct);
            List<string> hints = await CheckConfigurationAsync(id, connection, destination, ct);
            await UpdateCertificateExpiriesAsync(id, connection, ct);
            string message = hints.Count == 0
                ? "Verbindung erfolgreich."
                : "Verbindung erfolgreich, aber: " + string.Join(" ", hints);
            logger.LogInformation("Verbindungstest für Zustellpunkt {DeliveryPointId} erfolgreich", id);
            return new ConnectionTestResultDto(true, message, destination, now);
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogWarning(ex, "Verbindungstest für Zustellpunkt {DeliveryPointId} fehlgeschlagen", id);
            return new ConnectionTestResultDto(false, ex.Message, null, now);
        }
    }

    /// <summary>Vergleicht die lokale Konfiguration mit der von FIT-Connect gemeldeten.</summary>
    private async Task<List<string>> CheckConfigurationAsync(
        Guid id, FitConnectConnection connection, DestinationInfoDto destination, CancellationToken ct)
    {
        List<string> hints = [];
        string expectedType = connection.Type == DeliveryPointType.Administration ? "A" : "C";
        if (destination.Type != expectedType)
        {
            hints.Add($"FIT-Connect meldet Typ {destination.Type}, lokal ist Typ {expectedType} eingestellt.");
        }

        if (destination.Status != "Active")
        {
            hints.Add($"Der Zustellpunkt ist bei FIT-Connect nicht aktiv (Status {destination.Status}).");
        }

        if (connection.Type != DeliveryPointType.Administration)
        {
            return hints;
        }

        List<string> keyIds = await db.DeliveryPointKeys
            .Where(k => k.DeliveryPointId == id && k.Purpose == KeyPurpose.Decryption)
            .OrderByDescending(k => k.CreatedAt)
            .Select(k => k.KeyId)
            .ToListAsync(ct);
        if (keyIds.Count == 0)
        {
            hints.Add("Es ist kein Entschlüsselungsschlüssel hinterlegt.");
        }
        else if (destination.EncryptionKeyId is { } kid && !keyIds.Contains(kid))
        {
            hints.Add($"Der aktive Verschlüsselungsschlüssel \"{kid}\" passt zu keinem hinterlegten Entschlüsselungsschlüssel.");
        }
        else if (destination.EncryptionKeyId is { } active && active != keyIds[0])
        {
            hints.Add($"Bei FIT-Connect ist noch der ältere Schlüssel \"{active}\" aktiv; der neueste hinterlegte ist \"{keyIds[0]}\".");
        }

        if (connection.SignatureKey is null)
        {
            hints.Add("Es ist kein Signaturschlüssel hinterlegt; Einreichungen können nicht angenommen werden.");
        }

        return hints;
    }

    /// <summary>Trägt fehlende Ablaufdaten nach; ein Fehler dabei entwertet den Verbindungstest nicht.</summary>
    private async Task UpdateCertificateExpiriesAsync(Guid id, FitConnectConnection connection, CancellationToken ct)
    {
        List<DeliveryPointKey> keys = await db.DeliveryPointKeys
            .Where(k => k.DeliveryPointId == id && k.CertificateValidUntil == null)
            .ToListAsync(ct);
        if (keys.Count == 0)
        {
            return;
        }

        try
        {
            IReadOnlyDictionary<string, DateTimeOffset> expiries = await gateway.GetCertificateExpiriesAsync(connection, ct);
            foreach (DeliveryPointKey key in keys)
            {
                // Private und öffentliche Schlüssel tragen dieselbe Schlüssel-ID.
                if (expiries.TryGetValue(key.KeyId, out DateTimeOffset validUntil))
                {
                    key.CertificateValidUntil = validUntil;
                }
            }

            await db.SaveChangesAsync(ct);
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogWarning(ex, "Ablaufdaten der Zertifikate für Zustellpunkt {DeliveryPointId} nicht lesbar", id);
        }
    }

    private static void Apply(DeliveryPoint deliveryPoint, SaveDeliveryPointRequest request)
    {
        deliveryPoint.Name = request.Name.Trim();
        deliveryPoint.DestinationId = request.DestinationId;
        deliveryPoint.Type = request.Type;
        deliveryPoint.CredentialId = request.CredentialId;
        deliveryPoint.IsActive = request.IsActive;
    }

    private async Task<Error?> ValidateAsync(SaveDeliveryPointRequest request, Guid? id, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Der Zustellpunkt ist ungültig.");
        }

        if (!await db.Credentials.AnyAsync(c => c.Id == request.CredentialId, ct))
        {
            return ValidationErrors.Field("credentialId", "Die gewählten Zugangsdaten existieren nicht.");
        }

        return await db.DeliveryPoints.AnyAsync(d => d.Id != id && d.DestinationId == request.DestinationId, ct)
            ? Error.Conflict("destination-exists", "Für diese Destination-ID gibt es bereits einen Zustellpunkt.")
            : null;
    }

    private async Task<DeliveryPointDetailsDto?> LoadDetailsAsync(Guid id, CancellationToken ct)
    {
        DeliveryPoint? d = await db.DeliveryPoints
            .AsNoTracking()
            .Include(x => x.Credential)
            .Include(x => x.Keys)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null)
        {
            return null;
        }

        List<DeliveryPointKey> decryption = [.. d.Keys.Where(k => k.Purpose == KeyPurpose.Decryption).OrderByDescending(k => k.CreatedAt)];
        DeliveryPointKey? signature = d.Keys.FirstOrDefault(k => k.Purpose == KeyPurpose.Signature);

        return new DeliveryPointDetailsDto(
            d.Id,
            d.Name,
            d.DestinationId,
            d.Type,
            d.CredentialId,
            d.Credential!.Name,
            d.Credential.Environment,
            d.IsActive,
            d.LastSuccessfulSyncAt,
            d.LastSyncError,
            d.CreatedAt,
            [.. decryption.Select((k, index) => new KeyInfoDto(k.Id, k.KeyId, index == 0, k.CreatedAt, k.CertificateValidUntil))],
            signature is null ? null : new KeyInfoDto(signature.Id, signature.KeyId, true, signature.CreatedAt, signature.CertificateValidUntil));
    }

    private static Error NotFound() => Error.NotFound("delivery-point-not-found", "Der Zustellpunkt wurde nicht gefunden.");
}
