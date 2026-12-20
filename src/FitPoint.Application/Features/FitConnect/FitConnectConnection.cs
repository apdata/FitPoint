using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>
/// Entschlüsselte Zugangsdaten und Schlüssel eines Zustellpunkts für einen FIT-Connect-Aufruf.
/// Enthält Secrets: nie protokollieren, nie serialisieren, nicht länger halten als nötig.
/// </summary>
public sealed class FitConnectConnection
{
    public required Guid DeliveryPointId { get; init; }

    public required string DeliveryPointName { get; init; }

    public required Guid DestinationId { get; init; }

    public required DeliveryPointType Type { get; init; }

    public required FitConnectEnvironment Environment { get; init; }

    public required string ClientId { get; init; }

    public required string ClientSecret { get; init; }

    /// <summary>Private Entschlüsselungsschlüssel (JWK), der primäre zuerst.</summary>
    public required IReadOnlyList<string> DecryptionKeys { get; init; }

    public string? SignatureKey { get; init; }

    /// <summary>Gibt keine vertraulichen Werte aus.</summary>
    public override string ToString() => $"{DeliveryPointName} ({DestinationId}, {Environment})";
}
