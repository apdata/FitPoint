using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.System;

/// <summary>
/// Aktueller Betriebsmodus. Eine Auswahl in der Oberfläche wird lokal gespeichert und hat Vorrang vor dem
/// Konfigurationsabschnitt "FitConnect".
/// </summary>
public interface IFitConnectModeService
{
    FitConnectMode Current { get; }

    /// <summary>Speichert den Modus; er gilt ab der nächsten Aktion, ein laufender Abruf endet im bisherigen Modus.</summary>
    Task SetAsync(FitConnectMode mode, CancellationToken ct);
}
