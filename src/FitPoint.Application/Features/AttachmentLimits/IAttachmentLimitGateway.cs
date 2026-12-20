using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Application.Features.AttachmentLimits;

/// <summary>Anhangsgrenzen bei FIT-Connect. Fehler werden als <see cref="FitConnectGatewayException"/> gemeldet.</summary>
public interface IAttachmentLimitGateway
{
    Task<DestinationLimitsDto> GetAsync(FitConnectConnection connection, Guid destinationId, CancellationToken ct);

    Task<DestinationLimitsDto> RequestChangeAsync(
        FitConnectConnection connection, RequestLimitChangeRequest request, CancellationToken ct);

    Task<DestinationLimitsDto> WithdrawChangeAsync(FitConnectConnection connection, LimitSide side, CancellationToken ct);
}
