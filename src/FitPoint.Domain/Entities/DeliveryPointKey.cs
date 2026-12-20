using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>Privater Schlüssel (JWK) eines Zustellpunkts, mit DPAPI geschützt gespeichert.</summary>
public sealed class DeliveryPointKey
{
    public Guid Id { get; init; }

    public Guid DeliveryPointId { get; init; }

    public KeyPurpose Purpose { get; init; }

    /// <summary>Schlüssel-ID ("kid") aus dem JWK.</summary>
    public required string KeyId { get; init; }

    /// <summary>JWK-JSON, mit DPAPI geschützt. Nie im Klartext speichern oder protokollieren.</summary>
    public required byte[] ProtectedJwk { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>Ablauf des zugehörigen Zertifikats; null, solange unbekannt.</summary>
    public DateTimeOffset? CertificateValidUntil { get; set; }
}
