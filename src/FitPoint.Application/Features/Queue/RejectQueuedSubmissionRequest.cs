using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Application.Features.Queue;

/// <param name="Findings">Mindestens ein Grund.</param>
/// <param name="Confirmed">Muss <c>true</c> sein: Die Ablehnung ist endgültig.</param>
public sealed record RejectQueuedSubmissionRequest(IReadOnlyList<Finding>? Findings, bool Confirmed);
