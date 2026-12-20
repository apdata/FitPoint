using Fitko.FitConnect.Client.Models.Crypto;
using Fitko.FitConnect.Client.Utils;
using FitPoint.Application.Common;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Messages;
using FitPoint.Application.Features.Outbox;
using FitPoint.Application.Interfaces;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Versand: Nachricht zuerst lokal anlegen (Sending), dann übertragen; Ergebnis Submitted oder Failed.
/// Den weiteren Weg (Delivered/Rejected) liefert das Ereignisprotokoll bei FIT-Connect.
/// </summary>
internal sealed class OutboxService(
    FitPointDbContext db,
    IValidator<SendMessageRequest> validator,
    IValidator<SendReplyRequest> replyValidator,
    ISecretProtector protector,
    FitConnectConnectionLoader connectionLoader,
    IFitConnectGateway gateway,
    TimeProvider clock,
    ILogger<OutboxService> logger) : IOutboxService
{
    private const int MinAreaSearchLength = 2;

    public Task<Result<DestinationInfoDto>> GetRecipientAsync(
        Guid senderDeliveryPointId, Guid recipientDestinationId, CancellationToken ct) =>
        QueryAsync(
            senderDeliveryPointId,
            "recipient-unavailable",
            sender => gateway.GetDestinationAsync(sender, recipientDestinationId, ct),
            ct);

    public async Task<Result<IReadOnlyList<AreaDto>>> FindAreasAsync(Guid senderDeliveryPointId, string? search, CancellationToken ct)
    {
        string text = search?.Trim() ?? string.Empty;
        return text.Length < MinAreaSearchLength
            ? ValidationErrors.Field("search", $"Bitte mindestens {MinAreaSearchLength} Zeichen eingeben.")
            : await QueryAsync(
                senderDeliveryPointId, "directory-unavailable", async sender => SortAreas(await gateway.FindAreasAsync(sender, text, ct), text), ct);
    }

    public async Task<Result<RecipientSearchResultDto>> FindRecipientsAsync(
        Guid senderDeliveryPointId, string? serviceIdentifier, string? areaId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(serviceIdentifier))
        {
            return ValidationErrors.Field("serviceIdentifier", "Bitte die Leistung (URN) angeben.");
        }

        return string.IsNullOrWhiteSpace(areaId)
            ? ValidationErrors.Field("areaId", "Bitte einen Ort wählen.")
            : await QueryAsync(
                senderDeliveryPointId,
                "directory-unavailable",
                sender => gateway.FindRecipientsAsync(sender, serviceIdentifier.Trim(), areaId, ct),
                ct);
    }

    /// <summary>Das Verzeichnis sortiert nicht nach Relevanz: „Hamburg“ stünde sonst hinter gleichnamigen Ortsteilen.</summary>
    private static IReadOnlyList<AreaDto> SortAreas(IReadOnlyList<AreaDto> areas, string search) =>
    [
        .. areas
            .OrderBy(a => a.Name.StartsWith(search, StringComparison.CurrentCultureIgnoreCase) ? 0 : 1)
            .ThenBy(a => a.Name.Length)
            .ThenBy(a => a.Name, StringComparer.CurrentCulture),
    ];

    /// <summary>Lesende Anfrage an FIT-Connect mit den Zugangsdaten des Absenders.</summary>
    private async Task<Result<T>> QueryAsync<T>(
        Guid senderDeliveryPointId, string errorCode, Func<FitConnectConnection, Task<T>> query, CancellationToken ct)
    {
        if (await LoadSenderAsync(senderDeliveryPointId, ct) is not { } sender)
        {
            return SenderNotFound();
        }

        try
        {
            return Result<T>.Success(await query(sender));
        }
        catch (FitConnectGatewayException ex)
        {
            return Error.Unprocessable(errorCode, ex.Message);
        }
    }

    public async Task<Result<MessageListItemDto>> SendAsync(SendMessageRequest request, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Nachricht ist ungültig.");
        }

        DeliveryPoint? senderPoint = await db.DeliveryPoints
            .Include(d => d.Credential)
            .Include(d => d.Keys)
            .FirstOrDefaultAsync(d => d.Id == request.SenderDeliveryPointId, ct);
        if (senderPoint is null)
        {
            return ValidationErrors.Field("senderDeliveryPointId", "Der gewählte Absender existiert nicht.");
        }

        if (!senderPoint.IsActive)
        {
            return ValidationErrors.Field("senderDeliveryPointId", "Der gewählte Absender ist deaktiviert.");
        }

        if (!string.IsNullOrWhiteSpace(request.ReplySchemaUri) && senderPoint.Type != DeliveryPointType.OnlineService)
        {
            return ValidationErrors.Field(
                "replySchemaUri", "Antworten über FIT-Connect kann nur ein Onlinedienst (Typ C) als Absender empfangen.");
        }

        Message? previous = null;
        if (request.FollowUpToMessageId is { } previousId)
        {
            previous = await db.Messages.AsNoTracking().FirstOrDefaultAsync(
                m => m.Id == previousId
                    && m.Direction == MessageDirection.Outgoing
                    && m.Kind == MessageKind.Submission
                    && m.SubmissionId != null && m.CaseId != null,
                ct);
            if (previous is null)
            {
                return ValidationErrors.Field("followUpToMessageId", "Die frühere Einreichung wurde nicht gefunden oder nie übertragen.");
            }

            if (previous.DeliveryPointId != senderPoint.Id || previous.RecipientDestinationId != request.RecipientDestinationId)
            {
                return ValidationErrors.Field(
                    "followUpToMessageId", "Absender und Empfänger müssen dieselben sein wie in der früheren Einreichung.");
            }
        }

        // Vorher prüfen: FIT-Connect würde die Einreichung sonst ablehnen und sie bliebe als fehlgeschlagen gespeichert.
        string? channel = request.ExternalReplyChannel is { } external ? ExternalReplyChannel.NameOf(external.Type)
            : string.IsNullOrWhiteSpace(request.ReplySchemaUri) ? null
            : PublicServiceInfoDto.FitConnectReplyChannel;
        if (channel is not null
            && await IsReplyChannelMissingAsync(
                senderPoint, request.RecipientDestinationId, request.ServiceIdentifier.Trim(), channel, ct))
        {
            return ValidationErrors.Field(
                request.ExternalReplyChannel is null ? "replySchemaUri" : "externalReplyChannel",
                $"Der Empfänger bietet für diese Leistung keine Antworten über {channel} an.");
        }

        string serviceName = string.IsNullOrWhiteSpace(request.ServiceName) ? request.ServiceIdentifier.Trim() : request.ServiceName.Trim();
        Message message = new()
        {
            Id = Guid.CreateVersion7(),
            Direction = MessageDirection.Outgoing,
            CaseId = previous?.CaseId, // gesetzt vor dem Versand heißt: bestehender Vorgang
            DeliveryPointId = senderPoint.Id,
            RecipientDestinationId = request.RecipientDestinationId,
            Subject = string.IsNullOrWhiteSpace(request.Subject) ? serviceName : request.Subject.Trim(),
            MessageType = request.ServiceIdentifier.Trim(),
            ServiceName = serviceName,
            Region = string.IsNullOrWhiteSpace(request.Region) ? null : request.Region.Trim(),
            Format = request.Format,
            DataSchemaUri = request.DataSchemaUri.Trim(),
            OriginalPayload = request.Data,
            ExternalReplyChannelJson = ExternalReplyChannels.Serialize(request.ExternalReplyChannel),
            Status = MessageStatus.Sending,
            IsRead = true,
            CreatedAt = clock.GetUtcNow(),
        };
        if (!string.IsNullOrWhiteSpace(request.ReplySchemaUri))
        {
            // Ein Schlüsselpaar je Vorgang: der öffentliche Teil geht an den Empfänger, der private bleibt hier.
            Message? keyHolder = previous is null
                ? null
                : await db.Messages.AsNoTracking().FirstOrDefaultAsync(
                    m => m.CaseId == previous.CaseId && m.DeliveryPointId == senderPoint.Id && m.ProtectedReplyKey != null, ct);
            if (keyHolder is not null)
            {
                message.ProtectedReplyKey = keyHolder.ProtectedReplyKey;
                message.ReplyEncryptionKey = keyHolder.ReplyEncryptionKey;
            }
            else
            {
                JwkPair keys = EncryptionKeyPairGenerator.Generate();
                message.ProtectedReplyKey = protector.Protect(keys.PrivateKey);
                message.ReplyEncryptionKey = keys.PublicKey.ToJson();
            }

            message.ReplySchemasJson = ReplySchemas.Serialize([new SubmissionSchemaDto(request.ReplySchemaUri.Trim(), request.Format)]);
        }

        AddAttachments(message, request.Attachments);
        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        await TransferAsync(message, senderPoint, ct);
        return await LoadDtoAsync(message.Id, ct);
    }

    public async Task<Result<MessageListItemDto>> SendReplyAsync(Guid messageId, SendReplyRequest request, CancellationToken ct)
    {
        ValidationResult validation = await replyValidator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Antwort ist ungültig.");
        }

        Message? original = await db.Messages
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Credential)
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Keys)
            .FirstOrDefaultAsync(m => m.Id == messageId && m.Direction == MessageDirection.Incoming, ct);
        if (original is null)
        {
            return Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");
        }

        if (original.ReplyEncryptionKey is not { } encryptionKey || original.CaseId is not { } caseId)
        {
            return Error.Unprocessable("reply-not-offered", "Der Absender bietet keinen Rückkanal über FIT-Connect an.");
        }

        if (original.Status != MessageStatus.Received)
        {
            return Error.Conflict("message-not-accepted", "Bitte die Einreichung zuerst annehmen.");
        }

        Message reply = new()
        {
            Id = Guid.CreateVersion7(),
            Direction = MessageDirection.Outgoing,
            Kind = MessageKind.Reply,
            ReplyToMessageId = original.Id,
            CaseId = caseId,
            DeliveryPointId = original.DeliveryPointId,
            RecipientDestinationId = original.ReplyDestinationId,
            Subject = string.IsNullOrWhiteSpace(request.Subject) ? DefaultReplySubject(original) : request.Subject.Trim(),
            MessageType = original.MessageType,
            ReplyEncryptionKey = encryptionKey,
            Format = request.Format,
            DataSchemaUri = request.DataSchemaUri.Trim(),
            OriginalPayload = request.Data,
            Status = MessageStatus.Sending,
            IsRead = true,
            CreatedAt = clock.GetUtcNow(),
        };
        AddAttachments(reply, request.Attachments);
        db.Messages.Add(reply);
        await db.SaveChangesAsync(ct);

        await TransferAsync(reply, original.DeliveryPoint!, ct);
        return await LoadDtoAsync(reply.Id, ct);
    }

    public async Task<Result<MessageListItemDto>> ResendAsync(Guid messageId, CancellationToken ct)
    {
        IQueryable<Message> query = db.Messages.Where(m => m.Id == messageId && m.Direction == MessageDirection.Outgoing);
        bool? isActive = await query.Select(m => (bool?)m.DeliveryPoint!.IsActive).FirstOrDefaultAsync(ct);
        if (isActive is null)
        {
            return Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");
        }

        if (isActive == false)
        {
            return Error.Conflict("sender-inactive", "Der Absender ist deaktiviert.");
        }

        // In einem Schritt prüfen und umstellen, damit ein Doppelklick nicht zweimal sendet.
        int claimed = await query
            .Where(m => m.Status == MessageStatus.Failed)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.Status, MessageStatus.Sending), ct);
        if (claimed == 0)
        {
            return Error.Conflict("message-not-failed", "Nur fehlgeschlagene Nachrichten lassen sich erneut senden.");
        }

        Message message = await query
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Credential)
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Keys)
            .Include(m => m.Attachments)
            .AsSplitQuery()
            .FirstAsync(CancellationToken.None); // ab hier nicht mehr abbrechen, sonst bliebe der Status auf „Wird gesendet“
        foreach (MessageAttachment attachment in message.Attachments)
        {
            // FIT-Connect lehnt schon einmal angekündigte Anhangs-IDs ab, auch wenn der erste Versand gescheitert ist.
            attachment.AttachmentId = Guid.NewGuid();
        }

        await TransferAsync(message, message.DeliveryPoint!, ct);
        return await LoadDtoAsync(messageId, ct);
    }

    /// <summary>Ist der Empfänger nicht abrufbar, entscheidet der Versand; er meldet den Grund.</summary>
    private async Task<bool> IsReplyChannelMissingAsync(
        DeliveryPoint sender, Guid recipientDestinationId, string serviceIdentifier, string channel, CancellationToken ct)
    {
        try
        {
            DestinationInfoDto recipient = await gateway.GetDestinationAsync(
                connectionLoader.Create(sender), recipientDestinationId, ct);
            return recipient.OffersReplyChannel(serviceIdentifier, channel) == false;
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogWarning(ex, "Rückkanal von Destination {DestinationId} nicht prüfbar", recipientDestinationId);
            return false;
        }
    }

    private static string DefaultReplySubject(Message original)
    {
        string subject = "Antwort: " + (original.Subject ?? original.MessageType);
        return subject.Length > 500 ? subject[..500] : subject;
    }

    private static void AddAttachments(Message message, IReadOnlyList<SendAttachment>? source)
    {
        foreach (SendAttachment attachment in source ?? [])
        {
            message.Attachments.Add(new MessageAttachment
            {
                Id = Guid.CreateVersion7(),
                MessageId = message.Id,
                AttachmentId = Guid.NewGuid(), // gilt auch bei FIT-Connect
                FileName = Path.GetFileName(attachment.FileName.Trim()),
                MimeType = MimeTypes.Resolve(attachment.MimeType, attachment.FileName),
                Description = string.IsNullOrWhiteSpace(attachment.Description) ? null : attachment.Description.Trim(),
                Purpose = "Attachment",
                Size = attachment.Content.LongLength,
                Content = attachment.Content,
            });
        }
    }

    /// <summary>Überträgt die gespeicherte Nachricht und speichert das Ergebnis: Submitted oder Failed mit Fehlertext.</summary>
    private async Task TransferAsync(Message message, DeliveryPoint sender, CancellationToken ct)
    {
        try
        {
            if (message.Kind == MessageKind.Reply)
            {
                await SendStoredReplyAsync(message, sender, ct);
            }
            else
            {
                await SendStoredSubmissionAsync(message, sender, ct);
            }

            message.Status = MessageStatus.Submitted;
            message.LastError = null;
            message.TransferredAt = clock.GetUtcNow();
            logger.LogInformation(
                "{Kind} {SubmissionId} von Zustellpunkt {DeliveryPointId} an Destination {DestinationId} versendet",
                message.Kind, message.SubmissionId, message.DeliveryPointId, message.RecipientDestinationId);
        }
        catch (FitConnectGatewayException ex)
        {
            message.Status = MessageStatus.Failed;
            message.LastError = ex.Message;
            logger.LogWarning(ex, "Versand von Nachricht {MessageId} fehlgeschlagen", message.Id);
        }
        catch (OperationCanceledException)
        {
            message.Status = MessageStatus.Failed;
            message.LastError = "Die Übertragung wurde abgebrochen.";
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }

        // Das Ergebnis immer festhalten, auch wenn die Anfrage inzwischen abgebrochen wurde.
        await db.SaveChangesAsync(CancellationToken.None);
    }

    private async Task SendStoredSubmissionAsync(Message message, DeliveryPoint sender, CancellationToken ct)
    {
        ReplyChannelOffer? replyChannel = message.ReplyEncryptionKey is { } publicKey
            ? new ReplyChannelOffer(
                publicKey, new Uri(ReplySchemas.Parse(message.ReplySchemasJson)[0].Uri, UriKind.Absolute), message.Format!.Value)
            : null;
        SentSubmissionInfo sent = await gateway.SendSubmissionAsync(
            connectionLoader.Create(sender),
            new OutgoingSubmissionRequest(
                message.RecipientDestinationId!.Value,
                message.MessageType!,
                message.ServiceName ?? message.MessageType!, // vor der Migration AddDraftsAndResend nicht gespeichert
                message.Region,
                message.Format!.Value,
                new Uri(message.DataSchemaUri!, UriKind.Absolute),
                message.OriginalPayload!,
                ToOutgoing(message.Attachments),
                replyChannel,
                message.CaseId,
                ExternalReplyChannels.Parse(message.ExternalReplyChannelJson)),
            ct);
        message.SubmissionId = sent.SubmissionId;
        message.CaseId = sent.CaseId;
    }

    private async Task SendStoredReplyAsync(Message message, DeliveryPoint sender, CancellationToken ct) =>
        message.SubmissionId = await gateway.SendReplyAsync(
            connectionLoader.Create(sender),
            new OutgoingReplyRequest(
                message.CaseId!.Value,
                message.ReplyEncryptionKey ?? throw new FitConnectGatewayException("Zu dieser Antwort ist kein Schlüssel gespeichert."),
                message.Format!.Value,
                new Uri(message.DataSchemaUri!, UriKind.Absolute),
                message.OriginalPayload!,
                ToOutgoing(message.Attachments)),
            ct);

    private static IReadOnlyList<OutgoingAttachment> ToOutgoing(IEnumerable<MessageAttachment> attachments) =>
        [.. attachments.Select(a => new OutgoingAttachment(a.AttachmentId, a.FileName!, a.MimeType, a.Description, a.Content))];

    public async Task<Result<MessageListItemDto>> RefreshStatusAsync(Guid messageId, CancellationToken ct)
    {
        Message? message = await db.Messages
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Credential)
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Keys)
            .FirstOrDefaultAsync(m => m.Id == messageId && m.Direction == MessageDirection.Outgoing, ct);
        if (message is null)
        {
            return Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");
        }

        if (message.SubmissionId is null || message.CaseId is null)
        {
            return Error.Unprocessable("message-not-sent", "Die Nachricht wurde nicht übertragen; es gibt keinen Status bei FIT-Connect.");
        }

        await RefreshAsync(message, ct);
        await db.SaveChangesAsync(ct);
        return await LoadDtoAsync(messageId, ct);
    }

    public async Task<int> RefreshOpenAsync(CancellationToken ct)
    {
        List<Message> open = await db.Messages
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Credential)
            .Include(m => m.DeliveryPoint).ThenInclude(d => d!.Keys)
            .Where(m => m.Direction == MessageDirection.Outgoing
                && m.Status == MessageStatus.Submitted
                && m.SubmissionId != null && m.CaseId != null)
            .ToListAsync(ct);

        int changed = 0;
        foreach (Message message in open)
        {
            changed += await RefreshAsync(message, ct) ? 1 : 0;
        }

        await db.SaveChangesAsync(ct);
        return changed;
    }

    /// <summary>Aktualisiert den Status aus dem Ereignisprotokoll. Liefert true, wenn sich der Status geändert hat.</summary>
    private async Task<bool> RefreshAsync(Message message, CancellationToken ct)
    {
        try
        {
            FitConnectConnection sender = connectionLoader.Create(message.DeliveryPoint!);
            Guid id = message.SubmissionId!.Value;
            Guid caseId = message.CaseId!.Value;
            SubmissionStatusInfo status = message.Kind == MessageKind.Reply
                ? await gateway.GetReplyStatusAsync(sender, new ReplyReference(id, caseId), ct)
                : await gateway.GetSubmissionStatusAsync(
                    sender, new SentSubmissionInfo(id, caseId, message.RecipientDestinationId!.Value), ct);
            MessageStatus next = status.Outcome switch
            {
                SubmissionOutcome.Accepted => MessageStatus.Delivered,
                SubmissionOutcome.Rejected => MessageStatus.Rejected,
                _ => message.Status,
            };
            bool changed = next != message.Status;
            message.Status = next;
            message.LastError = status.Outcome == SubmissionOutcome.Rejected ? status.Problems ?? "Vom Empfänger abgelehnt." : status.Problems;
            return changed;
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogWarning(ex, "Status von Nachricht {MessageId} nicht abrufbar", message.Id);
            message.LastError = "Status nicht abrufbar: " + ex.Message;
            return false;
        }
    }

    private async Task<FitConnectConnection?> LoadSenderAsync(Guid deliveryPointId, CancellationToken ct)
    {
        try
        {
            return await connectionLoader.LoadAsync(deliveryPointId, ct);
        }
        catch (FitConnectGatewayException)
        {
            return null;
        }
    }

    private async Task<MessageListItemDto> LoadDtoAsync(Guid id, CancellationToken ct) =>
        await db.Messages.AsNoTracking().Where(m => m.Id == id).Select(MessageService.Projection).FirstAsync(ct);

    private static Error SenderNotFound() =>
        ValidationErrors.Field("senderDeliveryPointId", "Der gewählte Absender existiert nicht oder seine Secrets sind nicht lesbar.");
}
