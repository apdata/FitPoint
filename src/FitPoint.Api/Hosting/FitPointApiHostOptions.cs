namespace FitPoint.Api.Hosting;

public sealed class FitPointApiHostOptions
{
    /// <summary>Geheimnis, das jeder API-Aufruf im Header <c>X-FitPoint-Token</c> mitsenden muss.</summary>
    public required string ApiToken { get; init; }

    /// <summary>Port auf 127.0.0.1; 0 wählt einen freien Port.</summary>
    public int Port { get; init; }

    public required string EnvironmentName { get; init; }

    public string ContentRootPath { get; init; } = AppContext.BaseDirectory;

    /// <summary>Verzeichnis der gebauten React-Oberfläche; null, wenn der Vite-Dev-Server genutzt wird.</summary>
    public string? StaticFilesPath { get; init; }

    public string LogDirectory { get; init; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitPoint", "logs");

    /// <summary>Abweichender Pfad der lokalen Konfigurationsdatei (für Tests).</summary>
    public string? SettingsFilePath { get; init; }

    /// <summary>
    /// true: eigener Logger statt des statischen. Nötig, wenn mehrere Hosts in einem Prozess laufen (Tests); sonst
    /// schließt ein Host beim Beenden die Logdatei eines anderen.
    /// </summary>
    public bool PreserveStaticLogger { get; init; }
}
