namespace FitPoint.Application.Features.FitConnect;

public sealed record ConnectionTestResultDto(
    bool Success,
    string Message,
    DestinationInfoDto? Destination,
    DateTimeOffset TestedAt);
