using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Application.Features.Portal;

/// <summary>
/// Verwaltet Zustellpunkte bei FIT-Connect, wie sonst das Self-Service-Portal. Braucht Zugangsdaten mit Verwaltungsrecht.
/// Fehler werden als <see cref="FitConnectGatewayException"/> gemeldet.
/// </summary>
public interface IDestinationAdministration
{
    Task<IReadOnlyList<ManagedDestination>> ListAsync(FitConnectConnection connection, CancellationToken ct);

    Task<ManagedDestination> CreateAsync(FitConnectConnection connection, NewDestination destination, CancellationToken ct);

    Task<ManagedDestination> UpdateAsync(
        FitConnectConnection connection, Guid destinationId, UpdatePortalDestinationRequest changes, CancellationToken ct);

    /// <param name="publicJwk">Nur öffentliche Schlüssel; private verlassen FitPoint nie.</param>
    Task AddPublicKeyAsync(FitConnectConnection connection, Guid destinationId, string publicJwk, CancellationToken ct);
}

/// <param name="EncryptionPublicJwk">Öffentlicher Verschlüsselungsschlüssel, wird gleich aktiv.</param>
public sealed record NewDestination(
    CreatePortalDestinationRequest Request, string EncryptionPublicJwk, string SignaturePublicJwk);
