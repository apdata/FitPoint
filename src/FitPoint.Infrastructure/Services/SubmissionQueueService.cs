using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Queue;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Zeigt die Warteschlange bei FIT-Connect und lehnt einzelne Einreichungen auf ausdrücklichen Wunsch ab,
/// z. B. wenn sie mit einem verlorenen Schlüssel verschlüsselt wurden und sonst jeden Abruf blockieren.
/// </summary>
internal sealed class SubmissionQueueService(
    FitPointDbContext db,
    FitConnectConnectionLoader connectionLoader,
    IFitConnectGateway gateway,
    SyncGate gate,
    TimeProvider clock,
    ILogger<SubmissionQueueService> logger) : ISubmissionQueueService
{
    public async Task<Result<IReadOnlyList<QueuedSubmissionDto>>> ListAsync(Guid deliveryPointId, CancellationToken ct)
    {
        Result<DeliveryPoint> loaded = await LoadAsync(deliveryPointId, ct);
        if (!loaded.IsSuccess)
        {
            return loaded.Error!;
        }

        try
        {
            FitConnectConnection connection = connectionLoader.Create(loaded.Value!);
            IReadOnlyList<SubmissionReference> available = await gateway.ListAvailableSubmissionsAsync(connection, ct);
            List<Guid?> ids = [.. available.Select(s => (Guid?)s.SubmissionId)];
            var local = await db.Messages
                .Where(m => m.DeliveryPointId == deliveryPointId
                    && m.Direction == MessageDirection.Incoming
                    && ids.Contains(m.SubmissionId))
                .Select(m => new { m.SubmissionId, m.Id, m.LastError })
                .ToListAsync(ct);

            return Result<IReadOnlyList<QueuedSubmissionDto>>.Success(
            [
                .. available.Select(s =>
                {
                    var message = local.FirstOrDefault(m => m.SubmissionId == s.SubmissionId);
                    return new QueuedSubmissionDto(
                        s.SubmissionId, s.CaseId, s.ServiceIdentifier, s.ServiceName, message?.Id, message?.LastError);
                }),
            ]);
        }
        catch (FitConnectGatewayException ex)
        {
            return Error.Unprocessable("queue-unavailable", ex.Message);
        }
    }

    public async Task<Result<IReadOnlyList<TransferEventDto>>> GetHistoryAsync(
        Guid deliveryPointId, Guid submissionId, Guid caseId, CancellationToken ct)
    {
        Result<DeliveryPoint> loaded = await LoadAsync(deliveryPointId, ct);
        if (!loaded.IsSuccess)
        {
            return loaded.Error!;
        }

        try
        {
            return Result<IReadOnlyList<TransferEventDto>>.Success(await gateway.GetHistoryAsync(
                connectionLoader.Create(loaded.Value!),
                new TransmissionReference(
                    submissionId, caseId, MessageKind.Submission, MessageDirection.Incoming, RecipientDestinationId: null),
                ct));
        }
        catch (FitConnectGatewayException ex)
        {
            return Error.Unprocessable("history-unavailable", ex.Message);
        }
    }

    public async Task<Error?> RejectAsync(
        Guid deliveryPointId, Guid submissionId, RejectQueuedSubmissionRequest request, CancellationToken ct)
    {
        if (!request.Confirmed)
        {
            return Error.Validation(
                "Die Ablehnung muss bestätigt werden.",
                new Dictionary<string, string[]> { ["confirmed"] = ["Bitte bestätigen, dass die Ablehnung endgültig ist."] });
        }

        if (FindingRules.CheckWithoutContent(request.Findings) is { } invalid)
        {
            return invalid;
        }

        Result<DeliveryPoint> loaded = await LoadAsync(deliveryPointId, ct);
        if (!loaded.IsSuccess)
        {
            return loaded.Error;
        }

        using (await gate.EnterAsync(ct))
        {
            try
            {
                FitConnectConnection connection = connectionLoader.Create(loaded.Value!);
                if (connection.SignatureKey is null)
                {
                    return Error.Unprocessable(
                        "signature-key-missing",
                        "Zum Ablehnen wird der Signaturschlüssel des Zustellpunkts benötigt, denn die Ablehnung wird damit signiert.");
                }

                IReadOnlyList<SubmissionReference> available = await gateway.ListAvailableSubmissionsAsync(connection, ct);
                SubmissionReference? submission = available.FirstOrDefault(s => s.SubmissionId == submissionId);
                if (submission is null)
                {
                    return Error.NotFound(
                        "submission-not-queued", "Die Einreichung liegt nicht (mehr) in der Warteschlange dieses Zustellpunkts.");
                }

                await gateway.RejectUnreadSubmissionAsync(connection, submission, request.Findings!, ct);
                await RecordAsync(deliveryPointId, submission, request.Findings!, ct);
                logger.LogInformation(
                    "Einreichung {SubmissionId} von Zustellpunkt {DeliveryPointId} ohne Abruf abgelehnt ({Reasons})",
                    submissionId, deliveryPointId, string.Join(", ", request.Findings!.Select(f => f.Type)));
                return null;
            }
            catch (FitConnectGatewayException ex)
            {
                logger.LogWarning(ex, "Ablehnung von Einreichung {SubmissionId} fehlgeschlagen", submissionId);
                return Error.Unprocessable("reject-failed", ex.Message);
            }
        }
    }

    /// <summary>Vermerkt die Ablehnung als eingehende Nachricht ohne Inhalt, damit sie nachvollziehbar bleibt.</summary>
    private async Task RecordAsync(
        Guid deliveryPointId, SubmissionReference submission, IReadOnlyList<Finding> findings, CancellationToken ct)
    {
        Message? message = await db.Messages.FirstOrDefaultAsync(
            m => m.DeliveryPointId == deliveryPointId
                && m.Direction == MessageDirection.Incoming
                && m.SubmissionId == submission.SubmissionId,
            ct);
        if (message is null)
        {
            message = new Message
            {
                Id = Guid.CreateVersion7(),
                Direction = MessageDirection.Incoming,
                DeliveryPointId = deliveryPointId,
                SubmissionId = submission.SubmissionId,
                CaseId = submission.CaseId,
                Subject = submission.ServiceName ?? submission.ServiceIdentifier,
                MessageType = submission.ServiceIdentifier,
                CreatedAt = clock.GetUtcNow(),
            };
            db.Messages.Add(message);
        }

        message.Status = MessageStatus.Rejected;
        message.LastError = (message.OriginalPayload is null ? "Ohne Abruf abgelehnt: " : "Abgelehnt: ")
            + string.Join("; ", findings.Select(FindingMapper.Describe));
        await db.SaveChangesAsync(ct);
    }

    private async Task<Result<DeliveryPoint>> LoadAsync(Guid deliveryPointId, CancellationToken ct)
    {
        DeliveryPoint? deliveryPoint = await db.DeliveryPoints
            .Include(d => d.Credential)
            .Include(d => d.Keys)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == deliveryPointId, ct);
        if (deliveryPoint is null)
        {
            return Error.NotFound("delivery-point-not-found", "Der Zustellpunkt wurde nicht gefunden.");
        }

        return deliveryPoint.Type == DeliveryPointType.Administration
            ? deliveryPoint
            : Error.Unprocessable(
                "queue-not-supported", "Eine Warteschlange haben nur Verwaltungs-Zustellpunkte (Typ A).");
    }
}
