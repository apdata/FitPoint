using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.FitConnect;

public static class FindingRules
{
    private const int MaxCount = 20;
    private const int MaxCommentLength = 1000;

    /// <summary>Befunde, die auch ohne Abruf des Inhalts feststehen können.</summary>
    private static readonly FindingType[] WithoutContent =
        [FindingType.DecryptionFailed, FindingType.TechnicalError, FindingType.UnsupportedService];

    /// <summary>Prüft Befunde zu einer abgerufenen Einreichung; null bedeutet: in Ordnung.</summary>
    public static Error? Check(IReadOnlyList<Finding>? findings, IReadOnlyCollection<Guid> attachmentIds)
    {
        if (findings is null)
        {
            return null;
        }

        string? message =
            findings.Count > MaxCount ? $"Höchstens {MaxCount} Befunde."
            : findings.Any(f => !Enum.IsDefined(f.Type)) ? "Unbekannter Befund."
            : findings.Any(f => f.Comment?.Length > MaxCommentLength) ? $"Eine Erläuterung darf höchstens {MaxCommentLength} Zeichen haben."
            : findings.Any(f => IsAboutAttachment(f.Type) && (f.AttachmentId is not { } id || !attachmentIds.Contains(id)))
                ? "Bitte zu Befunden über Anhänge den betroffenen Anhang wählen."
            : null;
        return message is null ? null : ToError(message);
    }

    /// <summary>Prüft Befunde für eine Ablehnung ohne Abruf; mindestens einer ist Pflicht.</summary>
    public static Error? CheckWithoutContent(IReadOnlyList<Finding>? findings) =>
        findings is null or { Count: 0 } ? ToError("Bitte mindestens einen Grund angeben.")
        : findings.Any(f => !WithoutContent.Contains(f.Type)) ? ToError("Dieser Grund setzt voraus, dass die Einreichung abgerufen wurde.")
        : Check(findings, []);

    private static bool IsAboutAttachment(FindingType type) =>
        type is FindingType.AttachmentDecryptionFailed or FindingType.AttachmentMissing or FindingType.AttachmentNotAllowed;

    private static Error ToError(string message) =>
        Error.Validation("Die Befunde sind ungültig.", new Dictionary<string, string[]> { ["findings"] = [message] });
}
