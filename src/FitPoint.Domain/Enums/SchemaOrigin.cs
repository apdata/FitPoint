namespace FitPoint.Domain.Enums;

public enum SchemaOrigin
{
    /// <summary>Bewusst hinterlegt; gilt auch für die Prüfung im FIT-Connect-SDK.</summary>
    Stored,

    /// <summary>Beim Prüfen oder Anzeigen automatisch geladen.</summary>
    Cached,
}
