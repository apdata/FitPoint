using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>Abgerufene und entschlüsselte Einreichung. Annahme bzw. Ablehnung erfolgt über dieses Objekt.</summary>
public interface IReceivedSubmission
{
    Guid SubmissionId { get; }

    Guid CaseId { get; }

    string? ServiceIdentifier { get; }

    string? ServiceName { get; }

    PayloadFormat? Format { get; }

    string? DataSchemaUri { get; }

    /// <summary>Fachdaten als Text (JSON oder XML), unverändert.</summary>
    string Data { get; }

    string? MetadataJson { get; }

    DateTimeOffset? SubmittedAt { get; }

    /// <summary>Anhänge (ohne den Fachdaten-Anhang), entschlüsselt.</summary>
    IReadOnlyList<ReceivedAttachment> Attachments { get; }

    /// <summary>Ergebnis der Prüfung beim Empfang; false bedeutet: die Einreichung ist abzulehnen.</summary>
    bool IsAcceptable { get; }

    /// <summary>Beschreibung der Prüfbefunde, sofern vorhanden (ohne Fachdaten).</summary>
    string? ReportDescription { get; }

    /// <summary>Rückkanal über FIT-Connect; null, wenn der Absender keinen anbietet.</summary>
    ReceivedReplyChannel? ReplyChannel { get; }

    /// <summary>Antwortkanal außerhalb von FIT-Connect, sofern der Absender einen nennt.</summary>
    ExternalReplyChannel? ExternalReplyChannel { get; }

    /// <summary>Nimmt an; Befunde der Empfangsprüfung und <paramref name="findings"/> gehen als Hinweise mit.</summary>
    Task AcceptAsync(IReadOnlyList<Finding> findings, CancellationToken ct);

    /// <summary>
    /// Lehnt ab, mit <paramref name="findings"/> und auf Wunsch den Fehlern der Empfangsprüfung.
    /// Bleibt kein Befund übrig, gilt <see cref="FindingType.TechnicalError"/>.
    /// </summary>
    Task RejectAsync(IReadOnlyList<Finding> findings, bool includeReport, CancellationToken ct);
}
