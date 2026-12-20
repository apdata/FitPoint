using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Backups;

/// <summary>Sicherungskopien der geöffneten Datenbank.</summary>
public interface IDatabaseBackupService
{
    Task<BackupOverviewDto> ListAsync(CancellationToken ct);

    /// <summary>
    /// Schreibt eine vollständige Kopie im laufenden Betrieb. Automatische Sicherungen werden auf die letzten zehn
    /// begrenzt; von Hand erstellte löscht FitPoint nie.
    /// </summary>
    Task<Result<BackupDto>> CreateAsync(bool automatic, CancellationToken ct);
}
