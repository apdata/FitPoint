namespace FitPoint.Application.Features.Dashboard;

public sealed record MessageSummaryDto(
    Guid Id,
    string DeliveryPointName,
    string? Subject,
    string? MessageType,
    string Status,
    DateTimeOffset Timestamp);
