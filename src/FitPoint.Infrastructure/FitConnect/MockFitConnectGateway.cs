using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Fitko.FitConnect.Client.Models.Crypto;
using Fitko.FitConnect.Client.Utils;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>
/// Simuliert FIT-Connect ohne Netzwerk (Modus Mock), solange das Programm läuft:
/// <list type="bullet">
/// <item>Jeder Verwaltungs-Zustellpunkt erhält einmal eine Testeinreichung mit fester ID.</item>
/// <item>Versendete Einreichungen landen in der Warteschlange der Empfänger-Destination. Ist das ein eigener
/// Zustellpunkt, holt ihn der nächste Abruf ab; seine Annahme oder Ablehnung erscheint beim Absender als Status.</item>
/// <item>Antworten gehen an den Zustellpunkt, der den Rückkanal angeboten hat, und brauchen dessen Antwortschlüssel.</item>
/// </list>
/// </summary>
internal sealed class MockFitConnectGateway(TimeProvider clock) : IFitConnectGateway
{
    private const string MockService = "urn:fitpoint:mock:testleistung";
    private const string MockServiceWithoutReplies = "urn:fitpoint:mock:testleistung-ohne-rueckkanal";
    private const string MockSchema = "urn:fitpoint:mock:schema.json";

    private readonly ConcurrentDictionary<Guid, MockSubmission> _submissions = new();
    private readonly ConcurrentDictionary<Guid, MockSubmission> _replies = new();
    private readonly ConcurrentDictionary<Guid, MockDecision> _decisions = new();
    private readonly ConcurrentDictionary<Guid, bool> _seeded = new();
    private readonly ConcurrentDictionary<Guid, bool> _attachmentIds = new();

    public Task<DestinationInfoDto> GetDestinationAsync(FitConnectConnection connection, Guid destinationId, CancellationToken ct)
    {
        bool own = destinationId == connection.DestinationId;
        string type = own && connection.Type == DeliveryPointType.OnlineService ? "C" : "A";
        return Task.FromResult(new DestinationInfoDto(
            destinationId,
            own ? connection.DeliveryPointName : "Mock-Empfänger",
            "Active",
            type,
            null,
            ["3.0.0"],
            [new PublicServiceInfoDto(
                MockService, ["Bundesweit (Mock)"], [new SubmissionSchemaDto(MockSchema, PayloadFormat.Json)],
                [PublicServiceInfoDto.FitConnectReplyChannel], [new SubmissionSchemaDto(MockSchema, PayloadFormat.Json)]),
             new PublicServiceInfoDto(
                MockServiceWithoutReplies, ["Bundesweit (Mock)"], [new SubmissionSchemaDto(MockSchema, PayloadFormat.Json)],
                ["E-Mail"], [])],
            new ContactInfoDto("FitPoint Mock", null, null, null, null),
            clock.GetUtcNow()));
    }

    public Task<IReadOnlyList<AreaDto>> FindAreasAsync(FitConnectConnection connection, string search, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AreaDto>>([new AreaDto("mock-1", $"{search} (Mock)", "Gemeinde")]);

    public Task<RecipientSearchResultDto> FindRecipientsAsync(
        FitConnectConnection connection, string serviceIdentifier, string areaId, CancellationToken ct) =>
        Task.FromResult(new RecipientSearchResultDto(
            serviceIdentifier is MockService or MockServiceWithoutReplies
                ? [new RecipientMatchDto(MockId(Guid.Empty, "recipient"), "Mock-Empfänger", "Musterstraße 1, 12345 Musterstadt")]
                : [],
            Discarded: 0));

    public Task<IReadOnlyDictionary<string, DateTimeOffset>> GetCertificateExpiriesAsync(
        FitConnectConnection connection, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<string, DateTimeOffset>>(new Dictionary<string, DateTimeOffset>());

    public Task<IReadOnlyList<SubmissionReference>> ListAvailableSubmissionsAsync(FitConnectConnection connection, CancellationToken ct)
    {
        if (_seeded.TryAdd(connection.DestinationId, true))
        {
            string data = $$"""
                {
                  "hinweis": "Testeinreichung aus dem Mock-Modus von FitPoint",
                  "zustellpunkt": "{{connection.DestinationId}}"
                }
                """;
            Guid id = MockId(connection.DestinationId, "submission");
            _submissions.TryAdd(id, new MockSubmission(
                id, MockId(connection.DestinationId, "case"), connection.DestinationId, MockService, "Testleistung (Mock)",
                PayloadFormat.Json, MockSchema, data, clock.GetUtcNow(),
                [new ReceivedAttachment(
                    MockId(connection.DestinationId, "attachment"), "hinweis.txt", "text/plain", "Beispielanhang (Mock)",
                    "Attachment", Encoding.UTF8.GetBytes("Dieser Anhang stammt aus dem Mock-Modus von FitPoint."))],
                new ReceivedReplyChannel(
                    EncryptionKeyPairGenerator.Generate().PublicKey.ToJson(),
                    MockId(connection.DestinationId, "sender"),
                    [new SubmissionSchemaDto(MockSchema, PayloadFormat.Json)])));
        }

        IReadOnlyList<SubmissionReference> result =
        [
            .. _submissions.Values
                .Where(s => s.DestinationId == connection.DestinationId && !_decisions.ContainsKey(s.SubmissionId))
                .OrderBy(s => s.SubmittedAt)
                .Select(s => new SubmissionReference(s.SubmissionId, s.CaseId, s.ServiceIdentifier, s.ServiceName)),
        ];
        return Task.FromResult(result);
    }

    public Task<IReceivedSubmission> ReceiveSubmissionAsync(
        FitConnectConnection connection, SubmissionReference submission, CancellationToken ct) =>
        _submissions.TryGetValue(submission.SubmissionId, out MockSubmission? stored) && stored.DestinationId == connection.DestinationId
            ? Task.FromResult<IReceivedSubmission>(new MockReceivedSubmission(
                stored, (outcome, findings) => _decisions[stored.SubmissionId] = Decide(outcome, findings)))
            : throw new FitConnectGatewayException("Einreichung nicht gefunden (Mock).");

    public Task RejectUnreadSubmissionAsync(
        FitConnectConnection connection, SubmissionReference submission, IReadOnlyList<Finding> findings, CancellationToken ct)
    {
        bool queued = _submissions.TryGetValue(submission.SubmissionId, out MockSubmission? stored)
            && stored.DestinationId == connection.DestinationId
            && _decisions.TryAdd(submission.SubmissionId, Decide(SubmissionOutcome.Rejected, findings));
        return queued
            ? Task.CompletedTask
            : throw new FitConnectGatewayException("Die Einreichung liegt nicht mehr in der Warteschlange (Mock).");
    }

    public Task<SentSubmissionInfo> SendSubmissionAsync(
        FitConnectConnection sender, OutgoingSubmissionRequest request, CancellationToken ct)
    {
        RequireNewAttachmentIds(request.Attachments);
        MockSubmission submission = new(
            Guid.NewGuid(),
            request.CaseId ?? Guid.NewGuid(),
            request.RecipientDestinationId,
            request.ServiceIdentifier,
            request.ServiceName,
            request.Format,
            request.DataSchemaUri.ToString(),
            request.Data,
            clock.GetUtcNow(),
            ToReceived(request.Attachments),
            request.ReplyChannel is { } r
                ? new ReceivedReplyChannel(r.PublicKey, sender.DestinationId, [new SubmissionSchemaDto(r.SchemaUri.ToString(), r.Format)])
                : null,
            request.ExternalReplyChannel);
        _submissions[submission.SubmissionId] = submission;
        return Task.FromResult(new SentSubmissionInfo(submission.SubmissionId, submission.CaseId, submission.DestinationId));
    }

    public Task<SubmissionStatusInfo> GetSubmissionStatusAsync(
        FitConnectConnection sender, SentSubmissionInfo submission, CancellationToken ct)
    {
        if (!_submissions.ContainsKey(submission.SubmissionId))
        {
            throw new FitConnectGatewayException("Einreichung im Mock unbekannt (nach einem Neustart gehen Mock-Daten verloren).");
        }

        return Task.FromResult(StatusOf(submission.SubmissionId));
    }

    public Task<Guid> SendReplyAsync(FitConnectConnection sender, OutgoingReplyRequest request, CancellationToken ct)
    {
        RequireNewAttachmentIds(request.Attachments);
        MockSubmission original = _submissions.Values.FirstOrDefault(s => s.CaseId == request.CaseId && s.ReplyChannel is not null)
            ?? throw new FitConnectGatewayException("Vorgang im Mock unbekannt oder ohne Rückkanal.");
        MockSubmission reply = new(
            Guid.NewGuid(),
            request.CaseId,
            original.ReplyChannel!.DestinationId!.Value,
            original.ServiceIdentifier,
            original.ServiceName,
            request.Format,
            request.DataSchemaUri.ToString(),
            request.Data,
            clock.GetUtcNow(),
            ToReceived(request.Attachments),
            new ReceivedReplyChannel(request.EncryptionKey, null, []));
        _replies[reply.SubmissionId] = reply;
        return Task.FromResult(reply.SubmissionId);
    }

    public Task<SubmissionStatusInfo> GetReplyStatusAsync(FitConnectConnection sender, ReplyReference reply, CancellationToken ct) =>
        _replies.ContainsKey(reply.ReplyId)
            ? Task.FromResult(StatusOf(reply.ReplyId))
            : throw new FitConnectGatewayException("Antwort im Mock unbekannt (nach einem Neustart gehen Mock-Daten verloren).");

    public Task<IReadOnlyList<ReplyReference>> ListAvailableRepliesAsync(FitConnectConnection connection, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ReplyReference>>(
        [
            .. _replies.Values
                .Where(r => r.DestinationId == connection.DestinationId && !_decisions.ContainsKey(r.SubmissionId))
                .OrderBy(r => r.SubmittedAt)
                .Select(r => new ReplyReference(r.SubmissionId, r.CaseId)),
        ]);

    public Task<IReceivedSubmission> ReceiveReplyAsync(
        FitConnectConnection connection, ReplyReference reply, string privateReplyKey, CancellationToken ct)
    {
        if (!_replies.TryGetValue(reply.ReplyId, out MockSubmission? stored) || stored.DestinationId != connection.DestinationId)
        {
            throw new FitConnectGatewayException("Antwort nicht gefunden (Mock).");
        }

        using JsonDocument key = JsonDocument.Parse(privateReplyKey);
        if (key.RootElement.GetProperty("n").GetString() != ApiJwk.FromJson(stored.ReplyChannel!.PublicKey).N)
        {
            throw new FitConnectGatewayException("Der Antwortschlüssel passt nicht zur Antwort (Mock).");
        }

        return Task.FromResult<IReceivedSubmission>(new MockReceivedSubmission(
            stored with { ReplyChannel = null },
            (outcome, findings) => _decisions[stored.SubmissionId] = Decide(outcome, findings)));
    }

    /// <summary>Wie FIT-Connect (<c>attachment-already-announced</c>): Jede Anhangs-ID darf nur einmal vorkommen.</summary>
    private void RequireNewAttachmentIds(IReadOnlyList<OutgoingAttachment> attachments)
    {
        foreach (OutgoingAttachment attachment in attachments)
        {
            if (!_attachmentIds.TryAdd(attachment.AttachmentId, true))
            {
                throw new FitConnectGatewayException("Die Anhangs-ID wurde bereits verwendet (Mock).");
            }
        }
    }

    public Task<IReadOnlyList<TransferEventDto>> GetHistoryAsync(
        FitConnectConnection connection, TransmissionReference transmission, CancellationToken ct)
    {
        if (!_submissions.TryGetValue(transmission.Id, out MockSubmission? stored) && !_replies.TryGetValue(transmission.Id, out stored))
        {
            throw new FitConnectGatewayException("Im Mock unbekannt (nach einem Neustart gehen Mock-Daten verloren).");
        }

        List<TransferEventDto> events =
        [
            new(TransferEventType.Created, stored.SubmittedAt, "Mock", []),
            new(TransferEventType.Submitted, stored.SubmittedAt, "Mock", []),
        ];
        if (_decisions.TryGetValue(transmission.Id, out MockDecision? decision))
        {
            events.Add(new TransferEventDto(
                decision.Outcome == SubmissionOutcome.Accepted ? TransferEventType.Accepted : TransferEventType.Rejected,
                decision.At, stored.DestinationId.ToString(), decision.Problems));
        }

        return Task.FromResult<IReadOnlyList<TransferEventDto>>(events);
    }

    private MockDecision Decide(SubmissionOutcome outcome, IReadOnlyList<Finding> findings) =>
        new(outcome, clock.GetUtcNow(), [.. findings.Select(FindingMapper.Describe)]);

    private SubmissionStatusInfo StatusOf(Guid id) => _decisions.TryGetValue(id, out MockDecision? decision)
        ? new SubmissionStatusInfo(
            decision.Outcome, decision.At, decision.Problems.Count == 0 ? null : string.Join("; ", decision.Problems))
        : new SubmissionStatusInfo(SubmissionOutcome.Pending, null, null);

    private static IReadOnlyList<ReceivedAttachment> ToReceived(IReadOnlyList<OutgoingAttachment> attachments) =>
        [.. attachments.Select(a => new ReceivedAttachment(a.AttachmentId, a.FileName, a.MimeType, a.Description, "Attachment", a.Content))];

    /// <summary>Deterministische ID, damit wiederholte Abrufe als Duplikat erkannt werden.</summary>
    private static Guid MockId(Guid destinationId, string purpose) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"{destinationId}:{purpose}"))[..16]);

    private sealed record MockDecision(SubmissionOutcome Outcome, DateTimeOffset At, IReadOnlyList<string> Problems);

    private sealed record MockSubmission(
        Guid SubmissionId,
        Guid CaseId,
        Guid DestinationId,
        string ServiceIdentifier,
        string ServiceName,
        PayloadFormat Format,
        string SchemaUri,
        string Data,
        DateTimeOffset SubmittedAt,
        IReadOnlyList<ReceivedAttachment> Attachments,
        ReceivedReplyChannel? ReplyChannel,
        ExternalReplyChannel? ExternalReplyChannel = null);

    private sealed class MockReceivedSubmission(
        MockSubmission submission, Action<SubmissionOutcome, IReadOnlyList<Finding>> decide) : IReceivedSubmission
    {
        public Guid SubmissionId => submission.SubmissionId;

        public Guid CaseId => submission.CaseId;

        public string? ServiceIdentifier => submission.ServiceIdentifier;

        public string? ServiceName => submission.ServiceName;

        public PayloadFormat? Format => submission.Format;

        public string? DataSchemaUri => submission.SchemaUri;

        public string Data => submission.Data;

        public string? MetadataJson => null;

        public DateTimeOffset? SubmittedAt => submission.SubmittedAt;

        public IReadOnlyList<ReceivedAttachment> Attachments => submission.Attachments;

        public bool IsAcceptable => true;

        public string? ReportDescription => null;

        public ReceivedReplyChannel? ReplyChannel => submission.ReplyChannel;

        public ExternalReplyChannel? ExternalReplyChannel => submission.ExternalReplyChannel;

        public Task AcceptAsync(IReadOnlyList<Finding> findings, CancellationToken ct)
        {
            decide(SubmissionOutcome.Accepted, findings);
            return Task.CompletedTask;
        }

        public Task RejectAsync(IReadOnlyList<Finding> findings, bool includeReport, CancellationToken ct)
        {
            decide(SubmissionOutcome.Rejected, findings is [] ? [new Finding(FindingType.TechnicalError)] : findings);
            return Task.CompletedTask;
        }
    }
}
