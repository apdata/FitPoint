using System.Windows;
using FitPoint.Application.Interfaces;
using Microsoft.Win32;

namespace FitPoint.Desktop.Services;

/// <summary>Zeigt den nativen Windows-Dateidialog im UI-Thread.</summary>
internal sealed class WpfFileDialogService : IFileDialogService
{
    private const string Filter = "SQLite-Datenbank (*.db;*.sqlite)|*.db;*.sqlite|Alle Dateien (*.*)|*.*";

    public Task<string?> PickDatabaseFileAsync(DatabaseDialogMode mode, CancellationToken ct) =>
        System.Windows.Application.Current.Dispatcher.InvokeAsync(() => ShowDialog(mode), System.Windows.Threading.DispatcherPriority.Normal, ct).Task;

    private static string? ShowDialog(DatabaseDialogMode mode)
    {
        FileDialog dialog = mode == DatabaseDialogMode.Create
            ? new SaveFileDialog
            {
                Title = "Neue FitPoint-Datenbank anlegen",
                FileName = "fitpoint.db",
                DefaultExt = ".db",
                // Bestehende Dateien werden nie überschrieben; die API lehnt sie ab.
                OverwritePrompt = false,
            }
            : new OpenFileDialog { Title = "Bestehende FitPoint-Datenbank öffnen", CheckFileExists = true };

        dialog.Filter = Filter;
        Window? owner = System.Windows.Application.Current.MainWindow;
        return dialog.ShowDialog(owner) == true ? dialog.FileName : null;
    }
}
