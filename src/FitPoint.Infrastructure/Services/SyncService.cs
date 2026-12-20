using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Outbox;
using FitPoint.Application.Features.Sync;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Abruf eingehender Einreichungen: abrufen, entschlüsseln und samt Anhängen lokal speichern (Status
/// <see cref="MessageStatus.AwaitingAcknowledgement"/>). Bei FIT-Connect bleibt die Einreichung in der Warteschlange,
/// bis sie in der Inbox angenommen oder abgelehnt wird. Onlinedienste (Typ C) holen auf demselben Weg Antworten ab.
/// </summary>
internal sealed class SyncService(
    FitPointDbContext db,
    FitConnectConnectionLoader connectionLoader,
    IFitConnectGateway gateway,
    IOutboxService outbox,
    SyncGate gate,
    TimeProvider clock,
    ILogger<SyncService> logger) : ISyncService
{
    public async Task<SyncResultDto> SyncAllAsync(CancellationToken ct)
    {
        DateTimeOffset startedAt = clock.GetUtcNow();
        List<Guid> ids = await db.DeliveryPoints
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => d.Id)
            .ToListAsync(ct);

        List<DeliveryPointSyncResultDto> results = [];
        using (await gate.EnterAsync(ct))
        {
            foreach (Guid id in ids)
            {
                results.Add(await SyncDeliveryPointAsync(id, ct));
            }

            // Danach den Zustellstatus versendeter Einreichungen abgleichen, z. B. Annahmen eigener Zustellpunkte.
            int updated = await outbox.RefreshOpenAsync(ct);
            return new SyncResultDto(startedAt, results, updated);
        }
    }

    public async Task<Result<DeliveryPointSyncResultDto>> SyncAsync(Guid deliveryPointId, CancellationToken ct)
    {
        if (!await db.DeliveryPoints.AnyAsync(d => d.Id == deliveryPointId, ct))
        {
            return Error.NotFound("delivery-point-not-found", "Der Zustellpunkt wurde nicht gefunden.");
        }

        using (await gate.EnterAsync(ct))
        {
            return await SyncDeliveryPointAsync(deliveryPointId, ct);
        }
    }

    private async Task<DeliveryPointSyncResultDto> SyncDeliveryPointAsync(Guid id, CancellationToken ct)
    {
        DeliveryPoint deliveryPoint = await db.DeliveryPoints
            .Include(d => d.Credential)
            .Include(d => d.Keys)
            .FirstAsync(d => d.Id == id, ct);

        Counter counter = new();
        string? error;
        try
        {
            FitConnectConnection connection = connectionLoader.Create(deliveryPoint);
            error = MissingKeys(connection) ?? await ReceiveAllAsync(connection, counter, ct);
        }
        catch (FitConnectGatewayException ex)
        {
            logger.LogWarning(ex, "Abruf für Zustellpunkt {DeliveryPointId} fehlgeschlagen", id);
            error = ex.Message;
        }

        await RecordOutcomeAsync(deliveryPoint, error, ct);
        logger.LogInformation(
            "Abruf für Zustellpunkt {DeliveryPointId}: {Received} neu, {Awaiting} zu bestätigen, {Pending} fehlerhaft",
            id, counter.Received, counter.Awaiting, counter.Pending);
        return new DeliveryPointSyncResultDto(
            id, deliveryPoint.Name, error is null, counter.Received, counter.Awaiting, counter.Pending, error);
    }

    private static string? MissingKeys(FitConnectConnection connection) =>
        connection.Type == DeliveryPointType.Administration && connection.DecryptionKeys.Count == 0
            ? "Es ist kein Entschlüsselungsschlüssel hinterlegt."
            : null;

    /// <summary>
    /// Speichert neue Einreichungen bzw. Antworten samt Anhängen. Bereits gespeicherte bleiben unberührt, bis sie in der Inbox
    /// angenommen oder abgelehnt werden. Liefert die erste Fehlermeldung oder null.
    /// </summary>
    private async Task<string?> ReceiveAllAsync(FitConnectConnection connection, Counter counter, CancellationToken ct)
    {
        IReadOnlyList<Available> available = connection.Type == DeliveryPointType.Administration
            ? [.. (await gateway.ListAvailableSubmissionsAsync(connection, ct)).Select(s => new Available(s.SubmissionId, s.CaseId, s))]
            : [.. (await gateway.ListAvailableRepliesAsync(connection, ct)).Select(r => new Available(r.ReplyId, r.CaseId, null))];
        List<Guid?> ids = [.. available.Select(a => (Guid?)a.Id)];
        HashSet<Guid?> stored = [.. await db.Messages
            .Where(m => m.DeliveryPointId == connection.DeliveryPointId
                && m.Direction == MessageDirection.Incoming
                && ids.Contains(m.SubmissionId))
            .Select(m => m.SubmissionId)
            .ToListAsync(ct)];

        string? firstError = null;
        foreach (Available item in available)
        {
            if (stored.Contains(item.Id))
            {
                counter.Awaiting++;
                continue;
            }

            try
            {
                await ReceiveAsync(connection, item, ct);
                counter.Received++;
                counter.Awaiting++;
            }
            catch (FitConnectGatewayException ex)
            {
                // Bleibt in der Warteschlange und wird beim nächsten Abruf erneut versucht.
                logger.LogWarning(ex, "Einreichung oder Antwort {SubmissionId} konnte nicht abgerufen werden", item.Id);
                counter.Pending++;
                firstError ??= $"{(item.Submission is null ? "Antwort" : "Einreichung")} {item.Id}: {ex.Message}";
            }
        }

        return firstError;
    }

    private async Task ReceiveAsync(FitConnectConnection connection, Available item, CancellationToken ct)
    {
        IReceivedSubmission submission = item.Submission is { } reference
            ? await gateway.ReceiveSubmissionAsync(connection, reference, ct)
            : await gateway.ReceiveReplyAsync(
                connection,
                new ReplyReference(item.Id, item.CaseId),
                await connectionLoader.LoadReplyKeyAsync(connection.DeliveryPointId, item.CaseId, ct),
                ct);

        // Betreff und Bezug einer Antwort kommen von der eigenen Einreichung im selben Vorgang.
        var original = item.Submission is not null
            ? null
            : await db.Messages
                .Where(m => m.DeliveryPointId == connection.DeliveryPointId
                    && m.CaseId == item.CaseId
                    && m.ProtectedReplyKey != null)
                .Select(m => new { m.Id, m.Subject, m.MessageType })
                .FirstOrDefaultAsync(ct);
        string? service = submission.ServiceIdentifier ?? original?.MessageType;
        Message message = new()
        {
            Id = Guid.CreateVersion7(),
            Direction = MessageDirection.Incoming,
            Kind = item.Submission is null ? MessageKind.Reply : MessageKind.Submission,
            ReplyToMessageId = original?.Id,
            DeliveryPointId = connection.DeliveryPointId,
            SubmissionId = item.Id,
            CaseId = item.CaseId,
            Subject = original is null ? submission.ServiceName ?? service : Truncate("Antwort: " + (original.Subject ?? service), 500),
            MessageType = service,
            Format = submission.Format,
            Status = MessageStatus.AwaitingAcknowledgement,
            OriginalPayload = submission.Data,
            DataSchemaUri = submission.DataSchemaUri,
            MetadataJson = submission.MetadataJson,
            ReceiveReport = Truncate(submission.ReportDescription, 8000),
            IsAcceptable = submission.IsAcceptable,
            ReplyEncryptionKey = submission.ReplyChannel?.PublicKey,
            ReplyDestinationId = submission.ReplyChannel?.DestinationId,
            ExternalReplyChannelJson = ExternalReplyChannels.Serialize(submission.ExternalReplyChannel),
            ReplySchemasJson = submission.ReplyChannel is { } channel ? ReplySchemas.Serialize(channel.Schemas) : null,
            CreatedAt = clock.GetUtcNow(),
            TransferredAt = submission.SubmittedAt,
        };
        foreach (ReceivedAttachment attachment in submission.Attachments)
        {
            message.Attachments.Add(new MessageAttachment
            {
                Id = Guid.CreateVersion7(),
                MessageId = message.Id,
                AttachmentId = attachment.AttachmentId,
                FileName = Truncate(attachment.FileName, 260),
                MimeType = Truncate(attachment.MimeType, 200)!,
                Description = Truncate(attachment.Description, 2000),
                Purpose = attachment.Purpose,
                Size = attachment.Content.LongLength,
                Content = attachment.Content,
            });
        }

        db.Messages.Add(message);
        await db.SaveChangesAsync(ct);

        // Anhänge nicht für den restlichen Abruf im Speicher halten.
        foreach (MessageAttachment attachment in message.Attachments)
        {
            db.Entry(attachment).State = EntityState.Detached;
        }

        db.Entry(message).State = EntityState.Detached;
    }

    private static string? Truncate(string? value, int max) => value is { Length: > 0 } v && v.Length > max ? v[..max] : value;

    private async Task RecordOutcomeAsync(DeliveryPoint deliveryPoint, string? error, CancellationToken ct)
    {
        DateTimeOffset now = clock.GetUtcNow();
        if (error is null)
        {
            deliveryPoint.LastSuccessfulSyncAt = now;
        }
        else if (error != deliveryPoint.LastSyncError)
        {
            // Nur neue Fehler melden, damit die automatische Synchronisierung das Dashboard nicht flutet.
            db.SystemNotices.Add(new SystemNotice
            {
                Id = Guid.CreateVersion7(),
                Severity = SystemNoticeSeverity.Warning,
                Text = $"{deliveryPoint.Name}: {error}",
                CreatedAt = now,
            });
        }

        deliveryPoint.LastSyncError = error;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Abholbereite Einreichung; bei Antworten ist <paramref name="Submission"/> null.</summary>
    private sealed record Available(Guid Id, Guid CaseId, SubmissionReference? Submission);

    private sealed class Counter
    {
        public int Received { get; set; }

        public int Awaiting { get; set; }

        public int Pending { get; set; }
    }
}
