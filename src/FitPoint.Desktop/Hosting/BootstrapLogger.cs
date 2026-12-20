using Serilog;

namespace FitPoint.Desktop.Hosting;

/// <summary>Logger für die Startphase, bis die API ihren vollständigen Logger aufgebaut hat.</summary>
internal static class BootstrapLogger
{
    public static ILogger Create(string logDirectory) =>
        new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(logDirectory, "fitpoint-.log"), rollingInterval: RollingInterval.Day, retainedFileCountLimit: 30)
            .CreateBootstrapLogger();
}
