using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.DeliveryPoints;

public interface IDeliveryPointService
{
    Task<IReadOnlyList<DeliveryPointListItemDto>> ListAsync(string? search, bool includeInactive, CancellationToken ct);

    Task<Result<DeliveryPointDetailsDto>> GetAsync(Guid id, CancellationToken ct);

    Task<Result<DeliveryPointDetailsDto>> CreateAsync(SaveDeliveryPointRequest request, CancellationToken ct);

    Task<Result<DeliveryPointDetailsDto>> UpdateAsync(Guid id, SaveDeliveryPointRequest request, CancellationToken ct);

    /// <summary>Löscht einen Zustellpunkt ohne Nachrichten; sonst muss er deaktiviert werden. Liefert null bei Erfolg.</summary>
    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);

    Task<Result<DeliveryPointDetailsDto>> AddKeyAsync(Guid id, AddKeyRequest request, CancellationToken ct);

    Task<Result<DeliveryPointDetailsDto>> RemoveKeyAsync(Guid id, Guid keyId, CancellationToken ct);

    /// <summary>Meldet sich mit den Zugangsdaten an und liest die Konfiguration des Zustellpunkts bei FIT-Connect.</summary>
    Task<Result<ConnectionTestResultDto>> TestConnectionAsync(Guid id, CancellationToken ct);
}
