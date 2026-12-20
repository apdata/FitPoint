using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>Gespeicherte Fachnachricht (JSON oder XML), z. B. als Vorlage für den Versand.</summary>
public sealed class BusinessMessage
{
    public Guid Id { get; init; }

    public required string Name { get; set; }

    public Guid? MessageTypeId { get; set; }

    public MessageType? MessageType { get; set; }

    public PayloadFormat Format { get; set; }

    /// <summary>Bearbeiteter Inhalt.</summary>
    public required string Content { get; set; }

    /// <summary>Inhalt beim Import, unverändert. Wird nie überschrieben.</summary>
    public string? OriginalContent { get; set; }

    public string? OriginalFileName { get; set; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset UpdatedAt { get; set; }
}
