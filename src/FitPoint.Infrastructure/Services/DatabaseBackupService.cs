using System.Globalization;
using System.Text.RegularExpressions;
using FitPoint.Application.Features.Backups;
using FitPoint.Application.Features.Settings;
using FitPoint.Domain.Common;
using FitPoint.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class DatabaseBackupService(
    DatabaseLocation database,
    ISettingsStore settingsStore,
    TimeProvider clock,
    ILogger<DatabaseBackupService> logger) : IDatabaseBackupService
{
    public const int KeptAutomaticBackups = 10;

    private const string TimestampFormat = "yyyyMMdd-HHmmss";

    public async Task<BackupOverviewDto> ListAsync(CancellationToken ct)
    {
        string path = database.GetReadyPath();
        string directory = await GetDirectoryAsync(path, ct);
        return new BackupOverviewDto(directory, Find(directory, path));
    }

    public async Task<Result<BackupDto>> CreateAsync(bool automatic, CancellationToken ct)
    {
        string path = database.GetReadyPath();
        string directory = await GetDirectoryAsync(path, ct);
        string timestamp = clock.GetLocalNow().ToString(TimestampFormat, CultureInfo.InvariantCulture);
        string fileName = $"{Path.GetFileNameWithoutExtension(path)}_{(automatic ? "auto_" : "")}{timestamp}.db";
        string target = Path.Combine(directory, fileName);
        string temporary = target + ".tmp";
        try
        {
            Directory.CreateDirectory(directory);
            await using (SqliteConnection connection = new(SqliteDbContextOptions.ConnectionString(path)))
            {
                await connection.OpenAsync(ct);
                await using SqliteCommand command = connection.CreateCommand();
                command.CommandText = "VACUUM INTO $target"; // in sich stimmige Kopie, auch während andere schreiben
                command.Parameters.AddWithValue("$target", temporary);
                await command.ExecuteNonQueryAsync(ct);
            }

            // Erst die fertige Kopie erhält den endgültigen Namen; ein Abbruch hinterlässt keine scheinbare Sicherung.
            File.Move(temporary, target);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            logger.LogError(ex, "Sicherung der Datenbank fehlgeschlagen");
            DeleteTemporary(temporary);
            return Error.Unprocessable("backup-failed", $"Die Sicherung konnte nicht geschrieben werden: {ex.Message}");
        }

        logger.LogInformation("Datenbank gesichert: {FileName}", fileName);
        if (automatic)
        {
            DeleteOldAutomaticBackups(directory, path);
        }

        return Find(directory, path).First(b => b.FileName == fileName);
    }

    private async Task<string> GetDirectoryAsync(string databasePath, CancellationToken ct)
    {
        LocalSettings settings = await settingsStore.LoadAsync(ct);
        return string.IsNullOrWhiteSpace(settings.App.BackupDirectory)
            ? Path.Combine(Path.GetDirectoryName(databasePath)!, "Sicherungen")
            : settings.App.BackupDirectory.Trim();
    }

    /// <summary>Findet nur Dateien, deren Name genau dem Muster dieser Datenbank entspricht.</summary>
    private static List<BackupDto> Find(string directory, string databasePath)
    {
        if (!Directory.Exists(directory))
        {
            return [];
        }

        Regex pattern = new($@"^{Regex.Escape(Path.GetFileNameWithoutExtension(databasePath))}_(auto_)?(\d{{8}}-\d{{6}})\.db$");
        List<BackupDto> backups = [];
        foreach (FileInfo file in new DirectoryInfo(directory).EnumerateFiles("*.db"))
        {
            Match match = pattern.Match(file.Name);
            if (match.Success && DateTime.TryParseExact(
                match.Groups[2].Value, TimestampFormat, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out DateTime createdAt))
            {
                backups.Add(new BackupDto(file.Name, createdAt, file.Length, match.Groups[1].Success));
            }
        }

        return [.. backups.OrderByDescending(b => b.CreatedAt)];
    }

    private void DeleteOldAutomaticBackups(string directory, string databasePath)
    {
        foreach (BackupDto old in Find(directory, databasePath).Where(b => b.IsAutomatic).Skip(KeptAutomaticBackups))
        {
            try
            {
                File.Delete(Path.Combine(directory, old.FileName));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Alte Sicherung {FileName} konnte nicht gelöscht werden", old.FileName);
            }
        }
    }

    private void DeleteTemporary(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Unfertige Sicherung konnte nicht gelöscht werden");
        }
    }
}
