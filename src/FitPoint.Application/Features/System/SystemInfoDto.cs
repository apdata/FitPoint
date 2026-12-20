using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.System;

public sealed record SystemInfoDto(
    string Version,
    FitConnectMode FitConnectMode,
    string Environment,
    IReadOnlyList<PackageVersionDto> FitConnectPackages);
