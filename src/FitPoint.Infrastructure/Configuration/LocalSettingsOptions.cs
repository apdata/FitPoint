namespace FitPoint.Infrastructure.Configuration;

public sealed class LocalSettingsOptions
{
    /// <summary>Pfad der lokalen Konfigurationsdatei. Standard: %APPDATA%\FitPoint\settings.json.</summary>
    public string FilePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FitPoint", "settings.json");
}
