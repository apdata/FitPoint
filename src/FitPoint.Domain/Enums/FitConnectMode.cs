namespace FitPoint.Domain.Enums;

/// <summary>Betriebsart der FIT-Connect-Anbindung.</summary>
public enum FitConnectMode
{
    /// <summary>Simulierte Kommunikation für Entwicklung und Test, ohne Verbindung zu FIT-Connect.</summary>
    Mock,

    /// <summary>Echte Kommunikation über das FIT-Connect-SDK.</summary>
    Production,
}
