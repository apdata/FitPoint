using System.ComponentModel;
using System.Windows;
using FitPoint.Desktop.Hosting;
using FitPoint.Desktop.Services;
using Serilog;

namespace FitPoint.Desktop;

public partial class App : System.Windows.Application
{
    private ApiHostRunner? apiHost;
    private TrayIcon? trayIcon;
    private HiddenInstance? hiddenInstance;
    private bool isExiting;

    // async void ist hier zulässig: WPF-Event-Handler.
    private async void OnStartup(object sender, StartupEventArgs e)
    {
        if (HiddenInstance.TryShow())
        {
            Shutdown();
            return;
        }

        DesktopLaunchSettings launch = DesktopLaunchSettings.FromEnvironment();
        Log.Logger = BootstrapLogger.Create(launch.LogDirectory);

        try
        {
            trayIcon = new TrayIcon();
            trayIcon.OpenRequested += (_, _) => ShowMainWindow();
            trayIcon.ExitRequested += (_, _) => ExitFromTray();
            SessionEnding += (_, _) => isExiting = true;

            apiHost = await ApiHostRunner.StartAsync(launch, trayIcon);
            Uri startUri = launch.DevServerUrl ?? apiHost.BaseAddress;

            MainWindow window = new(startUri, apiHost.ApiToken, launch.IsDevelopment);
            window.Closing += OnMainWindowClosing;
            window.Closed += OnMainWindowClosed;
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "FitPoint konnte nicht gestartet werden");
            trayIcon?.Dispose();
            MessageBox.Show(
                $"FitPoint konnte nicht gestartet werden.\n\n{ex.Message}\n\nDetails stehen im Protokoll unter {launch.LogDirectory}.",
                "FitPoint",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            await Log.CloseAndFlushAsync();
            Shutdown(1);
        }
    }

    private void OnMainWindowClosing(object? sender, CancelEventArgs e)
    {
        if (isExiting || !ShouldKeepRunning())
        {
            return;
        }

        e.Cancel = true;
        MainWindow!.Hide();
        hiddenInstance ??= new HiddenInstance(() => Dispatcher.BeginInvoke(ShowMainWindow));
        trayIcon!.Show("FitPoint läuft weiter", "Beenden über das Symbol im Infobereich.");
    }

    /// <summary>Closing muss sofort entscheiden; Task.Run vermeidet einen Deadlock mit dem UI-Thread.</summary>
    private bool ShouldKeepRunning()
    {
        try
        {
            return Task.Run(apiHost!.LoadSettingsAsync).GetAwaiter().GetResult().KeepRunningInTray;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Einstellungen nicht lesbar; FitPoint wird beendet");
            return false;
        }
    }

    private void ShowMainWindow()
    {
        hiddenInstance?.Dispose();
        hiddenInstance = null;
        if (MainWindow is not MainWindow window)
        {
            return;
        }

        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    private void ExitFromTray()
    {
        isExiting = true;
        MainWindow?.Close();
    }

    private async void OnMainWindowClosed(object? sender, EventArgs e)
    {
        hiddenInstance?.Dispose();
        trayIcon?.Dispose();
        if (apiHost is not null)
        {
            await apiHost.DisposeAsync();
        }

        await Log.CloseAndFlushAsync();
        Shutdown();
    }
}
