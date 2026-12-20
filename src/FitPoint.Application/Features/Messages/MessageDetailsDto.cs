using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Messages;

/// <summary>Eine Nachricht mit Fachdaten und FIT-Connect-Metadaten.</summary>
/// <param name="SubmissionId">Submission-ID, bei Antworten die Reply-ID.</param>
/// <param name="ReplyToMessageId">Bei Antworten: die lokale Nachricht, auf die geantwortet wurde.</param>
/// <param name="AcceptsReply">Eingehend: Der Absender bietet einen FIT-Connect-Rückkanal an.</param>
/// <param name="ReplySchemas">Schemas, in denen der Absender Antworten erwartet.</param>
/// <param name="ExternalReplyChannel">Vom Absender genannter Antwortkanal außerhalb von FIT-Connect.</param>
/// <param name="HasReplyKey">Ausgehend: Der Schlüssel zum Entschlüsseln von Antworten ist gespeichert.</param>
public sealed record MessageDetailsDto(
    Guid Id,
    MessageDirection Direction,
    MessageKind Kind,
    Guid DeliveryPointId,
    string DeliveryPointName,
    Guid DeliveryPointDestinationId,
    Guid? RecipientDestinationId,
    Guid? SubmissionId,
    Guid? CaseId,
    string? Subject,
    string? MessageType,
    PayloadFormat? Format,
    MessageStatus Status,
    bool IsRead,
    bool IsArchived,
    string? LastError,
    DateTimeOffset CreatedAt,
    DateTimeOffset? TransferredAt,
    string? Payload,
    string? DataSchemaUri,
    string? MetadataJson,
    string? ReceiveReport,
    bool? IsAcceptable,
    IReadOnlyList<MessageAttachmentDto> Attachments,
    Guid? ReplyToMessageId,
    bool AcceptsReply,
    IReadOnlyList<SubmissionSchemaDto> ReplySchemas,
    bool HasReplyKey,
    string? ServiceName,
    string? Region,
    ExternalReplyChannel? ExternalReplyChannel);

/// <summary>Anhang ohne Inhalt; der Inhalt wird einzeln heruntergeladen.</summary>
public sealed record MessageAttachmentDto(
    Guid Id, Guid AttachmentId, string? FileName, string MimeType, string? Description, string Purpose, long Size);

/// <summary>Inhalt eines Anhangs zum Herunterladen.</summary>
public sealed record MessageAttachmentContent(string FileName, string MimeType, byte[] Content);
