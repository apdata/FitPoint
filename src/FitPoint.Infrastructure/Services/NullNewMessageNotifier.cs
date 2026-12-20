using FitPoint.Application.Features.Sync;
using FitPoint.Application.Interfaces;

namespace FitPoint.Infrastructure.Services;

/// <summary>Für Hosts ohne eigene Hinweise, z. B. in Tests.</summary>
internal sealed class NullNewMessageNotifier : INewMessageNotifier
{
    public void NotifyReceived(IReadOnlyList<DeliveryPointSyncResultDto> deliveryPoints)
    {
    }
}
