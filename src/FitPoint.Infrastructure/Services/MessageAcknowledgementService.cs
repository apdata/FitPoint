using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Messages;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Domain.Enums;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Annahme und Ablehnung gespeicherter Einreichungen. Das SDK quittiert nur eine frisch abgerufene Einreichung
/// (geprüfte Authentication-Tags), deshalb wird sie dafür erneut abgerufen; gespeichert bleibt der Stand vom ersten Abruf.
/// </summary>
internal sealed class MessageAcknowledgementService(
    FitPointDbContext db,
    FitConnectConnectionLoader connectionLoader,
    IFitConnectGateway gateway,
    IMessageService messages,
    SyncGate gate,
    ILogger<MessageAcknowledgementService> logger) : IMessageAcknowledgementService
{
    public Task<Result<MessageDetailsDto>> AcceptAsync(Guid messageId, AcceptMessageRequest request, CancellationToken ct) =>
        AcknowledgeAsync(messageId, accept: true, request.Findings ?? [], includeReport: true, ct);

    public Task<Result<MessageDetailsDto>> RejectAsync(Guid messageId, RejectMessageRequest request, CancellationToken ct)
    {
        if (!request.Confirmed)
        {
            return Task.FromResult<Result<MessageDetailsDto>>(Error.Validation(
                "Die Ablehnung muss bestätigt werden.",
                new Dictionary<string, string[]> { ["confirmed"] = ["Bitte bestätigen, dass die Ablehnung endgültig ist."] }));
        }

        return AcknowledgeAsync(messageId, accept: false, request.Findings ?? [], request.IncludeReport, ct);
    }

    private async Task<Result<MessageDetailsDto>> AcknowledgeAsync(
        Guid messageId, bool accept, IReadOnlyList<Finding> findings, bool includeReport, CancellationToken ct)
    {
        using (await gate.EnterAsync(ct))
        {
            Message? message = await db.Messages
                .Include(m => m.DeliveryPoint!).ThenInclude(d => d.Credential)
                .Include(m => m.DeliveryPoint!).ThenInclude(d => d.Keys)
                .FirstOrDefaultAsync(m => m.Id == messageId, ct);
            if (message is null)
            {
                return Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");
            }

            if (message.Direction != MessageDirection.Incoming || message.Status != MessageStatus.AwaitingAcknowledgement
                || message.SubmissionId is not { } submissionId || message.CaseId is not { } caseId)
            {
                return Error.Conflict("message-not-awaiting", "Die Nachricht wartet nicht auf eine Bestätigung.");
            }

            List<Guid> attachmentIds = await db.MessageAttachments
                .Where(a => a.MessageId == messageId).Select(a => a.AttachmentId).ToListAsync(ct);
            if (FindingRules.Check(findings, attachmentIds) is { } invalid)
            {
                return invalid;
            }

            try
            {
                FitConnectConnection connection = connectionLoader.Create(message.DeliveryPoint!);
                if (message.Kind == MessageKind.Submission && connection.SignatureKey is null)
                {
                    return Error.Unprocessable(
                        "signature-key-missing",
                        "Zum Annehmen oder Ablehnen wird der Signaturschlüssel des Zustellpunkts benötigt.");
                }

                IReceivedSubmission submission = message.Kind == MessageKind.Reply
                    ? await gateway.ReceiveReplyAsync(
                        connection,
                        new ReplyReference(submissionId, caseId),
                        await connectionLoader.LoadReplyKeyAsync(connection.DeliveryPointId, caseId, ct),
                        ct)
                    : await gateway.ReceiveSubmissionAsync(
                        connection, new SubmissionReference(submissionId, caseId, message.MessageType, message.Subject), ct);
                if (accept)
                {
                    await submission.AcceptAsync(findings, ct);
                    message.Status = MessageStatus.Received;
                }
                else
                {
                    await submission.RejectAsync(findings, includeReport, ct);
                    message.Status = MessageStatus.Rejected;
                }

                message.LastError = null;
                await db.SaveChangesAsync(ct);
                logger.LogInformation(
                    "Einreichung {SubmissionId} {Decision}", submissionId, accept ? "angenommen" : "abgelehnt");
            }
            catch (FitConnectGatewayException ex)
            {
                logger.LogWarning(ex, "Quittung für Einreichung {SubmissionId} fehlgeschlagen", submissionId);
                return Error.Unprocessable(accept ? "accept-failed" : "reject-failed", ex.Message);
            }
        }

        return await messages.GetAsync(messageId, ct);
    }
}
