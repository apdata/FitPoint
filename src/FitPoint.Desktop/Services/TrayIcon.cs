using System.Windows.Threading;
using FitPoint.Application.Features.Sync;
using FitPoint.Application.Interfaces;
using Forms = System.Windows.Forms;

namespace FitPoint.Desktop.Services;

/// <summary>Symbol im Infobereich mit Hinweisen auf neue Nachrichten. Im UI-Thread erzeugen.</summary>
internal sealed class TrayIcon : INewMessageNotifier, IDisposable
{
    private const int BalloonMilliseconds = 10_000;

    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon()
    {
        Forms.ContextMenuStrip menu = new();
        menu.Items.Add("FitPoint öffnen", null, (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty));
        menu.Items.Add("Beenden", null, (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty));
        _icon = new Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? System.Drawing.SystemIcons.Application,
            Text = "FitPoint",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
        _icon.BalloonTipClicked += (_, _) => OpenRequested?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? ExitRequested;

    public void NotifyReceived(IReadOnlyList<DeliveryPointSyncResultDto> deliveryPoints)
    {
        // Nur Anzahl und Zustellpunkt: Der Hinweis kann auf dem Sperrbildschirm stehen.
        int count = deliveryPoints.Sum(d => d.Received);
        string title = count == 1 ? "1 neue Nachricht" : $"{count} neue Nachrichten";
        _dispatcher.BeginInvoke(() => Show(title, string.Join(", ", deliveryPoints.Select(d => d.Name))));
    }

    public void Show(string title, string text) => _icon.ShowBalloonTip(BalloonMilliseconds, title, text, Forms.ToolTipIcon.Info);

    public void Dispose()
    {
        _icon.Visible = false; // sonst bleibt das Symbol bis zum nächsten Überfahren stehen
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }
}
