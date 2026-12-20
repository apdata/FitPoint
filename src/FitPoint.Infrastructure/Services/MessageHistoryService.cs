using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Messages;
using FitPoint.Domain.Common;
using FitPoint.Infrastructure.FitConnect;
using FitPoint.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Services;

internal sealed class MessageHistoryService(
    FitPointDbContext db, FitConnectConnectionLoader connectionLoader, IFitConnectGateway gateway) : IMessageHistoryService
{
    public async Task<Result<IReadOnlyList<TransferEventDto>>> GetAsync(Guid messageId, CancellationToken ct)
    {
        var message = await db.Messages
            .Where(m => m.Id == messageId)
            .Select(m => new { m.DeliveryPointId, m.SubmissionId, m.CaseId, m.Kind, m.Direction, m.RecipientDestinationId })
            .FirstOrDefaultAsync(ct);
        if (message is null)
        {
            return Error.NotFound("message-not-found", "Die Nachricht wurde nicht gefunden.");
        }

        if (message.SubmissionId is not { } id || message.CaseId is not { } caseId)
        {
            return Error.Unprocessable("message-not-sent", "Die Nachricht wurde nicht übertragen; es gibt keinen Verlauf bei FIT-Connect.");
        }

        try
        {
            FitConnectConnection? connection = await connectionLoader.LoadAsync(message.DeliveryPointId, ct);
            return Result<IReadOnlyList<TransferEventDto>>.Success(await gateway.GetHistoryAsync(
                connection!, // der Fremdschlüssel garantiert den Zustellpunkt
                new TransmissionReference(id, caseId, message.Kind, message.Direction, message.RecipientDestinationId),
                ct));
        }
        catch (FitConnectGatewayException ex)
        {
            return Error.Unprocessable("history-unavailable", ex.Message);
        }
    }
}
