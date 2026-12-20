namespace FitPoint.Application.Features.Sync;

public sealed record DeliveryPointSyncResultDto(
    Guid DeliveryPointId,
    string Name,
    bool Success,
    int Received,
    int AwaitingAcknowledgement,
    int Pending,
    string? Error);

/// <param name="OutgoingStatusUpdates">Anzahl versendeter Einreichungen, deren Status sich geändert hat.</param>
public sealed record SyncResultDto(
    DateTimeOffset StartedAt,
    IReadOnlyList<DeliveryPointSyncResultDto> DeliveryPoints,
    int OutgoingStatusUpdates);
