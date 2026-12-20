using System.Net;
using System.Net.Sockets;
using Fitko.FitConnect.Client.Client;
using Fitko.FitConnect.Client.Client.Roles;
using Fitko.FitConnect.Client.Models.Attachments;
using Fitko.FitConnect.Client.Models.Crypto;
using Fitko.FitConnect.Client.Models.Destinations;
using Fitko.FitConnect.Client.Models.EventLogs;
using Fitko.FitConnect.Client.Models.Exceptions;
using Fitko.FitConnect.Client.Models.Metadata;
using Fitko.FitConnect.Client.Models.Replies;
using Fitko.FitConnect.Client.Models.Routes;
using Fitko.FitConnect.Client.Models.Submissions;
using Fitko.FitConnect.Core.Exceptions;
using Fitko.FitConnect.Core.Http.Exceptions;
using Fitko.FitConnect.Client.Services.Submissions;
using Fitko.FitConnect.Client.Utils;
using Fitko.FitConnect.Client.Validation.Metadata.Problems;
using Fitko.FitConnect.Core.Validation;
using Fitko.FitConnect.Core.Validation.Problems;
using FitPoint.Application.Features.DeliveryPoints;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>FIT-Connect über das offizielle SDK (NuGet <c>Fitko.FitConnect.Client</c>).</summary>
internal sealed class SdkFitConnectGateway(SdkClientCache clients) : IFitConnectGateway
{
    private const int MaxSearchResults = 50;

    public Task<DestinationInfoDto> GetDestinationAsync(FitConnectConnection connection, Guid destinationId, CancellationToken ct) =>
        CallAsync(async () =>
        {
            Destination destination = await clients.Get(connection).Manage().Destinations.GetDestination(destinationId, ct);
            return DestinationMapper.ToDto(destination);
        });

    public Task<IReadOnlyList<AreaDto>> FindAreasAsync(FitConnectConnection connection, string search, CancellationToken ct) =>
        CallAsync<IReadOnlyList<AreaDto>>(async () =>
        {
            AreaList areas = await clients.Get(connection).Directory.FindAreas([search], limit: MaxSearchResults, ct: ct);
            return [.. (areas.Areas ?? []).Select(a => new AreaDto(a.Id, a.Name, a.Type))];
        });

    public Task<RecipientSearchResultDto> FindRecipientsAsync(
        FitConnectConnection connection, string serviceIdentifier, string areaId, CancellationToken ct) =>
        CallAsync(async () =>
        {
            // Das SDK prüft die Signatur jedes Treffers und liefert ungültige getrennt.
            RouteSearchResult<Route> result = await clients.Get(connection).Directory
                .FindByService(serviceIdentifier, AreaFilter.Area(areaId), limit: MaxSearchResults, ct: ct);
            return new RecipientSearchResultDto(
                [.. result.Items.Select(r => new RecipientMatchDto(
                    r.DestinationId, r.DestinationName ?? r.DestinationShortName ?? r.DestinationId.ToString(), FormatAddress(r.Address)))],
                result.Discarded.Count);
        });

    private static string? FormatAddress(Route.StreetAddress? address)
    {
        if (address is null)
        {
            return null;
        }

        string[] parts = [$"{address.Street} {address.HouseNumber}".Trim(), $"{address.Zip} {address.City}".Trim()];
        string text = string.Join(", ", parts.Where(p => p.Length > 0));
        return text.Length > 0 ? text : null;
    }

    public Task<IReadOnlyDictionary<string, DateTimeOffset>> GetCertificateExpiriesAsync(
        FitConnectConnection connection, CancellationToken ct) =>
        CallAsync<IReadOnlyDictionary<string, DateTimeOffset>>(async () =>
        {
            ApiJwks keys = await clients.Get(connection).Manage().Destinations.GetPublicKeys(connection.DestinationId, ct);
            Dictionary<string, DateTimeOffset> result = [];
            foreach (ApiJwk key in keys.Keys ?? [])
            {
                if (key.Kid is { } kid && JwkCertificate.ReadValidUntil(key.ToJson()) is { } validUntil)
                {
                    result[kid] = validUntil;
                }
            }

            return result;
        });

    public Task<IReadOnlyList<SubmissionReference>> ListAvailableSubmissionsAsync(FitConnectConnection connection, CancellationToken ct) =>
        CallAsync<IReadOnlyList<SubmissionReference>>(async () =>
        {
            List<ListedSubmission> listed = await clients.Get(connection).AsOrganisation().FetchAvailableSubmissions(ct);
            return [.. listed.Select(s => new SubmissionReference(s.SubmissionId, s.CaseId, s.PublicService?.Identifier, s.PublicService?.Name))];
        });

    public Task<IReceivedSubmission> ReceiveSubmissionAsync(
        FitConnectConnection connection, SubmissionReference submission, CancellationToken ct) =>
        CallAsync<IReceivedSubmission>(async () =>
        {
            IOrganisationClient client = clients.Get(connection).AsOrganisation();
            IncomingSubmission incoming = await client.FetchSubmission(submission.SubmissionId, submission.CaseId, ct);
            return new SdkReceivedSubmission(
                incoming.SubmissionId,
                incoming,
                (problems, token) => client.AcceptSubmission(incoming, problems, token),
                (problems, token) => client.RejectSubmission(incoming, problems, token));
        });

    public Task RejectUnreadSubmissionAsync(
        FitConnectConnection connection, SubmissionReference submission, IReadOnlyList<Finding> findings, CancellationToken ct) =>
        CallAsync(async () =>
        {
            IFitConnectClient client = clients.Get(connection);
            List<ListedSubmission> listed = await client.AsOrganisation().FetchAvailableSubmissions(ct);
            ListedSubmission target = listed.FirstOrDefault(s => s.SubmissionId == submission.SubmissionId)
                ?? throw new FitConnectGatewayException("Die Einreichung liegt nicht mehr in der Warteschlange.");
            await client.AsOrganisation().RejectSubmission(target, [.. findings.Select(f => FindingMapper.ToProblem(f))], ct);
            return true;
        });

    public Task<SentSubmissionInfo> SendSubmissionAsync(
        FitConnectConnection sender, OutgoingSubmissionRequest request, CancellationToken ct) =>
        CallAsync(async () =>
        {
            Fitko.FitConnect.Client.Services.Submissions.IMetadataStep metadata = OutgoingSubmissionBuilder.Builder()
                .WithDestinationId(request.RecipientDestinationId)
                .WithServiceType(request.ServiceIdentifier, request.ServiceName);
            if (!string.IsNullOrWhiteSpace(request.Region))
            {
                metadata = metadata.WithServiceRegion(request.Region);
            }

            ISubmissionBuilder builder = request.Format == PayloadFormat.Xml
                ? metadata.WithXmlData(request.Data, request.DataSchemaUri)
                : metadata.WithJsonData(request.Data, request.DataSchemaUri);
            foreach (OutgoingAttachment attachment in request.Attachments)
            {
                builder = builder.WithAttachment(ToSdk(attachment), null, null);
            }

            if (request.ReplyChannel is { } reply)
            {
                SchemaMimeType mimeType = reply.Format == PayloadFormat.Xml ? SchemaMimeType.ApplicationXml : SchemaMimeType.ApplicationJson;
                builder = builder.WithReplyChannel(ReplyChannel.OfFitConnect(
                    ApiJwk.FromJson(reply.PublicKey), [new SubmissionSchema(mimeType, reply.SchemaUri)]));
            }

            if (request.ExternalReplyChannel is { } external)
            {
                builder = builder.WithReplyChannel(ExternalReplyChannelMapper.ToSdk(external));
            }

            if (request.CaseId is { } caseId)
            {
                builder = builder.WithCaseId(caseId);
            }

            using OutgoingSubmission outgoing = builder.Build();

            IFitConnectClient client = clients.Get(sender);
            SentSubmission sent = sender.Type == DeliveryPointType.Administration
                ? await client.AsOrganisation().SendSubmission(outgoing, ct)
                : await client.AsOnlineService().SendSubmission(outgoing, ct);
            return new SentSubmissionInfo(sent.SubmissionId, sent.CaseId, sent.DestinationId);
        });

    public Task<SubmissionStatusInfo> GetSubmissionStatusAsync(
        FitConnectConnection sender, SentSubmissionInfo submission, CancellationToken ct) =>
        CallAsync(async () =>
        {
            SentSubmission sent = new()
            {
                SubmissionId = submission.SubmissionId,
                CaseId = submission.CaseId,
                DestinationId = submission.RecipientDestinationId,
            };
            IFitConnectClient client = clients.Get(sender);
            TransferLog log = sender.Type == DeliveryPointType.Administration
                ? await client.AsOrganisation().GetSubmissionLog(sent, ct)
                : await client.AsOnlineService().GetSubmissionLog(sent, ct);
            return ToStatus(log);
        });

    public Task<Guid> SendReplyAsync(FitConnectConnection sender, OutgoingReplyRequest request, CancellationToken ct) =>
        CallAsync(async () =>
        {
            Fitko.FitConnect.Client.Models.Replies.IMetadataStep metadata =
                ReplyRequestBuilder.ForCase(request.CaseId).EncryptWith(ApiJwk.FromJson(request.EncryptionKey));
            IReplyBuilder builder = request.Format == PayloadFormat.Xml
                ? metadata.WithXmlData(request.Data, request.DataSchemaUri)
                : metadata.WithJsonData(request.Data, request.DataSchemaUri);
            foreach (OutgoingAttachment attachment in request.Attachments)
            {
                builder = builder.WithAttachment(ToSdk(attachment));
            }

            using ReplyRequest reply = builder.Build();
            SentReply sent = await clients.Get(sender).AsOrganisation().SendReply(reply, ct);
            return sent.ReplyId;
        });

    public Task<SubmissionStatusInfo> GetReplyStatusAsync(FitConnectConnection sender, ReplyReference reply, CancellationToken ct) =>
        CallAsync(async () =>
        {
            SentReply sent = new() { ReplyId = reply.ReplyId, CaseId = reply.CaseId, FromDestinationId = sender.DestinationId };
            return ToStatus(await clients.Get(sender).AsOrganisation().GetReplyLog(sent, ct));
        });

    public Task<IReadOnlyList<ReplyReference>> ListAvailableRepliesAsync(FitConnectConnection connection, CancellationToken ct) =>
        CallAsync<IReadOnlyList<ReplyReference>>(async () =>
        {
            List<ListedReply> listed = await clients.Get(connection).AsOnlineService().FetchAvailableReplies(ct);
            return [.. listed.Select(r => new ReplyReference(r.ReplyId, r.CaseId))];
        });

    public Task<IReceivedSubmission> ReceiveReplyAsync(
        FitConnectConnection connection, ReplyReference reply, string privateReplyKey, CancellationToken ct) =>
        CallAsync<IReceivedSubmission>(async () =>
        {
            IOnlineServiceClient client = clients.Get(connection).AsOnlineService();
            IReplyKeys keys = ReplyKeys.Of(new Dictionary<Guid, string> { [reply.CaseId] = privateReplyKey });
            IncomingSubmission incoming = await client.FetchReply(
                new ListedReply { ReplyId = reply.ReplyId, CaseId = reply.CaseId }, keys, ct);
            return new SdkReceivedSubmission(
                reply.ReplyId,
                incoming,
                (problems, token) => client.AcceptReply(incoming, problems, token),
                (problems, token) => client.RejectReply(incoming, problems, token));
        });

    public Task<IReadOnlyList<TransferEventDto>> GetHistoryAsync(
        FitConnectConnection connection, TransmissionReference transmission, CancellationToken ct) =>
        CallAsync<IReadOnlyList<TransferEventDto>>(async () =>
        {
            TransferLog log = await GetLogAsync(connection, transmission, ct);
            return
            [
                .. log.Events.Select(e => new TransferEventDto(
                    ToEventType(e.EventType?.State),
                    new DateTimeOffset(DateTime.SpecifyKind(e.IssueTime, DateTimeKind.Utc)),
                    e.Issuer,
                    [.. (e.Problems ?? []).Select(FindingMapper.Describe)])),
            ];
        });

    private Task<TransferLog> GetLogAsync(FitConnectConnection connection, TransmissionReference transmission, CancellationToken ct)
    {
        IFitConnectClient client = clients.Get(connection);
        if (transmission.Kind == MessageKind.Reply)
        {
            return transmission.Direction == MessageDirection.Outgoing
                ? client.AsOrganisation().GetReplyLog(
                    new SentReply { ReplyId = transmission.Id, CaseId = transmission.CaseId, FromDestinationId = connection.DestinationId }, ct)
                : client.AsOnlineService().GetReplyLog(new ListedReply { ReplyId = transmission.Id, CaseId = transmission.CaseId }, ct);
        }

        if (transmission.Direction == MessageDirection.Incoming)
        {
            return client.AsOrganisation().GetSubmissionLog(
                new ListedSubmission
                {
                    SubmissionId = transmission.Id, CaseId = transmission.CaseId, DestinationId = connection.DestinationId,
                },
                ct);
        }

        SentSubmission sent = new()
        {
            SubmissionId = transmission.Id,
            CaseId = transmission.CaseId,
            DestinationId = transmission.RecipientDestinationId ?? throw new FitConnectGatewayException("Der Empfänger ist nicht gespeichert."),
        };
        return connection.Type == DeliveryPointType.Administration
            ? client.AsOrganisation().GetSubmissionLog(sent, ct)
            : client.AsOnlineService().GetSubmissionLog(sent, ct);
    }

    private static TransferEventType ToEventType(EventState? state) => state switch
    {
        EventState.Submitted => TransferEventType.Submitted,
        EventState.Notified => TransferEventType.Notified,
        EventState.Forwarded => TransferEventType.Forwarded,
        EventState.Accepted => TransferEventType.Accepted,
        EventState.Rejected => TransferEventType.Rejected,
        EventState.Deleted => TransferEventType.Deleted,
        _ => TransferEventType.Created,
    };

    private static SubmissionStatusInfo ToStatus(TransferLog log)
    {
        SubmissionOutcome outcome = log.WasAccepted ? SubmissionOutcome.Accepted
            : log.WasRejected ? SubmissionOutcome.Rejected
            : SubmissionOutcome.Pending;
        string? problems = log.Problems.Count == 0
            ? null
            : string.Join("; ", log.Problems.Select(FindingMapper.Describe));
        DateTimeOffset? decidedAt = log.DecidedAt is { } d ? new DateTimeOffset(DateTime.SpecifyKind(d, DateTimeKind.Utc)) : null;
        return new SubmissionStatusInfo(outcome, decidedAt, problems);
    }

    private static Attachment ToSdk(OutgoingAttachment attachment)
    {
        AttachmentBuilder builder = Attachment.Builder()
            .FromBytes(attachment.Content)
            .SetAttachmentId(attachment.AttachmentId)
            .SetFileName(attachment.FileName)
            .SetMimeType(attachment.MimeType)
            .SetPurpose(AttachmentPurpose.Attachment)
            .SetShouldBeChunked(attachment.Content.Length > ChunkThresholdBytes);
        return (attachment.Description is null ? builder : builder.SetDescription(attachment.Description)).Build();
    }

    /// <summary>Größere Anhänge lädt das SDK in Fragmenten hoch.</summary>
    private const int ChunkThresholdBytes = 20 * 1024 * 1024;

    /// <summary>Übersetzt SDK- und Netzwerkfehler in verständliche Meldungen.</summary>
    internal static async Task<T> CallAsync<T>(Func<Task<T>> call)
    {
        try
        {
            return await call();
        }
        catch (FitConnectGatewayException)
        {
            throw;
        }
        catch (Exception ex) when (Describe(ex) is { } message)
        {
            throw new FitConnectGatewayException(message, ex);
        }
    }

    private static string? Describe(Exception ex) => ex switch
    {
        // Ein fehlendes Recht meldet das SDK als FitConnectAuthorizationException; der 403 steht dabei nur im Text.
        _ when ex is RestApiException { StatusCode: HttpStatusCode.Forbidden }
            || (ex is FitConnectAuthorizationException && ex.Message.Contains("problems/access-forbidden", StringComparison.Ordinal)) =>
            "Keine Berechtigung (403). Im Self-Service-Portal bei den Zugangsdaten den Zustellpunkt und die nötige API-Berechtigung freischalten.",
        FitConnectAuthorizationException => "Anmeldung bei FIT-Connect fehlgeschlagen. Client-ID, Secret und Umgebung prüfen.",
        RestApiException { StatusCode: HttpStatusCode.Unauthorized } =>
            "FIT-Connect hat die Anmeldung abgelehnt (401). Client-ID, Secret und Umgebung prüfen.",
        RestApiException api when api.IsNotFound() => "Zustellpunkt bei FIT-Connect nicht gefunden (404). Destination-ID und Umgebung prüfen.",
        RestApiException { StatusCode: HttpStatusCode.Conflict } =>
            "FIT-Connect meldet einen Konflikt (409), z. B. weil ein anderer Prozess denselben Zustellpunkt gerade abruft.",
        RestApiException api when api.IsServerError() => $"FIT-Connect ist gestört ({(int?)api.StatusCode}). Später erneut versuchen.",
        RestApiException api => $"FIT-Connect hat die Anfrage abgelehnt ({(int?)api.StatusCode}): {api.Message}",
        FitConnectCryptoException => "Entschlüsselung fehlgeschlagen. Passt der hinterlegte Entschlüsselungsschlüssel zum Zustellpunkt?",
        FitConnectSchemaException => $"Die Fachdaten passen nicht zum Schema: {ex.Message}",
        FitConnectSenderException => $"Versand nicht möglich: {ex.Message}",
        FitConnectRoutingException => $"Empfänger nicht erreichbar: {ex.Message}",
        FitConnectValidationException => $"Prüfung fehlgeschlagen: {ex.Message}",
        FitConnectConfigurationException => $"Ungültige FIT-Connect-Konfiguration: {ex.Message}",
        FitConnectException => $"FIT-Connect-Fehler: {ex.Message}",
        HttpRequestException { InnerException: SocketException } or HttpRequestException =>
            "FIT-Connect ist nicht erreichbar. Netzwerk- und Proxy-Einstellungen prüfen.",
        TaskCanceledException => "Zeitüberschreitung bei der Verbindung zu FIT-Connect.",
        _ => null,
    };
}
