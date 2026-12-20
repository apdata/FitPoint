namespace FitPoint.Desktop.Hosting;

/// <summary>Startparameter aus Umgebungsvariablen (siehe Properties/launchSettings.json).</summary>
internal sealed record DesktopLaunchSettings(string EnvironmentName, Uri? DevServerUrl, int ApiPort, string LogDirectory)
{
    /// <summary>Fester API-Port im Entwicklungsmodus, auf den der Vite-Proxy zeigt.</summary>
    private const int DevelopmentApiPort = 5180;

    public bool IsDevelopment => EnvironmentName == "Development";

    public static DesktopLaunchSettings FromEnvironment()
    {
        string environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";
        string logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitPoint", "logs");

        // Der Vite-Dev-Server wird nur im Entwicklungsmodus verwendet.
        Uri? devServer = environment == "Development"
            && Uri.TryCreate(Environment.GetEnvironmentVariable("FITPOINT_DEV_SERVER_URL"), UriKind.Absolute, out Uri? uri)
                ? uri
                : null;

        return new DesktopLaunchSettings(environment, devServer, devServer is null ? 0 : DevelopmentApiPort, logDirectory);
    }
}
