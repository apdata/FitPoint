using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Messages;

/// <param name="SubmissionId">Submission-ID, bei Antworten die Reply-ID.</param>
public sealed record MessageListItemDto(
    Guid Id,
    MessageDirection Direction,
    MessageKind Kind,
    Guid DeliveryPointId,
    string DeliveryPointName,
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
    bool? IsAcceptable,
    int AttachmentCount);
