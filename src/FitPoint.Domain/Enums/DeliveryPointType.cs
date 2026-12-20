namespace FitPoint.Domain.Enums;

/// <summary>Typ eines FIT-Connect-Zustellpunkts (Destination).</summary>
public enum DeliveryPointType
{
    /// <summary>Typ A: Verwaltungs-Zustellpunkt, empfängt Einreichungen.</summary>
    Administration,

    /// <summary>Typ C: Onlinedienst, sendet Einreichungen.</summary>
    OnlineService,
}
