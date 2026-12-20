namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Ablageorte für Dateien des SDK: Anhänge beim Empfang und Schemas.</summary>
public sealed class FitConnectStorageOptions
{
    public string AttachmentsDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitPoint", "attachments");

    /// <summary>Kopien hinterlegter Schemas für das SDK; Quelle bleibt die Datenbank.</summary>
    public string SchemasDirectory { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FitPoint", "schemas");
}
