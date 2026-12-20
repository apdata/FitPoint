using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.KeySets;

/// <summary>Schlüssel und Zertifikate für neue Verwaltungs-Zustellpunkte erzeugen.</summary>
public interface IKeySetService
{
    /// <summary>Noch nicht zugeordnete Schlüsselsätze, neueste zuerst.</summary>
    Task<IReadOnlyList<KeySetDto>> ListAsync(CancellationToken ct);

    /// <summary>Erzeugt Verschlüsselungs- und Signaturschlüssel mit selbst signierten Zertifikaten und speichert sie.</summary>
    Task<Result<KeySetDto>> CreateAsync(CreateKeySetRequest request, CancellationToken ct);

    /// <summary>Löscht einen Schlüsselsatz endgültig. Liefert null bei Erfolg.</summary>
    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Legt den Zustellpunkt an und übergibt ihm die Schlüssel; der Schlüsselsatz entfällt danach.</summary>
    Task<Result<DeliveryPointDetailsDto>> CreateDeliveryPointAsync(
        Guid id, CreateDeliveryPointFromKeySetRequest request, CancellationToken ct);

    /// <summary>
    /// Schlüsselwechsel: übergibt die Schlüssel einem bestehenden Zustellpunkt. Alte Entschlüsselungsschlüssel bleiben
    /// erhalten, der Signaturschlüssel wird ersetzt.
    /// </summary>
    Task<Result<DeliveryPointDetailsDto>> AssignAsync(Guid id, Guid deliveryPointId, CancellationToken ct);
}
