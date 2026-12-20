using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>Konfiguration eines Zustellpunkts, wie FIT-Connect sie liefert (vgl. Self-Service-Portal).</summary>
public sealed record DestinationInfoDto(
    Guid DestinationId,
    string? Name,
    string Status,
    string Type,
    string? EncryptionKeyId,
    IReadOnlyList<string> MetadataVersions,
    IReadOnlyList<PublicServiceInfoDto> Services,
    ContactInfoDto? Contact,
    DateTimeOffset? UpdatedAt)
{
    /// <summary>
    /// Ob der Empfänger für die Leistung den Antwortkanal anbietet; null, wenn er die Leistung nicht nennt.
    /// </summary>
    public bool? OffersReplyChannel(string serviceIdentifier, string channel)
    {
        List<PublicServiceInfoDto> matches = [.. Services.Where(s => s.Identifier == serviceIdentifier)];
        return matches.Count == 0 ? null : matches.Any(s => s.ReplyChannels.Contains(channel));
    }
}

/// <summary>Verwaltungsleistung eines Zustellpunkts.</summary>
/// <param name="ReplySchemas">Schemas für Antworten über FIT-Connect.</param>
public sealed record PublicServiceInfoDto(
    string Identifier,
    IReadOnlyList<string> Regions,
    IReadOnlyList<SubmissionSchemaDto> SubmissionSchemas,
    IReadOnlyList<string> ReplyChannels,
    IReadOnlyList<SubmissionSchemaDto> ReplySchemas)
{
    /// <summary>Eintrag in <see cref="ReplyChannels"/> für Antworten über FIT-Connect.</summary>
    public const string FitConnectReplyChannel = "FIT-Connect";
}

/// <summary>Fachdatenschema einer Leistung; <paramref name="Format"/> ist null, wenn FIT-Connect keinen MIME-Typ nennt.</summary>
public sealed record SubmissionSchemaDto(string Uri, PayloadFormat? Format);

public sealed record ContactInfoDto(string? LegalName, string? Unit, string? Address, string? Phone, string? Email);
