using FitPoint.Application.Interfaces;

namespace FitPoint.Infrastructure.Persistence;

/// <summary>Hält die aktive Datenbank im Speicher. Nach dem Start leer, bis der Nutzer eine Datenbank öffnet.</summary>
internal sealed class DatabaseLocation : IDatabaseLocation
{
    private readonly Lock gate = new();

    public string? ConfiguredPath { get; private set; }

    public bool IsReady { get; private set; }

    public void Set(string? path, bool isReady)
    {
        lock (gate)
        {
            ConfiguredPath = path;
            IsReady = isReady && path is not null;
        }
    }

    public string GetReadyPath()
    {
        lock (gate)
        {
            return IsReady && ConfiguredPath is not null
                ? ConfiguredPath
                : throw new InvalidOperationException("Datenzugriff ohne eingerichtete Datenbank.");
        }
    }
}
