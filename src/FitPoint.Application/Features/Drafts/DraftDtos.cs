using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Outbox;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Drafts;

/// <summary>Formularinhalt eines Entwurfs. Alles darf fehlen oder unfertig sein, deshalb auch IDs als Text.</summary>
public sealed record DraftContent(
    string? SenderDeliveryPointId,
    string? RecipientDestinationId,
    string? ServiceIdentifier,
    string? ServiceName,
    string? Region,
    PayloadFormat Format,
    string? DataSchemaUri,
    string? Data,
    string? Subject,
    string? ReplySchemaUri,
    IReadOnlyList<SendAttachment>? Attachments,
    string? FollowUpToMessageId = null,
    ExternalReplyChannel? ExternalReplyChannel = null);

public sealed record DraftListItemDto(Guid Id, string Title, int AttachmentCount, DateTimeOffset UpdatedAt);

public sealed record DraftDto(Guid Id, DraftContent Content);
