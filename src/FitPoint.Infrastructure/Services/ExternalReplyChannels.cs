using System.Text.Json;
using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Infrastructure.Services;

/// <summary>Speicherform von <see cref="ExternalReplyChannel"/> in <c>Message.ExternalReplyChannelJson</c>.</summary>
internal static class ExternalReplyChannels
{
    public static string? Serialize(ExternalReplyChannel? channel) => channel is null ? null : JsonSerializer.Serialize(channel);

    public static ExternalReplyChannel? Parse(string? json) =>
        json is null ? null : JsonSerializer.Deserialize<ExternalReplyChannel>(json);
}
