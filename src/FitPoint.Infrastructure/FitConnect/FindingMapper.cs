using Fitko.FitConnect.Client.Validation.Attachments.Problems;
using Fitko.FitConnect.Client.Validation.Data.Problems;
using Fitko.FitConnect.Client.Validation.Metadata.Problems;
using Fitko.FitConnect.Core.Validation;
using Fitko.FitConnect.Core.Validation.Problems;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Übersetzt Befunde in die von FIT-Connect festgelegten Problemtypen und in Text für die Anzeige.</summary>
internal static class FindingMapper
{
    /// <param name="format">Format der Fachdaten, sofern bekannt.</param>
    /// <param name="dataSchemaUri">Schema der Fachdaten, sofern bekannt.</param>
    public static Problem ToProblem(Finding finding, PayloadFormat? format = null, string? dataSchemaUri = null)
    {
        Guid attachmentId = finding.AttachmentId ?? Guid.Empty; // bei Anhangsbefunden durch FindingRules gesetzt
        string comment = finding.Comment?.Trim() ?? string.Empty;
        Problem problem = finding.Type switch
        {
            FindingType.DecryptionFailed => new MetadataEncryptionIssue(),
            FindingType.DataDecryptionFailed => new DataEncryptionIssue(),
            FindingType.DataMalformed => format == PayloadFormat.Xml ? new DataXmlSyntaxViolation() : new DataJsonSyntaxViolation(),
            FindingType.DataSchemaViolation => new DataSchemaViolation(comment),
            FindingType.UnsupportedDataSchema => new UnsupportedDataSchema(dataSchemaUri ?? string.Empty),
            FindingType.UnsupportedService => new UnsupportedService(),
            FindingType.ServiceMismatch => new ServiceMismatch(),
            FindingType.AttachmentDecryptionFailed => new AttachmentEncryptionIssue(attachmentId),
            FindingType.AttachmentMissing => new MissingAttachment(attachmentId),
            FindingType.AttachmentNotAllowed => new InvalidAttachmentContent(attachmentId),
            _ => new TechnicalError(),
        };
        return comment.Length == 0 ? problem : new Problem(problem.Type, problem.Title, comment, problem.Instance);
    }

    public static string Describe(Finding finding)
    {
        string text = finding.Type switch
        {
            FindingType.DecryptionFailed => "Entschlüsselung nicht möglich",
            FindingType.DataDecryptionFailed => "Fachdaten nicht entschlüsselbar",
            FindingType.DataMalformed => "Fachdaten nicht lesbar",
            FindingType.DataSchemaViolation => "Fachdaten passen nicht zum Schema",
            FindingType.UnsupportedDataSchema => "Schema der Fachdaten wird nicht unterstützt",
            FindingType.UnsupportedService => "Leistung wird nicht angeboten",
            FindingType.ServiceMismatch => "Leistung passt nicht zur Einreichung",
            FindingType.AttachmentDecryptionFailed => "Anhang nicht entschlüsselbar",
            FindingType.AttachmentMissing => "Anhang fehlt",
            FindingType.AttachmentNotAllowed => "Inhalt eines Anhangs nicht zulässig",
            _ => "Technischer Fehler beim Empfänger",
        };
        return string.IsNullOrWhiteSpace(finding.Comment) ? text : $"{text}: {finding.Comment.Trim()}";
    }

    public static string Describe(Problem problem) =>
        string.IsNullOrWhiteSpace(problem.Detail) ? problem.Title : $"{problem.Title}: {problem.Detail}";
}
