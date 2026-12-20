using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>Inhalt einer zu versendenden Einreichung.</summary>
/// <param name="CaseId">Bestehender Vorgang; null eröffnet einen neuen.</param>
public sealed record OutgoingSubmissionRequest(
    Guid RecipientDestinationId,
    string ServiceIdentifier,
    string ServiceName,
    string? Region,
    PayloadFormat Format,
    Uri DataSchemaUri,
    string Data,
    IReadOnlyList<OutgoingAttachment> Attachments,
    ReplyChannelOffer? ReplyChannel = null,
    Guid? CaseId = null,
    ExternalReplyChannel? ExternalReplyChannel = null);

/// <summary>Anhang einer zu versendenden Einreichung; die ID wird auch lokal gespeichert.</summary>
public sealed record OutgoingAttachment(Guid AttachmentId, string FileName, string MimeType, string? Description, byte[] Content);
