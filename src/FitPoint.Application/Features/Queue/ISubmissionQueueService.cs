using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Queue;

/// <summary>Warteschlange eines Verwaltungs-Zustellpunkts bei FIT-Connect und bewusste Ablehnung einzelner Einreichungen.</summary>
public interface ISubmissionQueueService
{
    Task<Result<IReadOnlyList<QueuedSubmissionDto>>> ListAsync(Guid deliveryPointId, CancellationToken ct);

    /// <summary>Ereignisprotokoll einer wartenden Einreichung, älteste zuerst. Ruft sie nicht ab und speichert nichts.</summary>
    Task<Result<IReadOnlyList<TransferEventDto>>> GetHistoryAsync(
        Guid deliveryPointId, Guid submissionId, Guid caseId, CancellationToken ct);

    /// <summary>Lehnt eine Einreichung ohne Abruf ab und vermerkt das lokal. Liefert null bei Erfolg.</summary>
    Task<Error?> RejectAsync(Guid deliveryPointId, Guid submissionId, RejectQueuedSubmissionRequest request, CancellationToken ct);
}
