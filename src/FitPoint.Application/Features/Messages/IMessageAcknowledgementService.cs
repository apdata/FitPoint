using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Messages;

/// <summary>
/// Quittiert eine abgerufene Einreichung bei FIT-Connect. Erst die Annahme oder Ablehnung entfernt sie aus der
/// Warteschlange des Zustellpunkts und wird dem Absender als Status gemeldet.
/// </summary>
public interface IMessageAcknowledgementService
{
    Task<Result<MessageDetailsDto>> AcceptAsync(Guid messageId, AcceptMessageRequest request, CancellationToken ct);

    Task<Result<MessageDetailsDto>> RejectAsync(Guid messageId, RejectMessageRequest request, CancellationToken ct);
}
