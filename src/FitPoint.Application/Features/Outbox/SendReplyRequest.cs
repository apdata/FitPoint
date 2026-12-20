using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Outbox;

/// <summary>Antwort auf eine empfangene Einreichung, deren Absender einen FIT-Connect-Rückkanal anbietet.</summary>
/// <param name="Subject">Lokaler Betreff; wird nicht übertragen.</param>
public sealed record SendReplyRequest(
    PayloadFormat Format,
    string DataSchemaUri,
    string Data,
    string? Subject,
    IReadOnlyList<SendAttachment>? Attachments = null) : ISendContent;
