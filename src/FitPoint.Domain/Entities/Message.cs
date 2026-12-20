using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>Ein- oder ausgehende Nachricht (FIT-Connect-Einreichung) mit unveränderter Originalnachricht.</summary>
public sealed class Message
{
    public Guid Id { get; init; }

    public MessageDirection Direction { get; init; }

    public Guid DeliveryPointId { get; set; }

    public DeliveryPoint? DeliveryPoint { get; set; }

    public MessageKind Kind { get; init; }

    /// <summary>Submission-ID (bei Antworten Reply-ID) aus FIT-Connect; zusammen mit dem Zustellpunkt eindeutig (Duplikatschutz).</summary>
    public Guid? SubmissionId { get; set; }

    public Guid? CaseId { get; set; }

    /// <summary>Ausgehend: Destination-ID des Empfängers.</summary>
    public Guid? RecipientDestinationId { get; set; }

    /// <summary>Bei Antworten: die Nachricht, auf die geantwortet wurde.</summary>
    public Guid? ReplyToMessageId { get; set; }

    /// <summary>
    /// Öffentlicher Schlüssel (JWK) des Rückkanals: eingehend vom Absender angeboten, ausgehend selbst angeboten,
    /// bei eigenen Antworten der Schlüssel, mit dem sie verschlüsselt werden.
    /// </summary>
    public string? ReplyEncryptionKey { get; set; }

    /// <summary>Eingehend: Zustellpunkt des Absenders, an den Antworten gehen.</summary>
    public Guid? ReplyDestinationId { get; set; }

    /// <summary>Schemas für Antworten als JSON, eingehend wie ausgehend.</summary>
    public string? ReplySchemasJson { get; set; }

    /// <summary>Ausgehend als Onlinedienst: privater Antwortschlüssel (JWK) des Vorgangs, per DPAPI geschützt.</summary>
    public byte[]? ProtectedReplyKey { get; set; }

    /// <summary>Antwortkanal außerhalb von FIT-Connect (JSON); beim Versand angegeben oder vom Absender genannt.</summary>
    public string? ExternalReplyChannelJson { get; set; }

    public string? Subject { get; set; }

    public string? MessageType { get; set; }

    /// <summary>Ausgehend: Name der Leistung, wie übertragen.</summary>
    public string? ServiceName { get; set; }

    /// <summary>Ausgehend: Region, wie übertragen.</summary>
    public string? Region { get; set; }

    public PayloadFormat? Format { get; set; }

    public MessageStatus Status { get; set; }

    public bool IsRead { get; set; }

    public bool IsArchived { get; set; }

    /// <summary>Originalnachricht, wie empfangen bzw. versendet. Wird nie verändert.</summary>
    public string? OriginalPayload { get; set; }

    /// <summary>Schema der Fachdaten (URI), wie in den Metadaten angegeben.</summary>
    public string? DataSchemaUri { get; set; }

    /// <summary>Entschlüsselte Metadaten der Einreichung als JSON.</summary>
    public string? MetadataJson { get; set; }

    public string? LastError { get; set; }

    /// <summary>Eingehend: Befunde der Empfangsprüfung des SDK (Schema, Hashwerte, Signaturen), ohne Fachdaten.</summary>
    public string? ReceiveReport { get; set; }

    /// <summary>Eingehend: Ergebnis der Empfangsprüfung; false heißt, die Einreichung sollte abgelehnt werden.</summary>
    public bool? IsAcceptable { get; set; }

    public List<MessageAttachment> Attachments { get; init; } = [];

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? TransferredAt { get; set; }
}
