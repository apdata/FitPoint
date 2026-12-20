using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Messages;

public interface IMessageHistoryService
{
    /// <summary>Ruft das Protokoll einer Nachricht bei FIT-Connect ab, älteste Ereignisse zuerst.</summary>
    Task<Result<IReadOnlyList<TransferEventDto>>> GetAsync(Guid messageId, CancellationToken ct);
}
