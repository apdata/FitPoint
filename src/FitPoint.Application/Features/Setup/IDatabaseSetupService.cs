using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Setup;

/// <summary>Auswahl, Prüfung, Anlage und Wechsel der SQLite-Datenbank.</summary>
public interface IDatabaseSetupService
{
    Task<SetupStatusDto> GetStatusAsync(CancellationToken ct);

    /// <summary>Pfade der zuletzt geöffneten Datenbanken, neueste zuerst, höchstens fünf.</summary>
    Task<IReadOnlyList<string>> GetRecentAsync(CancellationToken ct);

    Task<Result<DatabaseTestResultDto>> TestAsync(string path, CancellationToken ct);

    /// <summary>Legt eine neue Datenbank an. Eine vorhandene Datei wird nie überschrieben.</summary>
    Task<Result<SetupStatusDto>> CreateAsync(string path, CancellationToken ct);

    /// <summary>Öffnet eine bestehende FitPoint-Datenbank; Migrationen nur mit ausdrücklicher Zustimmung.</summary>
    Task<Result<SetupStatusDto>> OpenAsync(string path, bool applyMigrations, CancellationToken ct);
}
