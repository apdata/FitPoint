namespace FitPoint.Infrastructure.Persistence;

internal sealed record DatabaseState(
    bool FileExists,
    bool CanConnect,
    bool IsFitPointDatabase,
    IReadOnlyList<string> PendingMigrations)
{
    public static DatabaseState Missing { get; } = new(false, false, false, []);

    public static DatabaseState Unreadable { get; } = new(true, false, false, []);

    public static DatabaseState Foreign { get; } = new(true, true, false, []);

    /// <summary>Leere Datei oder FitPoint-Datenbank, die migriert werden kann.</summary>
    public bool IsUsable => CanConnect && (IsFitPointDatabase || PendingMigrations.Count > 0);
}
