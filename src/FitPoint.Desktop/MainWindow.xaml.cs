using System.Windows;
using Microsoft.Web.WebView2.Core;
using Serilog;

namespace FitPoint.Desktop;

/// <summary>Hauptfenster: rendert die React-Oberfläche in WebView2.</summary>
public partial class MainWindow : Window
{
    private readonly Uri startUri;
    private readonly string apiToken;
    private readonly bool isDevelopment;

    internal MainWindow(Uri startUri, string apiToken, bool isDevelopment)
    {
        this.startUri = startUri;
        this.apiToken = apiToken;
        this.isDevelopment = isDevelopment;
        InitializeComponent();
    }

    // async void ist hier zulässig: WPF-Event-Handler.
    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            string userDataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitPoint", "WebView2");
            CoreWebView2Environment environment = await CoreWebView2Environment.CreateAsync(null, userDataFolder);
            await WebView.EnsureCoreWebView2Async(environment);
            await ConfigureAsync(WebView.CoreWebView2);
            WebView.Source = startUri;
        }
        catch (WebView2RuntimeNotFoundException ex)
        {
            Log.Error(ex, "WebView2-Runtime nicht gefunden");
            MessageBox.Show(
                "Die Microsoft Edge WebView2 Runtime ist nicht installiert. Bitte installieren und FitPoint neu starten.",
                "FitPoint", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
        }
    }

    private async Task ConfigureAsync(CoreWebView2 core)
    {
        core.Settings.AreDevToolsEnabled = isDevelopment;
        core.Settings.AreDefaultContextMenusEnabled = isDevelopment;
        core.Settings.AreBrowserAcceleratorKeysEnabled = isDevelopment;
        core.Settings.IsStatusBarEnabled = false;

        // Dateien aus dem Explorer dürfen auf die Oberfläche gezogen werden (Anhänge im Versand).
        // Daneben abgelegte Dateien fängt die Oberfläche ab; eine Navigation zu file:// verhindert NavigationStarting.
        WebView.AllowExternalDrop = true;

        string origin = startUri.GetLeftPart(UriPartial.Authority);

        // Nur die eigene Oberfläche darf geladen werden; fremde Seiten und neue Fenster werden blockiert.
        core.NavigationStarting += (_, args) =>
        {
            if (!args.Uri.StartsWith(origin, StringComparison.OrdinalIgnoreCase))
            {
                Log.Warning("Navigation zu fremder Adresse blockiert");
                args.Cancel = true;
            }
        };
        core.NewWindowRequested += (_, args) => args.Handled = true;

        // Das Token ist hexadezimal und kann daher direkt eingebettet werden.
        await core.AddScriptToExecuteOnDocumentCreatedAsync(
            $"if (location.origin === '{origin}') {{ window.fitpoint = Object.freeze({{ apiToken: '{apiToken}' }}); }}");
    }
}
