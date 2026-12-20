using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Lädt Zugangsdaten und Schlüssel eines Zustellpunkts und entschlüsselt sie für einen Aufruf.</summary>
internal sealed class FitConnectConnectionLoader(FitPointDbContext db, ISecretProtector protector)
{
    private const string UnreadableSecrets =
        "Die gespeicherten Secrets lassen sich nicht entschlüsseln. Wurde die Datenbank von einem anderen "
        + "Windows-Konto oder Rechner übernommen? Dann Client-Secret und Schlüssel neu hinterlegen.";

    public async Task<FitConnectConnection?> LoadAsync(Guid deliveryPointId, CancellationToken ct)
    {
        DeliveryPoint? deliveryPoint = await db.DeliveryPoints
            .AsNoTracking()
            .Include(d => d.Credential)
            .Include(d => d.Keys)
            .FirstOrDefaultAsync(d => d.Id == deliveryPointId, ct);
        return deliveryPoint is null ? null : Create(deliveryPoint);
    }

    /// <summary>Verbindung nur mit Zugangsdaten, für die Verwaltung von Zustellpunkten.</summary>
    public async Task<FitConnectConnection?> LoadForCredentialAsync(Guid credentialId, CancellationToken ct)
    {
        FitConnectCredential? credential = await db.Credentials.AsNoTracking().FirstOrDefaultAsync(c => c.Id == credentialId, ct);
        return credential is null
            ? null
            : Create(new DeliveryPoint
            {
                Id = credential.Id, // nur Schlüssel des SDK-Zwischenspeichers
                Name = credential.Name,
                CredentialId = credential.Id,
                Credential = credential,
            });
    }

    /// <summary>Privater Antwortschlüssel eines Vorgangs, den dieser Onlinedienst eröffnet hat.</summary>
    public async Task<string> LoadReplyKeyAsync(Guid deliveryPointId, Guid caseId, CancellationToken ct)
    {
        byte[] key = await db.Messages
            .Where(m => m.DeliveryPointId == deliveryPointId && m.CaseId == caseId && m.ProtectedReplyKey != null)
            .Select(m => m.ProtectedReplyKey)
            .FirstOrDefaultAsync(ct)
            ?? throw new FitConnectGatewayException(
                "Zu diesem Vorgang ist kein Antwortschlüssel gespeichert; die Antwort lässt sich nicht entschlüsseln.");
        try
        {
            return protector.Unprotect(key);
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            throw new FitConnectGatewayException(UnreadableSecrets, ex);
        }
    }

    public FitConnectConnection Create(DeliveryPoint deliveryPoint)
    {
        FitConnectCredential credential = deliveryPoint.Credential
            ?? throw new InvalidOperationException("Die Zugangsdaten des Zustellpunkts wurden nicht geladen.");

        try
        {
            return new FitConnectConnection
            {
                DeliveryPointId = deliveryPoint.Id,
                DeliveryPointName = deliveryPoint.Name,
                DestinationId = deliveryPoint.DestinationId,
                Type = deliveryPoint.Type,
                Environment = credential.Environment,
                ClientId = credential.ClientId,
                ClientSecret = protector.Unprotect(credential.ProtectedClientSecret),
                DecryptionKeys =
                [
                    .. deliveryPoint.Keys
                        .Where(k => k.Purpose == KeyPurpose.Decryption)
                        .OrderByDescending(k => k.CreatedAt)
                        .Select(k => protector.Unprotect(k.ProtectedJwk)),
                ],
                SignatureKey = deliveryPoint.Keys
                    .Where(k => k.Purpose == KeyPurpose.Signature)
                    .Select(k => protector.Unprotect(k.ProtectedJwk))
                    .FirstOrDefault(),
            };
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            throw new FitConnectGatewayException(UnreadableSecrets, ex);
        }
    }
}
