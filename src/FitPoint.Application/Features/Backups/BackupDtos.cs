namespace FitPoint.Application.Features.Backups;

public sealed record BackupDto(string FileName, DateTimeOffset CreatedAt, long Size, bool IsAutomatic);

/// <param name="Directory">Ordner, in den gesichert wird.</param>
/// <param name="Backups">Sicherungen der geöffneten Datenbank, neueste zuerst.</param>
public sealed record BackupOverviewDto(string Directory, IReadOnlyList<BackupDto> Backups);
