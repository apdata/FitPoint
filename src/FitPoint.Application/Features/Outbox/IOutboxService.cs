using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Messages;
using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Outbox;

/// <summary>Versand von Einreichungen und Verfolgung ihres Zustellstatus.</summary>
public interface IOutboxService
{
    /// <summary>Liest die Konfiguration des Empfängers mit den Zugangsdaten des Absenders (Leistungen, Schemas).</summary>
    Task<Result<DestinationInfoDto>> GetRecipientAsync(Guid senderDeliveryPointId, Guid recipientDestinationId, CancellationToken ct);

    /// <summary>Sucht Gebiete für die Empfängersuche, nach Name oder Postleitzahl.</summary>
    Task<Result<IReadOnlyList<AreaDto>>> FindAreasAsync(Guid senderDeliveryPointId, string? search, CancellationToken ct);

    /// <summary>Sucht die für Leistung und Gebiet zuständigen Zustellpunkte.</summary>
    Task<Result<RecipientSearchResultDto>> FindRecipientsAsync(
        Guid senderDeliveryPointId, string? serviceIdentifier, string? areaId, CancellationToken ct);

    /// <summary>Versendet sofort. Auch ein fehlgeschlagener Versand wird als Nachricht gespeichert.</summary>
    Task<Result<MessageListItemDto>> SendAsync(SendMessageRequest request, CancellationToken ct);

    /// <summary>
    /// Beantwortet eine angenommene Einreichung über den FIT-Connect-Rückkanal des Absenders. Auch eine fehlgeschlagene
    /// Antwort wird als Nachricht gespeichert.
    /// </summary>
    Task<Result<MessageListItemDto>> SendReplyAsync(Guid messageId, SendReplyRequest request, CancellationToken ct);

    /// <summary>
    /// Überträgt eine fehlgeschlagene Einreichung oder Antwort noch einmal mit denselben Daten. Nur auf Wunsch des Nutzers:
    /// Nach einer Zeitüberschreitung kann die erste Übertragung doch angekommen sein.
    /// </summary>
    Task<Result<MessageListItemDto>> ResendAsync(Guid messageId, CancellationToken ct);

    Task<Result<MessageListItemDto>> RefreshStatusAsync(Guid messageId, CancellationToken ct);

    /// <summary>Fragt den Status aller noch nicht entschiedenen Einreichungen ab. Liefert die Zahl der geänderten.</summary>
    Task<int> RefreshOpenAsync(CancellationToken ct);
}
