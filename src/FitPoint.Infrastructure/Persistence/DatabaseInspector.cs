using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Persistence;

/// <summary>Ermittelt den Migrationsstand einer SQLite-Datei, ohne sie zu verändern.</summary>
internal sealed class DatabaseInspector
{
    public async Task<DatabaseState> InspectAsync(string path, CancellationToken ct)
    {
        if (!File.Exists(path))
        {
            return DatabaseState.Missing;
        }

        await using FitPointDbContext db = new(SqliteDbContextOptions.For(path));
        if (!await db.Database.CanConnectAsync(ct))
        {
            return DatabaseState.Unreadable;
        }

        string[] known = [.. db.Database.GetMigrations()];
        string[] applied = [.. await db.Database.GetAppliedMigrationsAsync(ct)];
        bool hasForeignTables = applied.Length == 0 && await HasTablesAsync(db, ct);
        bool isFitPoint = applied.Length > 0 && applied.All(known.Contains);

        if (hasForeignTables || (applied.Length > 0 && !isFitPoint))
        {
            return DatabaseState.Foreign;
        }

        return new DatabaseState(true, true, isFitPoint, [.. known.Except(applied)]);
    }

    private static async Task<bool> HasTablesAsync(FitPointDbContext db, CancellationToken ct)
    {
        int count = await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'")
            .SingleAsync(ct);
        return count > 0;
    }
}
