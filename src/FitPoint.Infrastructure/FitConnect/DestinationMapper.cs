using Fitko.FitConnect.Client.Models.Destinations;
using Fitko.FitConnect.Client.Models.Metadata;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Domain.Enums;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Übersetzt Zustellpunkte des SDK in eigene DTOs, damit SDK-Typen nicht über diese Schicht hinausgelangen.</summary>
internal static class DestinationMapper
{
    public static DestinationInfoDto ToDto(Destination d) => new(
        d.DestinationId,
        d.Name,
        d.Status.ToString(),
        d.Type.ToString(),
        d.EncryptionKid,
        d.MetadataVersions ?? [],
        [.. (d.PublicServices ?? []).Select(ToDto)],
        d.ContactInformation is { } c ? new ContactInfoDto(c.LegalName, c.Unit, c.Address, c.Phone, c.Email) : null,
        d.UpdatedAt);

    private static PublicServiceInfoDto ToDto(DestinationRelatedService s) => new(
        s.Identifier ?? string.Empty,
        [.. (s.Regions ?? []).Order()],
        [.. (s.SubmissionSchemas ?? []).Select(ToDto)],
        ReplyChannels(s.ReplyChannels),
        [.. (s.ReplyChannels?.FitConnect?.SupportedSchemas ?? []).Select(ToDto)]);

    internal static SubmissionSchemaDto ToDto(SubmissionSchema schema) => new(
        schema.SchemaUri?.ToString() ?? string.Empty,
        schema.MimeType switch
        {
            SchemaMimeType.ApplicationJson => PayloadFormat.Json,
            SchemaMimeType.ApplicationXml => PayloadFormat.Xml,
            _ => null,
        });

    private static List<string> ReplyChannels(ReplyChannelSupport? r)
    {
        if (r is null)
        {
            return [];
        }

        List<string> channels = [];
        if (r.SupportsFitConnect)
        {
            channels.Add(PublicServiceInfoDto.FitConnectReplyChannel);
        }

        if (r.SupportsEMail)
        {
            channels.Add(ExternalReplyChannel.NameOf(ExternalReplyChannelType.Email));
        }

        if (r.SupportsDeMail)
        {
            channels.Add(ExternalReplyChannel.NameOf(ExternalReplyChannelType.DeMail));
        }

        if (r.SupportsElster)
        {
            channels.Add(ExternalReplyChannel.NameOf(ExternalReplyChannelType.Elster));
        }

        if (r.SupportsFink)
        {
            channels.Add(ExternalReplyChannel.NameOf(ExternalReplyChannelType.Fink));
        }

        if (r.SupportsIdBundDeMailbox)
        {
            channels.Add(ExternalReplyChannel.NameOf(ExternalReplyChannelType.IdBundDeMailbox));
        }

        return channels;
    }
}
