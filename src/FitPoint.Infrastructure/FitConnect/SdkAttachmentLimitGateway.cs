using Fitko.FitConnect.Client.Client.Management;
using Fitko.FitConnect.Client.Models.Destinations;
using FitPoint.Application.Features.AttachmentLimits;
using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Anhangsgrenzen über das offizielle SDK.</summary>
internal sealed class SdkAttachmentLimitGateway(SdkClientCache clients) : IAttachmentLimitGateway
{
    public Task<DestinationLimitsDto> GetAsync(FitConnectConnection connection, Guid destinationId, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () => ToDto(await Destinations(connection).GetAttachmentLimits(destinationId, ct)));

    public Task<DestinationLimitsDto> RequestChangeAsync(
        FitConnectConnection connection, RequestLimitChangeRequest request, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () => ToDto(await Destinations(connection).RequestLimitChange(
            connection.DestinationId,
            new AttachmentLimit
            {
                MaxNumber = request.MaxCount,
                MaxSizeIndividualBytes = request.MaxFileBytes,
                MaxSizeAggregateBytes = request.MaxTotalBytes,
            },
            request.Reason.Trim(),
            string.IsNullOrWhiteSpace(request.ContactEmail) ? null : request.ContactEmail.Trim(),
            ToSdk(request.Side),
            ct)));

    public Task<DestinationLimitsDto> WithdrawChangeAsync(FitConnectConnection connection, LimitSide side, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () => ToDto(
            await Destinations(connection).WithdrawLimitChangeRequest(connection.DestinationId, ToSdk(side), ct)));

    private IDestinationClient Destinations(FitConnectConnection connection) => clients.Get(connection).Manage().Destinations;

    private static LimitDirection ToSdk(LimitSide side) => side == LimitSide.Send ? LimitDirection.Send : LimitDirection.Receive;

    private static DestinationLimitsDto ToDto(DestinationAttachmentLimit limits) => new(
        ToDto(limits.Attachments?.Platform), ToDto(limits.Attachments?.Receive), ToDto(limits.Attachments?.Send));

    private static AttachmentLimitSideDto ToDto(AttachmentLimitSide? side) => new(
        ToDto(side?.Current),
        side?.ChangeRequest is { } c
            ? new LimitChangeDto(ToDto(c.Values), c.Status.ToString(), c.RequestReason, c.DecisionComment, c.ReceivedAt)
            : null);

    private static AttachmentLimitDto? ToDto(AttachmentLimit? limit) =>
        limit is null ? null : new AttachmentLimitDto(limit.MaxNumber, limit.MaxSizeIndividualBytes, limit.MaxSizeAggregateBytes);
}
