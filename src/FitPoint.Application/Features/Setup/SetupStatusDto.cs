namespace FitPoint.Application.Features.Setup;

public sealed record SetupStatusDto(bool IsConfigured, string? DatabasePath, bool DatabaseExists);
