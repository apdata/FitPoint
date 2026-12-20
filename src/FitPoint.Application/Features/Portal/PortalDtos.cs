using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Portal;

/// <summary>Zustellpunkt bei FIT-Connect, den die Zugangsdaten verwalten dürfen.</summary>
/// <param name="NextStatuses">Status, in die FIT-Connect wechseln lässt.</param>
public sealed record ManagedDestination(DestinationInfoDto Destination, IReadOnlyList<string> NextStatuses);

/// <param name="DeliveryPointId">Zugehöriger Zustellpunkt in FitPoint oder null, wenn noch nicht übernommen.</param>
public sealed record PortalDestinationDto(DestinationInfoDto Destination, IReadOnlyList<string> NextStatuses, Guid? DeliveryPointId);

/// <summary>Ändert nur die angegebenen Felder; null lässt den Wert bei FIT-Connect unverändert.</summary>
/// <param name="EncryptionKeyId">Schlüssel, mit dem Absender künftig verschlüsseln.</param>
public sealed record UpdatePortalDestinationRequest(
    string? Name, string? Status, ContactInfoDto? Contact, string? EncryptionKeyId);

/// <summary>Neuer Verwaltungs-Zustellpunkt mit einer Leistung; weitere Leistungen folgen im Self-Service-Portal.</summary>
/// <param name="KeySetId">Schlüsselsatz aus dem Assistenten; sein öffentlicher Teil geht an FIT-Connect.</param>
/// <param name="Regions">Amtliche Regionalschlüssel, z. B. „DE02“.</param>
/// <param name="ReplySchemaUri">Schema für Antworten über FIT-Connect. Leer: keine Antworten.</param>
public sealed record CreatePortalDestinationRequest(
    Guid KeySetId,
    string Name,
    ContactInfoDto Contact,
    string ServiceIdentifier,
    IReadOnlyList<string> Regions,
    string SchemaUri,
    PayloadFormat Format,
    string? ReplySchemaUri);

/// <summary>Öffentliche Schlüssel eines Schlüsselsatzes zu einem Zustellpunkt hochladen.</summary>
public sealed record UploadKeysRequest(Guid KeySetId);
