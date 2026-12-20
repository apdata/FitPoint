using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Application.Features.Messages;

/// <param name="Findings">Gründe. Ohne Gründe und ohne Fehler der Empfangsprüfung gilt <see cref="FindingType.TechnicalError"/>.</param>
/// <param name="Confirmed">Muss <c>true</c> sein: Die Ablehnung ist endgültig.</param>
/// <param name="IncludeReport">Fehler der Empfangsprüfung ebenfalls übermitteln.</param>
public sealed record RejectMessageRequest(IReadOnlyList<Finding>? Findings, bool Confirmed, bool IncludeReport = true);

/// <param name="Findings">Hinweise für den Absender, zusätzlich zu denen der Empfangsprüfung.</param>
public sealed record AcceptMessageRequest(IReadOnlyList<Finding>? Findings);
