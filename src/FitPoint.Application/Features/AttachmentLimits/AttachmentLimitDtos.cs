namespace FitPoint.Application.Features.AttachmentLimits;

public sealed record AttachmentLimitDto(int MaxCount, long MaxFileBytes, long MaxTotalBytes);

/// <summary>Antrag auf andere Grenzen.</summary>
/// <param name="Status">Pending, Withdrawn, Accepted oder Rejected.</param>
public sealed record LimitChangeDto(
    AttachmentLimitDto? Values, string Status, string? Reason, string? DecisionComment, DateTimeOffset ReceivedAt);

/// <param name="Current">Geltende Grenze oder null, wenn FIT-Connect keine nennt.</param>
public sealed record AttachmentLimitSideDto(AttachmentLimitDto? Current, LimitChangeDto? Change);

/// <summary>Grenzen eines Zustellpunkts.</summary>
/// <param name="Platform">Obergrenze von FIT-Connect; auch ein Antrag kann sie nicht überschreiten.</param>
/// <param name="Receive">Gilt für Sendungen an diesen Zustellpunkt.</param>
/// <param name="Send">Gilt für Sendungen von diesem Zustellpunkt.</param>
public sealed record DestinationLimitsDto(AttachmentLimitDto? Platform, AttachmentLimitSideDto Receive, AttachmentLimitSideDto Send);

/// <param name="Limit">Kleinste Werte aus Plattform, Absender und Empfänger.</param>
/// <param name="RecipientKnown">Ob die Grenze des Empfängers abrufbar war; sonst kann er weniger annehmen.</param>
public sealed record ApplicableLimitsDto(AttachmentLimitDto Limit, bool RecipientKnown);

public enum LimitSide
{
    Receive,
    Send,
}

/// <param name="Reason">Kurze Begründung für FIT-Connect.</param>
/// <param name="ContactEmail">Wer über die Entscheidung informiert wird.</param>
public sealed record RequestLimitChangeRequest(
    LimitSide Side, int MaxCount, long MaxFileBytes, long MaxTotalBytes, string Reason, string? ContactEmail);
