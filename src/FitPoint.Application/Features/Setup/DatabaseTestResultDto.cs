namespace FitPoint.Application.Features.Setup;

public sealed record DatabaseTestResultDto(
    bool CanConnect,
    bool FileExists,
    bool IsFitPointDatabase,
    IReadOnlyList<string> PendingMigrations,
    string Message);
