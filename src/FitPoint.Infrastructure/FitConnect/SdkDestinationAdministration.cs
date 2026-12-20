using Fitko.FitConnect.Client.Client.Management;
using Fitko.FitConnect.Client.Models.Crypto;
using Fitko.FitConnect.Client.Models.Destinations;
using Fitko.FitConnect.Client.Models.Metadata;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Portal;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Verwaltung von Zustellpunkten über das offizielle SDK.</summary>
internal sealed class SdkDestinationAdministration(SdkClientCache clients) : IDestinationAdministration
{
    /// <summary>Metadatenschema, das FitPoint empfängt und sendet.</summary>
    private const string MetadataVersion = "3.0.0";

    public Task<IReadOnlyList<ManagedDestination>> ListAsync(FitConnectConnection connection, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync<IReadOnlyList<ManagedDestination>>(async () =>
            [.. (await Destinations(connection).ListAllDestinations(ct: ct)).Select(ToManaged)]);

    public Task<ManagedDestination> CreateAsync(FitConnectConnection connection, NewDestination destination, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () =>
        {
            CreatePortalDestinationRequest request = destination.Request;
            SchemaMimeType mimeType = request.Format == PayloadFormat.Xml ? SchemaMimeType.ApplicationXml : SchemaMimeType.ApplicationJson;
            ReplyChannelSupport replies = string.IsNullOrWhiteSpace(request.ReplySchemaUri)
                ? new ReplyChannelSupport()
                : new ReplyChannelSupport(fitConnect: new ReplyChannel.DestinationFitConnect
                {
                    SupportedSchemas = [new SubmissionSchema(mimeType, new Uri(request.ReplySchemaUri))],
                });
            ApiJwk encryption = ApiJwk.FromJson(destination.EncryptionPublicJwk);

            // Erst „Created“: FIT-Connect rät, vor dem Aktivieren alles fertig einzurichten.
            Destination created = await Destinations(connection).CreateDestination(
                new CreateDestination(
                    DestinationStatus.Created,
                    request.Name.Trim(),
                    ToContact(request.Contact),
                    [new DestinationRelatedService(
                        request.ServiceIdentifier.Trim(),
                        [.. request.Regions],
                        [new SubmissionSchema(mimeType, new Uri(request.SchemaUri))],
                        replies)],
                    encryptionKid: encryption.Kid,
                    encryptionPublicKey: encryption,
                    signingPublicKey: ApiJwk.FromJson(destination.SignaturePublicJwk),
                    metadataVersions: [MetadataVersion],
                    type: DestinationType.A),
                ct);
            return ToManaged(created);
        });

    public Task<ManagedDestination> UpdateAsync(
        FitConnectConnection connection, Guid destinationId, UpdatePortalDestinationRequest changes, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () =>
        {
            PatchDestination patch = new()
            {
                Name = changes.Name?.Trim(),
                Status = changes.Status is { } status ? Enum.Parse<DestinationStatus>(status) : null,
                ContactInformation = changes.Contact is { } contact ? ToContact(contact) : null,
                EncryptionKid = changes.EncryptionKeyId,
            };
            return ToManaged(await Destinations(connection).PatchDestination(destinationId, patch, ct));
        });

    public Task AddPublicKeyAsync(FitConnectConnection connection, Guid destinationId, string publicJwk, CancellationToken ct) =>
        SdkFitConnectGateway.CallAsync(async () =>
        {
            await Destinations(connection).AddKey(destinationId, ApiJwk.FromJson(publicJwk), ct);
            return true;
        });

    private IDestinationClient Destinations(FitConnectConnection connection) => clients.Get(connection).Manage().Destinations;

    private static ManagedDestination ToManaged(Destination destination) =>
        new(DestinationMapper.ToDto(destination), [.. (destination.PossibleNextStatus ?? []).Select(s => s.ToString())]);

    /// <summary>Nur die Abteilung ist bei FIT-Connect freiwillig; alles andere hat die Prüfung schon verlangt.</summary>
    private static ContactInformation ToContact(ContactInfoDto c) => new(c.LegalName!, c.Address!, c.Phone!, c.Email!, c.Unit!);
}
