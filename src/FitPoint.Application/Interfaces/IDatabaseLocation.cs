namespace FitPoint.Application.Interfaces;

/// <summary>Aktuell verwendete SQLite-Datenbank. Erst wenn sie bereit ist, sind Datenzugriffe möglich.</summary>
public interface IDatabaseLocation
{
    /// <summary>Pfad der zuletzt gewählten Datenbank, auch wenn sie noch nicht bereit ist.</summary>
    string? ConfiguredPath { get; }

    /// <summary>True, wenn die Datenbank existiert und keine Migrationen ausstehen.</summary>
    bool IsReady { get; }
}
