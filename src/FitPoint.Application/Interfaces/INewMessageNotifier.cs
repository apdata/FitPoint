using FitPoint.Application.Features.Sync;

namespace FitPoint.Application.Interfaces;

/// <summary>Meldet neue Nachrichten aus dem automatischen Abruf außerhalb der Oberfläche, z. B. als Windows-Hinweis.</summary>
public interface INewMessageNotifier
{
    /// <param name="deliveryPoints">Zustellpunkte mit mindestens einer neuen Nachricht.</param>
    void NotifyReceived(IReadOnlyList<DeliveryPointSyncResultDto> deliveryPoints);
}
