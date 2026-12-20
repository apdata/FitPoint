namespace FitPoint.Domain.Enums;

/// <summary>Lokaler Status einer Nachricht.</summary>
public enum MessageStatus
{
    /// <summary>Ausgehend: Entwurf, noch nicht zum Versand freigegeben.</summary>
    Draft,

    /// <summary>Ausgehend: wartet auf den Versand.</summary>
    Pending,

    /// <summary>Ausgehend: wird gerade übertragen.</summary>
    Sending,

    /// <summary>Ausgehend: von FIT-Connect angenommen (submitted), fachliche Zustellung noch offen.</summary>
    Submitted,

    /// <summary>Ausgehend: vom Empfänger angenommen (accept-submission).</summary>
    Delivered,

    /// <summary>Vom Empfänger abgelehnt (reject-submission).</summary>
    Rejected,

    /// <summary>Übertragung fehlgeschlagen.</summary>
    Failed,

    /// <summary>Eingehend: abgerufen, lokal gespeichert und bei FIT-Connect angenommen.</summary>
    Received,

    /// <summary>Eingehend: abgerufen und lokal gespeichert; Annahme oder Ablehnung bei FIT-Connect steht noch aus.</summary>
    AwaitingAcknowledgement,
}
