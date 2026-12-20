using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>Lokal gespeichertes Fachdatenschema.</summary>
public sealed class LocalSchema
{
    public Guid Id { get; init; }

    /// <summary>Adresse, unter der Nachrichten das Schema nennen.</summary>
    public required string SchemaUri { get; init; }

    public required string Name { get; set; }

    public PayloadFormat Format { get; set; }

    public required string Content { get; set; }

    public SchemaOrigin Origin { get; set; }

    public DateTimeOffset LoadedAt { get; set; }
}
