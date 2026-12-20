namespace FitPoint.Application.Features.FitConnect;

public sealed record SentSubmissionInfo(Guid SubmissionId, Guid CaseId, Guid RecipientDestinationId);

public enum SubmissionOutcome
{
    /// <summary>Übermittelt, der Empfänger hat noch nicht entschieden.</summary>
    Pending,

    Accepted,

    Rejected,
}

/// <param name="Problems">Befunde des Empfängers bei Annahme oder Ablehnung, als Text.</param>
public sealed record SubmissionStatusInfo(SubmissionOutcome Outcome, DateTimeOffset? DecidedAt, string? Problems);
