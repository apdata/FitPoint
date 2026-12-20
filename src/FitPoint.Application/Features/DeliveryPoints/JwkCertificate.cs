using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

namespace FitPoint.Application.Features.DeliveryPoints;

/// <summary>Liest das Zertifikat (x5c) eines JWK.</summary>
public static class JwkCertificate
{
    /// <summary>Liefert das Ablaufdatum des ersten Zertifikats oder null, wenn der JWK kein lesbares enthält.</summary>
    public static DateTimeOffset? ReadValidUntil(string jwk)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(jwk);
            if (!document.RootElement.TryGetProperty("x5c", out JsonElement chain)
                || chain.ValueKind != JsonValueKind.Array
                || chain.GetArrayLength() == 0
                || chain[0].GetString() is not { } encoded)
            {
                return null;
            }

            using X509Certificate2 certificate = X509CertificateLoader.LoadCertificate(Convert.FromBase64String(encoded));
            return new DateTimeOffset(certificate.NotAfter).ToUniversalTime();
        }
        catch (Exception ex) when (ex is JsonException or FormatException or CryptographicException or InvalidOperationException)
        {
            return null; // Das Datum ist nur ein Zusatz; der Schlüssel selbst wird an anderer Stelle geprüft.
        }
    }
}
