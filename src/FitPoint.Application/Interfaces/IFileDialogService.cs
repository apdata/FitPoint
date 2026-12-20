namespace FitPoint.Application.Interfaces;

/// <summary>Nativer Dateidialog des Desktop-Hosts.</summary>
public interface IFileDialogService
{
    /// <summary>Lässt den Benutzer eine Datenbankdatei wählen. Liefert null bei Abbruch.</summary>
    Task<string?> PickDatabaseFileAsync(DatabaseDialogMode mode, CancellationToken ct);
}
