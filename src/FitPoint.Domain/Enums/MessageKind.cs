namespace FitPoint.Domain.Enums;

/// <summary>Art einer Nachricht in FIT-Connect.</summary>
public enum MessageKind
{
    /// <summary>Einreichung (Submission).</summary>
    Submission,

    /// <summary>Antwort (Reply) eines Verwaltungs-Zustellpunkts in den Vorgang eines Onlinedienstes.</summary>
    Reply,
}
