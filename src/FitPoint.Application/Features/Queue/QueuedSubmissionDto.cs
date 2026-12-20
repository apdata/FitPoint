namespace FitPoint.Application.Features.Queue;

/// <summary>Eine Einreichung, die bei FIT-Connect für den Zustellpunkt bereitliegt.</summary>
/// <param name="LocalMessageId">Gesetzt, wenn FitPoint sie bereits gespeichert hat, die Quittung aber noch aussteht.</param>
/// <param name="LocalError">Letzter Fehler der lokal gespeicherten Nachricht.</param>
public sealed record QueuedSubmissionDto(
    Guid SubmissionId,
    Guid CaseId,
    string? ServiceIdentifier,
    string? ServiceName,
    Guid? LocalMessageId,
    string? LocalError);
