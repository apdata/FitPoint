using System.Text.Json;
using FitPoint.Application.Features.FitConnect;

namespace FitPoint.Infrastructure.Services;

/// <summary>Speicherform der Antwortschemas in <c>Message.ReplySchemasJson</c>.</summary>
internal static class ReplySchemas
{
    public static string Serialize(IReadOnlyList<SubmissionSchemaDto> schemas) => JsonSerializer.Serialize(schemas);

    public static IReadOnlyList<SubmissionSchemaDto> Parse(string? json) =>
        json is null ? [] : JsonSerializer.Deserialize<List<SubmissionSchemaDto>>(json) ?? [];
}
