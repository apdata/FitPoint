using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Settings;

/// <summary>Inhalt der lokalen Konfigurationsdatei.</summary>
/// <param name="DatabasePath">Zuletzt geöffnete Datenbank.</param>
/// <param name="RecentDatabases">Zuletzt geöffnete Datenbanken, neueste zuerst; null in älteren Dateien.</param>
/// <param name="FitConnectMode">In der Oberfläche gewählter Modus; null: Vorgabe aus der Konfiguration.</param>
public sealed record LocalSettings(
    string? DatabasePath,
    AppSettingsDto App,
    IReadOnlyList<string>? RecentDatabases = null,
    FitConnectMode? FitConnectMode = null)
{
    public const int MaxRecentDatabases = 5;

    public static LocalSettings Empty { get; } = new(null, AppSettingsDto.Default);

    /// <summary>Wie <see cref="RecentDatabases"/>; ältere Dateien kennen nur <see cref="DatabasePath"/>.</summary>
    public IReadOnlyList<string> GetRecentDatabases() => RecentDatabases ?? (DatabasePath is null ? [] : [DatabasePath]);

    /// <summary>Setzt die Datenbank an die Spitze der Liste.</summary>
    public LocalSettings WithOpenedDatabase(string path) => this with
    {
        DatabasePath = path,
        RecentDatabases =
        [
            .. GetRecentDatabases()
                .Where(p => !string.Equals(p, path, StringComparison.OrdinalIgnoreCase))
                .Prepend(path)
                .Take(MaxRecentDatabases),
        ],
    };
}
