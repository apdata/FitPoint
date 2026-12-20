namespace FitPoint.Application.Features.FitConnect;

/// <summary>
/// Zugang zu FIT-Connect je Zustellpunkt. Implementiert durch das offizielle SDK (Modus Production)
/// oder eine Simulation (Modus Mock). Fehler werden als <see cref="FitConnectGatewayException"/> gemeldet.
/// </summary>
public interface IFitConnectGateway
{
    /// <summary>Liest die Konfiguration einer Destination, angemeldet mit den Zugangsdaten von <paramref name="connection"/>.</summary>
    Task<DestinationInfoDto> GetDestinationAsync(FitConnectConnection connection, Guid destinationId, CancellationToken ct);

    /// <summary>Sucht Gebiete nach Name oder Postleitzahl.</summary>
    Task<IReadOnlyList<AreaDto>> FindAreasAsync(FitConnectConnection connection, string search, CancellationToken ct);

    /// <summary>Sucht die Zustellpunkte, die für eine Leistung in einem Gebiet zuständig sind.</summary>
    Task<RecipientSearchResultDto> FindRecipientsAsync(
        FitConnectConnection connection, string serviceIdentifier, string areaId, CancellationToken ct);

    /// <summary>Ablaufdatum der Zertifikate, die FIT-Connect zum eigenen Zustellpunkt kennt, nach Schlüssel-ID.</summary>
    Task<IReadOnlyDictionary<string, DateTimeOffset>> GetCertificateExpiriesAsync(FitConnectConnection connection, CancellationToken ct);

    Task<IReadOnlyList<SubmissionReference>> ListAvailableSubmissionsAsync(FitConnectConnection connection, CancellationToken ct);

    Task<IReceivedSubmission> ReceiveSubmissionAsync(
        FitConnectConnection connection, SubmissionReference submission, CancellationToken ct);

    /// <summary>
    /// Lehnt eine Einreichung aus der Warteschlange endgültig ab, ohne sie abzurufen oder zu entschlüsseln.
    /// Die Ablehnung wird mit dem Signaturschlüssel des Zustellpunkts signiert.
    /// </summary>
    Task RejectUnreadSubmissionAsync(
        FitConnectConnection connection, SubmissionReference submission, IReadOnlyList<Finding> findings, CancellationToken ct);

    /// <summary>Alle Ereignisse zu einer Einreichung oder Antwort, älteste zuerst.</summary>
    Task<IReadOnlyList<TransferEventDto>> GetHistoryAsync(
        FitConnectConnection connection, TransmissionReference transmission, CancellationToken ct);

    /// <summary>Versendet eine Einreichung mit <paramref name="sender"/> als Absender (Typ A oder C).</summary>
    Task<SentSubmissionInfo> SendSubmissionAsync(FitConnectConnection sender, OutgoingSubmissionRequest request, CancellationToken ct);

    /// <summary>Liest das Ereignisprotokoll einer versendeten Einreichung.</summary>
    Task<SubmissionStatusInfo> GetSubmissionStatusAsync(FitConnectConnection sender, SentSubmissionInfo submission, CancellationToken ct);

    /// <summary>Sendet als Verwaltungs-Zustellpunkt eine Antwort in den Vorgang eines Onlinedienstes. Liefert die Reply-ID.</summary>
    Task<Guid> SendReplyAsync(FitConnectConnection sender, OutgoingReplyRequest request, CancellationToken ct);

    /// <summary>Liest das Ereignisprotokoll einer versendeten Antwort.</summary>
    Task<SubmissionStatusInfo> GetReplyStatusAsync(FitConnectConnection sender, ReplyReference reply, CancellationToken ct);

    /// <summary>Listet Antworten, die für einen Onlinedienst bereitliegen.</summary>
    Task<IReadOnlyList<ReplyReference>> ListAvailableRepliesAsync(FitConnectConnection connection, CancellationToken ct);

    /// <summary>Ruft eine Antwort ab und entschlüsselt sie mit dem privaten Antwortschlüssel (JWK) des Vorgangs.</summary>
    Task<IReceivedSubmission> ReceiveReplyAsync(
        FitConnectConnection connection, ReplyReference reply, string privateReplyKey, CancellationToken ct);
}
