using System.Text.Json;

namespace FitPoint.Application.Features.DeliveryPoints;

/// <summary>
/// Prüft, ob ein Text ein privater RSA-Schlüssel im JWK-Format ist, und liest die Schlüssel-ID.
/// Die kryptografische Prüfung gegen FIT-Connect übernimmt später das SDK.
/// </summary>
public static class PrivateJwk
{
    /// <summary>Liefert die Schlüssel-ID ("kid") oder eine Fehlermeldung.</summary>
    public static (string? KeyId, string? Error) Inspect(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return (null, "Bitte einen Schlüssel im JWK-Format angeben.");
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (null, "Der Schlüssel muss ein JSON-Objekt (JWK) sein.");
            }

            if (GetString(root, "kty") != "RSA")
            {
                return (null, "Es werden nur RSA-Schlüssel (kty \"RSA\") unterstützt.");
            }

            if (GetString(root, "d") is null || GetString(root, "n") is null)
            {
                return (null, "Der JWK enthält keinen privaten Schlüssel (Feld \"d\" fehlt).");
            }

            return GetString(root, "kid") is { Length: > 0 } kid
                ? (kid, null)
                : (null, "Der JWK enthält keine Schlüssel-ID (Feld \"kid\").");
        }
        catch (JsonException)
        {
            return (null, "Der Schlüssel ist kein gültiges JSON.");
        }
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
