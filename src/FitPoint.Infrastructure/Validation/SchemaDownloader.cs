using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;

namespace FitPoint.Infrastructure.Validation;

/// <summary>Lädt Fachdatenschemas über HTTPS und hält sie für die Laufzeit des Programms vor.</summary>
internal sealed class SchemaDownloader : IDisposable
{
    /// <summary>Obergrenze für ein Schema; FIM-Schemas sind deutlich kleiner.</summary>
    private const int MaxBytes = 5 * 1024 * 1024;

    private readonly HttpClient _http = new(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) })
    {
        Timeout = TimeSpan.FromSeconds(30),
    };

    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.Ordinal);

    public SchemaDownloader()
    {
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("FitPoint", "1.0"));
    }

    /// <summary>Lädt das Schema; Fehler als <see cref="SchemaDownloadException"/> mit verständlicher Meldung.</summary>
    /// <param name="refresh">Auch dann neu laden, wenn das Schema schon vorliegt.</param>
    public async Task<string> GetAsync(string uri, CancellationToken ct, bool refresh = false)
    {
        if (!refresh && _cache.TryGetValue(uri, out string? cached))
        {
            return cached;
        }

        if (!Uri.TryCreate(uri, UriKind.Absolute, out Uri? parsed) || parsed.Scheme != Uri.UriSchemeHttps)
        {
            throw new SchemaDownloadException("Schemas werden nur über HTTPS geladen.");
        }

        try
        {
            using HttpResponseMessage response = await _http.GetAsync(parsed, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new SchemaDownloadException($"Der Server hat das Schema nicht geliefert ({(int)response.StatusCode}).");
            }

            if (response.Content.Headers.ContentLength > MaxBytes)
            {
                throw new SchemaDownloadException("Das Schema ist zu groß.");
            }

            await using Stream stream = await response.Content.ReadAsStreamAsync(ct);
            using MemoryStream buffer = new();
            byte[] chunk = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(chunk, ct)) > 0)
            {
                if (buffer.Length + read > MaxBytes)
                {
                    throw new SchemaDownloadException("Das Schema ist zu groß.");
                }

                buffer.Write(chunk, 0, read);
            }

            string content = Encoding.UTF8.GetString(buffer.ToArray());
            _cache[uri] = content;
            return content;
        }
        catch (HttpRequestException ex)
        {
            throw new SchemaDownloadException("Der Schema-Server ist nicht erreichbar. Netzwerk- und Proxy-Einstellungen prüfen.", ex);
        }
        catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
        {
            throw new SchemaDownloadException("Zeitüberschreitung beim Laden des Schemas.", ex);
        }
    }

    public void Dispose() => _http.Dispose();
}

internal sealed class SchemaDownloadException(string message, Exception? inner = null) : Exception(message, inner);
