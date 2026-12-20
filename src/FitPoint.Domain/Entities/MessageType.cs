using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>
/// Nachrichtentyp: eine Leistung mit Format und Fachdatenschema. Grundlage für Validierung und Versand;
/// später erweiterbar um eigene Regeln und Eingabemasken.
/// </summary>
public sealed class MessageType
{
    public Guid Id { get; init; }

    public required string Name { get; set; }

    /// <summary>Leistungs-URN, z. B. <c>urn:de:fim:leika:leistung:99001042001000</c>.</summary>
    public required string ServiceIdentifier { get; set; }

    public string? ServiceName { get; set; }

    public PayloadFormat Format { get; set; }

    /// <summary>URI des Fachdatenschemas (JSON Schema oder XSD), wie sie in den Metadaten übertragen wird.</summary>
    public string? SchemaUri { get; set; }

    /// <summary>Zwischengespeicherter Schema-Inhalt für die Offline-Validierung.</summary>
    public string? SchemaContent { get; set; }

    public DateTimeOffset? SchemaLoadedAt { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset CreatedAt { get; init; }
}
