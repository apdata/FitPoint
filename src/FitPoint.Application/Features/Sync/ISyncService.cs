using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Sync;

/// <summary>Ruft neue Einreichungen der aktiven Verwaltungs-Zustellpunkte ab, speichert und quittiert sie.</summary>
public interface ISyncService
{
    Task<SyncResultDto> SyncAllAsync(CancellationToken ct);

    Task<Result<DeliveryPointSyncResultDto>> SyncAsync(Guid deliveryPointId, CancellationToken ct);
}
