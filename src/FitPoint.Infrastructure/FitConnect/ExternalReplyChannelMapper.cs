using Fitko.FitConnect.Client.Models.Destinations;
using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Infrastructure.FitConnect;

internal static class ExternalReplyChannelMapper
{
    public static ReplyChannel ToSdk(ExternalReplyChannel channel)
    {
        string address = channel.Address.Trim();
        return channel.Type switch
        {
            ExternalReplyChannelType.Email => OrNull(channel.PgpPublicKey) is { } key
                ? ReplyChannel.OfEmailWithPgp(address, key)
                : ReplyChannel.OfEmail(address),
            ExternalReplyChannelType.DeMail => ReplyChannel.OfDeMail(address),
            ExternalReplyChannelType.Elster => ReplyChannel.OfElster(address, OrNull(channel.DeliveryTicket), OrNull(channel.Reference)),
#pragma warning disable CS0618 // FINK gilt in FIT-Connect als veraltet, wird von Zustellpunkten aber noch angeboten
            ExternalReplyChannelType.Fink => ReplyChannel.OfFink(
                address, OrNull(channel.Host) is { } host ? new Uri(host, UriKind.Absolute) : null),
#pragma warning restore CS0618
            _ => ReplyChannel.OfIdBundDeMailbox(Guid.Parse(address), channel.UseStatusMonitor),
        };
    }

    public static ExternalReplyChannel? FromSdk(ReplyChannel? channel) => channel switch
    {
        { EMail: { } mail } => new(ExternalReplyChannelType.Email, mail.Address ?? string.Empty, PgpPublicKey: mail.PgpPublicKey),
        { DeMail: { } mail } => new(ExternalReplyChannelType.DeMail, mail.Address ?? string.Empty),
        { Elster: { } elster } => new(
            ExternalReplyChannelType.Elster, elster.AccountId ?? string.Empty,
            DeliveryTicket: elster.LieferTicket, Reference: elster.Geschaeftszeichen),
        { Fink: { } fink } => new(ExternalReplyChannelType.Fink, fink.FinkPostfachRef ?? string.Empty, Host: fink.Host?.ToString()),
        { IdBundDeMailbox: { } box } => new(
            ExternalReplyChannelType.IdBundDeMailbox, box.MailboxUuid?.ToString() ?? string.Empty, UseStatusMonitor: box.UseStatusMonitor),
        _ => null,
    };

    private static string? OrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
