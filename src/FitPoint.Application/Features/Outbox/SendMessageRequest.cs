using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Outbox;

/// <param name="Subject">Lokaler Betreff zur Wiedererkennung; wird nicht an FIT-Connect übertragen.</param>
/// <param name="ReplySchemaUri">
/// Nur für Onlinedienste: Schema, in dem Antworten über FIT-Connect empfangen werden. Leer: kein Rückkanal.
/// </param>
/// <param name="FollowUpToMessageId">Frühere eigene Einreichung, in deren Vorgang diese geht. Leer: neuer Vorgang.</param>
/// <param name="ExternalReplyChannel">Antwortkanal außerhalb von FIT-Connect, statt <paramref name="ReplySchemaUri"/>.</param>
/// <param name="Attachments">Anhänge; der Inhalt kommt im JSON als Base64.</param>
public sealed record SendMessageRequest(
    Guid SenderDeliveryPointId,
    Guid RecipientDestinationId,
    string ServiceIdentifier,
    string? ServiceName,
    string? Region,
    PayloadFormat Format,
    string DataSchemaUri,
    string Data,
    string? Subject,
    IReadOnlyList<SendAttachment>? Attachments = null,
    string? ReplySchemaUri = null,
    Guid? FollowUpToMessageId = null,
    ExternalReplyChannel? ExternalReplyChannel = null) : ISendContent;

/// <param name="MimeType">Leer: wird aus der Dateiendung abgeleitet.</param>
public sealed record SendAttachment(string FileName, string? MimeType, byte[] Content, string? Description = null);
