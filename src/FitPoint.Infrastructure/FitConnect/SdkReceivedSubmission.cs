using System.Text.Json;
using System.Text.Json.Serialization;
using Fitko.FitConnect.Client.Models.Attachments;
using Fitko.FitConnect.Client.Models.Metadata;
using Fitko.FitConnect.Client.Models.Submissions;
using Fitko.FitConnect.Core.Validation;
using Fitko.FitConnect.Core.Validation.Problems;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Vom SDK abgerufene Einreichung oder Antwort; Annahme und Ablehnung unterscheiden sich nur im Aufruf.</summary>
internal sealed class SdkReceivedSubmission(
    Guid id,
    IncomingSubmission incoming,
    Func<IReadOnlyList<Problem>, CancellationToken, Task> accept,
    Func<IReadOnlyList<Problem>, CancellationToken, Task> reject) : IReceivedSubmission
{
    private static readonly JsonSerializerOptions MetadataJsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public Guid SubmissionId => id;

    public Guid CaseId => incoming.CaseId;

    public string? ServiceIdentifier => incoming.PublicService?.Identifier;

    public string? ServiceName => incoming.PublicService?.Name;

    public PayloadFormat? Format => incoming.GetDataMimeType() switch
    {
        SchemaMimeType.ApplicationJson => PayloadFormat.Json,
        SchemaMimeType.ApplicationXml => PayloadFormat.Xml,
        _ => null,
    };

    public string? DataSchemaUri => incoming.GetDataSchemaUri()?.ToString();

    public string Data => incoming.GetDataAsString();

    public string? MetadataJson => SerializeMetadata(incoming.Metadata);

    public DateTimeOffset? SubmittedAt =>
        incoming.GetSubmittedAt() is { } submitted ? new DateTimeOffset(DateTime.SpecifyKind(submitted, DateTimeKind.Utc)) : null;

    public IReadOnlyList<ReceivedAttachment> Attachments { get; } = ReadAttachments(incoming);

    public bool IsAcceptable => incoming.Report.Acceptable();

    public string? ReportDescription => incoming.Report.Issues.Count == 0 ? null : incoming.Report.Describe();

    public ReceivedReplyChannel? ReplyChannel =>
        incoming.GetReplyChannel()?.FitConnect is { } channel && incoming.GetReplyEncryptionKey() is { } key
            ? new ReceivedReplyChannel(
                key.ToJson(), channel.DestinationId, [.. (channel.SupportedSchemas ?? []).Select(DestinationMapper.ToDto)])
            : null;

    public ExternalReplyChannel? ExternalReplyChannel => ExternalReplyChannelMapper.FromSdk(incoming.GetReplyChannel());

    public Task AcceptAsync(IReadOnlyList<Finding> findings, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () =>
        {
            await accept(ToProblems(findings), ct); // die Befunde der Empfangsprüfung ergänzt das SDK
            return true;
        });

    public Task RejectAsync(IReadOnlyList<Finding> findings, bool includeReport, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () =>
        {
            List<Problem> problems = [.. includeReport && !IsAcceptable ? incoming.Report.AsProblems() : [], .. ToProblems(findings)];
            if (problems.Count == 0)
            {
                problems.Add(new TechnicalError()); // FIT-Connect verlangt einen Grund
            }

            await reject(problems, ct);
            return true;
        });

    private IReadOnlyList<Problem> ToProblems(IReadOnlyList<Finding> findings) =>
        [.. findings.Select(f => FindingMapper.ToProblem(f, Format, DataSchemaUri))];

    /// <summary>Liest alle Anhänge in den Speicher und gibt temporäre Dateien des SDK frei.</summary>
    private static IReadOnlyList<ReceivedAttachment> ReadAttachments(IncomingSubmission incoming)
    {
        List<ReceivedAttachment> result = [];
        foreach (Attachment attachment in incoming.Attachments ?? [])
        {
            using (attachment)
            {
                result.Add(new ReceivedAttachment(
                    attachment.AttachmentId,
                    attachment.FileName,
                    attachment.MimeType ?? "application/octet-stream",
                    attachment.Description,
                    attachment.Purpose.ToString(),
                    attachment.GetDataAsBytes()));
            }
        }

        return result;
    }

    private static string? SerializeMetadata(Metadata? metadata)
    {
        if (metadata is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Serialize(metadata, metadata.GetType(), MetadataJsonOptions);
        }
        catch (NotSupportedException)
        {
            return null;
        }
    }
}
