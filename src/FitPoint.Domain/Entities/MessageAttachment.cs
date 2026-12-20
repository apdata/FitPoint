namespace FitPoint.Domain.Entities;

/// <summary>Anhang einer Nachricht, entschlüsselt und unverändert in der Datenbank gespeichert.</summary>
public sealed class MessageAttachment
{
    public Guid Id { get; init; }

    public Guid MessageId { get; init; }

    public Message? Message { get; init; }

    /// <summary>ID des Anhangs bei FIT-Connect. Jede Übertragung braucht eine neue.</summary>
    public Guid AttachmentId { get; set; }

    public string? FileName { get; init; }

    public required string MimeType { get; init; }

    public string? Description { get; init; }

    /// <summary>Zweck laut Metadaten, z. B. <c>Attachment</c>, <c>Form</c> oder <c>Report</c>.</summary>
    public required string Purpose { get; init; }

    public long Size { get; init; }

    public required byte[] Content { get; init; }
}
