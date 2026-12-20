using FitPoint.Application.Features.Settings;
using FitPoint.Application.Features.Setup;
using FitPoint.Domain.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Persistence;

internal sealed class DatabaseSetupService(
    DatabaseLocation location,
    DatabaseInspector inspector,
    ISettingsStore settingsStore,
    ILogger<DatabaseSetupService> logger) : IDatabaseSetupService
{
    public Task<SetupStatusDto> GetStatusAsync(CancellationToken ct)
    {
        string? path = location.ConfiguredPath;
        return Task.FromResult(new SetupStatusDto(location.IsReady, path, path is not null && File.Exists(path)));
    }

    // Ob die Dateien noch existieren, zeigt erst das Öffnen: Ein fehlendes Netzlaufwerk würde den Start sonst lange aufhalten.
    public async Task<IReadOnlyList<string>> GetRecentAsync(CancellationToken ct) =>
        (await settingsStore.LoadAsync(ct)).GetRecentDatabases();

    public async Task<Result<DatabaseTestResultDto>> TestAsync(string path, CancellationToken ct)
    {
        if (DatabasePathRules.Validate(path) is { } error)
        {
            return error;
        }

        DatabaseState state = await inspector.InspectAsync(path, ct);
        return new DatabaseTestResultDto(
            state.CanConnect,
            state.FileExists,
            state.IsFitPointDatabase,
            state.PendingMigrations,
            Describe(state));
    }

    public async Task<Result<SetupStatusDto>> CreateAsync(string path, CancellationToken ct)
    {
        if (DatabasePathRules.Validate(path) is { } error)
        {
            return error;
        }

        if (File.Exists(path))
        {
            return Error.Conflict("database-exists", "Am gewählten Speicherort existiert bereits eine Datei. Sie wird nicht überschrieben.");
        }

        if (!Directory.Exists(Path.GetDirectoryName(path)))
        {
            return Error.NotFound("directory-not-found", "Das Verzeichnis existiert nicht.");
        }

        await MigrateAsync(path, ct);
        logger.LogInformation("Neue Datenbank angelegt: {DatabasePath}", path);
        return await ActivateAsync(path, ct);
    }

    public async Task<Result<SetupStatusDto>> OpenAsync(string path, bool applyMigrations, CancellationToken ct)
    {
        if (DatabasePathRules.Validate(path) is { } error)
        {
            return error;
        }

        DatabaseState state = await inspector.InspectAsync(path, ct);
        if (!state.FileExists)
        {
            return Error.NotFound("database-not-found", "Die Datenbankdatei wurde nicht gefunden.");
        }

        if (!state.IsUsable)
        {
            return Error.Unprocessable("not-a-fitpoint-database", Describe(state));
        }

        if (state.PendingMigrations.Count > 0)
        {
            if (!applyMigrations)
            {
                return Error.Conflict("migrations-pending", "Die Datenbank muss aktualisiert werden. Bitte vorher eine Sicherung anlegen.");
            }

            await MigrateAsync(path, ct);
            logger.LogInformation(
                "Datenbank {DatabasePath} migriert ({MigrationCount} Migrationen)", path, state.PendingMigrations.Count);
        }

        return await ActivateAsync(path, ct);
    }

    private static async Task MigrateAsync(string path, CancellationToken ct)
    {
        await using FitPointDbContext db = new(SqliteDbContextOptions.For(path));
        await db.Database.MigrateAsync(ct);
    }

    private async Task<SetupStatusDto> ActivateAsync(string path, CancellationToken ct)
    {
        LocalSettings settings = await settingsStore.LoadAsync(ct);
        await settingsStore.SaveAsync(settings.WithOpenedDatabase(path), ct);

        // Verbindungen zur bisherigen Datei schließen, damit sie nicht gesperrt bleibt.
        SqliteConnection.ClearAllPools();
        location.Set(path, isReady: true);
        logger.LogInformation("Aktive Datenbank: {DatabasePath}", path);
        return new SetupStatusDto(true, path, true);
    }

    private static string Describe(DatabaseState state) => state switch
    {
        { FileExists: false } => "Die Datei existiert noch nicht und kann neu angelegt werden.",
        { CanConnect: false } => "Die Datei ist keine lesbare SQLite-Datenbank.",
        { IsUsable: false } => "Die Datei ist keine FitPoint-Datenbank.",
        { PendingMigrations.Count: > 0 } => $"FitPoint-Datenbank gefunden; {state.PendingMigrations.Count} Aktualisierung(en) ausstehend.",
        _ => "FitPoint-Datenbank gefunden und aktuell.",
    };
}
