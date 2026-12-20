using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>Lokal verwalteter FIT-Connect-Zustellpunkt (Destination).</summary>
public sealed class DeliveryPoint
{
    public Guid Id { get; init; }

    public required string Name { get; set; }

    /// <summary>Destination-ID aus FIT-Connect.</summary>
    public Guid DestinationId { get; set; }

    public DeliveryPointType Type { get; set; }

    public Guid CredentialId { get; set; }

    public FitConnectCredential? Credential { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset? LastSuccessfulSyncAt { get; set; }

    public string? LastSyncError { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public List<DeliveryPointKey> Keys { get; init; } = [];
}
