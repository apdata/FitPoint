using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FitPoint.Infrastructure.Catalogs;

/// <summary>
/// Liest Codelisten aus dem FIM-Portal (<c>https://fimportal.de/docs</c>, ohne Zugangsschlüssel).
/// Abgefragt werden nur FIM-Nummern, Schematitel und Listenadressen, nie Fachdaten.
/// </summary>
internal sealed partial class FimPortalClient : IDisposable
{
    /// <summary>Wartezeiten, wenn das Portal drosselt (429); bei rund 20 Listen kommt das regelmäßig vor.</summary>
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(3), TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(12)];

    private const int MaxBytes = 10 * 1024 * 1024;

    private static readonly string[] AllowedHosts = ["fimportal.de", "schema.fim.fitko.net"];

    private readonly HttpClient _http = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
    {
        BaseAddress = new Uri("https://fimportal.de/"),
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = MaxBytes,
    };

    public FimPortalClient() => _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("FitPoint", "1.0"));

    /// <summary>Adressen der Codelisten eines Schemas, je URN mit Version; leer, wenn das Portal das Schema nicht kennt.</summary>
    /// <exception cref="FimPortalException">Das Portal antwortet nicht wie erwartet.</exception>
    public async Task<IReadOnlyDictionary<string, Uri>> FindCodeListsAsync(string schemaUri, string? title, CancellationToken ct)
    {
        (string Id, string Version)? schema = FimSchemaId().Match(schemaUri) is { Success: true } match
            ? await FindByIdAsync(match.Value.ToUpperInvariant(), ct)
            : string.IsNullOrWhiteSpace(title) ? null : await FindByTitleAsync(title, ct);
        Dictionary<string, Uri> result = new(StringComparer.OrdinalIgnoreCase);
        if (schema is not { } found)
        {
            return result;
        }

        using JsonDocument details = await GetJsonAsync(
            $"api/v1/schemas/{Uri.EscapeDataString(found.Id)}/{Uri.EscapeDataString(found.Version)}", ct);
        foreach (JsonElement list in Array(details.RootElement, "uploads").SelectMany(u => Array(u, "code_lists")))
        {
            if (Text(list, "genericode_canonical_version_uri") is { } urn && Text(list, "url") is { } url
                && Uri.TryCreate(url, UriKind.Absolute, out Uri? address))
            {
                result.TryAdd(urn, address);
            }
        }

        return result;
    }

    /// <exception cref="FimPortalException">Das Portal antwortet nicht wie erwartet.</exception>
    public Task<string> DownloadAsync(Uri address, CancellationToken ct) =>
        address.Scheme == Uri.UriSchemeHttps && AllowedHosts.Contains(address.Host, StringComparer.OrdinalIgnoreCase)
            ? GetAsync(address, ct)
            : throw new FimPortalException($"Codelisten werden nur vom FIM-Portal geladen, nicht von {address.Host}.");

    public void Dispose() => _http.Dispose();

    private async Task<(string Id, string Version)?> FindByIdAsync(string fimId, CancellationToken ct)
    {
        using JsonDocument versions = await GetJsonAsync($"api/v1/schemas/{fimId}", ct);
        return versions.RootElement.ValueKind == JsonValueKind.Array ? Newest(versions.RootElement.EnumerateArray()) : null;
    }

    /// <summary>Die Suche findet auch Teilwörter, es zählt aber nur der genaue Titel.</summary>
    private async Task<(string Id, string Version)?> FindByTitleAsync(string title, CancellationToken ct)
    {
        using JsonDocument page = await GetJsonAsync($"api/v1/schemas?name={Uri.EscapeDataString(title)}&limit=50", ct);
        return Newest(Array(page.RootElement, "items").Where(i => string.Equals(Text(i, "name"), title.Trim(), StringComparison.OrdinalIgnoreCase)));
    }

    private static (string Id, string Version)? Newest(IEnumerable<JsonElement> schemas)
    {
        List<JsonElement> found = [.. schemas.Where(s => Text(s, "fim_id") is not null && Text(s, "fim_version") is not null)];
        JsonElement newest = found.Find(s => s.TryGetProperty("is_latest", out JsonElement latest) && latest.ValueKind == JsonValueKind.True);
        if (newest.ValueKind == JsonValueKind.Undefined)
        {
            newest = found.LastOrDefault();
        }

        return newest.ValueKind == JsonValueKind.Undefined ? null : (Text(newest, "fim_id")!, Text(newest, "fim_version")!);
    }

    private async Task<JsonDocument> GetJsonAsync(string path, CancellationToken ct)
    {
        try
        {
            return JsonDocument.Parse(await GetAsync(new Uri(_http.BaseAddress!, path), ct));
        }
        catch (JsonException ex)
        {
            throw new FimPortalException("Die Antwort des FIM-Portals ist nicht lesbar.", ex);
        }
    }

    private async Task<HttpResponseMessage> SendAsync(Uri address, CancellationToken ct)
    {
        foreach (TimeSpan delay in RetryDelays)
        {
            HttpResponseMessage response = await _http.GetAsync(address, ct);
            if (response.StatusCode != HttpStatusCode.TooManyRequests)
            {
                return response;
            }

            response.Dispose();
            await Task.Delay(delay, ct);
        }

        return await _http.GetAsync(address, ct);
    }

    private async Task<string> GetAsync(Uri address, CancellationToken ct)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(address, ct);
            return response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => throw new FimPortalException(
                    "Das FIM-Portal nimmt gerade keine weiteren Anfragen an (429). Bitte in einigen Minuten erneut versuchen."),
                HttpStatusCode.NotFound => throw new FimPortalException("Das FIM-Portal kennt dieses Schema nicht (404)."),
                _ when !response.IsSuccessStatusCode => throw new FimPortalException(
                    $"Das FIM-Portal hat die Anfrage abgelehnt ({(int)response.StatusCode})."),
                _ => await response.Content.ReadAsStringAsync(ct),
            };
        }
        catch (HttpRequestException ex)
        {
            throw new FimPortalException("Das FIM-Portal ist nicht erreichbar. Netzwerk- und Proxy-Einstellungen prüfen.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new FimPortalException("Zeitüberschreitung beim FIM-Portal.", ex);
        }
    }

    private static IEnumerable<JsonElement> Array(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray()
            : [];

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    [GeneratedRegex(@"\bS\d{8}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FimSchemaId();
}

internal sealed class FimPortalException(string message, Exception? inner = null) : Exception(message, inner);
