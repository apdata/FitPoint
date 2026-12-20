using System.Collections.Concurrent;
using FitPoint.Application.Features.AttachmentLimits;
using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Simuliert Anhangsgrenzen; Anträge bleiben bis zum Programmende offen.</summary>
internal sealed class MockAttachmentLimitGateway(TimeProvider clock) : IAttachmentLimitGateway
{
    private const long Megabyte = 1024 * 1024;

    private readonly ConcurrentDictionary<(Guid DestinationId, LimitSide Side), LimitChangeDto> _changes = new();

    public Task<DestinationLimitsDto> GetAsync(FitConnectConnection connection, Guid destinationId, CancellationToken ct) =>
        Task.FromResult(new DestinationLimitsDto(
            new AttachmentLimitDto(100, 100 * Megabyte, 500 * Megabyte),
            new AttachmentLimitSideDto(
                new AttachmentLimitDto(5, 5 * Megabyte, 10 * Megabyte), _changes.GetValueOrDefault((destinationId, LimitSide.Receive))),
            new AttachmentLimitSideDto(
                new AttachmentLimitDto(20, 20 * Megabyte, 40 * Megabyte), _changes.GetValueOrDefault((destinationId, LimitSide.Send)))));

    public Task<DestinationLimitsDto> RequestChangeAsync(
        FitConnectConnection connection, RequestLimitChangeRequest request, CancellationToken ct)
    {
        _changes[(connection.DestinationId, request.Side)] = new LimitChangeDto(
            new AttachmentLimitDto(request.MaxCount, request.MaxFileBytes, request.MaxTotalBytes),
            "Pending", request.Reason, null, clock.GetUtcNow());
        return GetAsync(connection, connection.DestinationId, ct);
    }

    public Task<DestinationLimitsDto> WithdrawChangeAsync(FitConnectConnection connection, LimitSide side, CancellationToken ct)
    {
        _changes.TryRemove((connection.DestinationId, side), out _);
        return GetAsync(connection, connection.DestinationId, ct);
    }
}
