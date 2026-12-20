using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>
/// Benannter FIT-Connect-API-Client (Client-ID und Secret) für eine Umgebung.
/// Mehrere Zustellpunkte können denselben Client verwenden.
/// </summary>
public sealed class FitConnectCredential
{
    public Guid Id { get; init; }

    public required string Name { get; set; }

    public FitConnectEnvironment Environment { get; set; }

    public required string ClientId { get; set; }

    /// <summary>Client-Secret, mit DPAPI geschützt. Nie im Klartext speichern.</summary>
    public required byte[] ProtectedClientSecret { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}
