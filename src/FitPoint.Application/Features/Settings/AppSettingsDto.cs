namespace FitPoint.Application.Features.Settings;

/// <param name="BackupDirectory">Leer: Ordner „Sicherungen“ neben der Datenbank.</param>
/// <param name="NotificationsEnabled">Windows-Hinweis, wenn der automatische Abruf neue Nachrichten holt.</param>
/// <param name="KeepRunningInTray">Schließen des Fensters lässt FitPoint im Infobereich weiterlaufen.</param>
public sealed record AppSettingsDto(
    AppTheme Theme,
    bool AutoSyncEnabled,
    int SyncIntervalMinutes,
    AppLogLevel LogLevel,
    string? ExportDirectory,
    bool AutoBackupEnabled = false,
    string? BackupDirectory = null,
    bool NotificationsEnabled = true,
    bool KeepRunningInTray = false)
{
    public static AppSettingsDto Default { get; } = new(AppTheme.System, false, 15, AppLogLevel.Information, null);
}
