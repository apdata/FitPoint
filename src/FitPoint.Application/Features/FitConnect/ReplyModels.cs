using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>Rückkanal, den FitPoint beim Versand als Onlinedienst anbietet.</summary>
/// <param name="PublicKey">Öffentlicher Schlüssel (JWK), mit dem Antworten verschlüsselt werden.</param>
public sealed record ReplyChannelOffer(string PublicKey, Uri SchemaUri, PayloadFormat Format);

/// <summary>FIT-Connect-Rückkanal, den der Absender einer empfangenen Einreichung anbietet.</summary>
/// <param name="DestinationId">Zustellpunkt des Absenders; null bei Metadaten der Version 2.x.</param>
public sealed record ReceivedReplyChannel(string PublicKey, Guid? DestinationId, IReadOnlyList<SubmissionSchemaDto> Schemas);

/// <summary>Zu versendende Antwort auf eine Einreichung.</summary>
public sealed record OutgoingReplyRequest(
    Guid CaseId,
    string EncryptionKey,
    PayloadFormat Format,
    Uri DataSchemaUri,
    string Data,
    IReadOnlyList<OutgoingAttachment> Attachments);

/// <summary>Antwort, die für einen Onlinedienst zur Abholung bereitliegt.</summary>
public sealed record ReplyReference(Guid ReplyId, Guid CaseId);
