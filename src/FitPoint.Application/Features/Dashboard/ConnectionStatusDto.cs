using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Dashboard;

public sealed record ConnectionStatusDto(FitConnectMode Mode, ConnectionState Status, string? Message);
