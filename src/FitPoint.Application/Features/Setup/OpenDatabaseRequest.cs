namespace FitPoint.Application.Features.Setup;

public sealed record OpenDatabaseRequest(string Path, bool ApplyMigrations);
