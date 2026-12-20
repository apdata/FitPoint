namespace FitPoint.Application.Features.Settings;

/// <summary>Lokale Anwendungskonfiguration (außerhalb der Datenbank).</summary>
public interface ISettingsStore
{
    Task<LocalSettings> LoadAsync(CancellationToken ct);

    Task SaveAsync(LocalSettings settings, CancellationToken ct);
}
