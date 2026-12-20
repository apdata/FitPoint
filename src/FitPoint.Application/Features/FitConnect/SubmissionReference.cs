namespace FitPoint.Application.Features.FitConnect;

/// <summary>Zur Abholung bereitliegende Einreichung, noch nicht abgerufen und entschlüsselt.</summary>
public sealed record SubmissionReference(Guid SubmissionId, Guid CaseId, string? ServiceIdentifier, string? ServiceName);
