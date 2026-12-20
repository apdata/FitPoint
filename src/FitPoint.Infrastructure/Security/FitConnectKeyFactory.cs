using System.Buffers.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace FitPoint.Infrastructure.Security;

/// <param name="PublicJwk">Öffentlicher Schlüssel mit Zertifikat (x5c).</param>
/// <param name="PrivateJwk">Geheim: nur geschützt speichern, nie protokollieren.</param>
internal sealed record GeneratedKey(string PublicJwk, string PrivateJwk, string CertificatePem);

/// <summary>
/// Erzeugt Schlüsselpaare nach den Vorgaben von FIT-Connect: RSA 4096 Bit, RSA-OAEP-256 zum Verschlüsseln,
/// PS512 zum Signieren, jeweils mit selbst signiertem Zertifikat.
/// </summary>
internal static class FitConnectKeyFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static GeneratedKey CreateEncryptionKey(string name, string? organization, DateTimeOffset from, DateTimeOffset until) =>
        Create($"{name} (Verschlüsselung)", organization, from, until, "RSA-OAEP-256", "wrapKey", "unwrapKey", X509KeyUsageFlags.KeyEncipherment);

    public static GeneratedKey CreateSignatureKey(string name, string? organization, DateTimeOffset from, DateTimeOffset until) =>
        Create($"{name} (Signatur)", organization, from, until, "PS512", "verify", "sign", X509KeyUsageFlags.DigitalSignature);

    private static GeneratedKey Create(
        string commonName,
        string? organization,
        DateTimeOffset from,
        DateTimeOffset until,
        string algorithm,
        string publicOperation,
        string privateOperation,
        X509KeyUsageFlags usage)
    {
        using RSA rsa = RSA.Create(4096);
        using X509Certificate2 certificate = CreateCertificate(rsa, commonName, organization, from, until, usage);
        RSAParameters p = rsa.ExportParameters(includePrivateParameters: true);
        string keyId = $"{Guid.NewGuid()}-{publicOperation}";

        Dictionary<string, object> publicJwk = new()
        {
            ["kty"] = "RSA",
            ["kid"] = keyId,
            ["alg"] = algorithm,
            ["key_ops"] = new[] { publicOperation },
            ["x5c"] = new[] { Convert.ToBase64String(certificate.RawData) },
            ["n"] = Encode(p.Modulus),
            ["e"] = Encode(p.Exponent),
        };
        Dictionary<string, object> privateJwk = new()
        {
            ["kty"] = "RSA",
            ["kid"] = keyId,
            ["alg"] = algorithm,
            ["key_ops"] = new[] { privateOperation },
            ["n"] = Encode(p.Modulus),
            ["e"] = Encode(p.Exponent),
            ["d"] = Encode(p.D),
            ["p"] = Encode(p.P),
            ["q"] = Encode(p.Q),
            ["dp"] = Encode(p.DP),
            ["dq"] = Encode(p.DQ),
            ["qi"] = Encode(p.InverseQ),
        };
        return new GeneratedKey(
            JsonSerializer.Serialize(publicJwk, JsonOptions),
            JsonSerializer.Serialize(privateJwk, JsonOptions),
            certificate.ExportCertificatePem());
    }

    private static X509Certificate2 CreateCertificate(
        RSA rsa, string commonName, string? organization, DateTimeOffset from, DateTimeOffset until, X509KeyUsageFlags usage)
    {
        X500DistinguishedNameBuilder subject = new();
        subject.AddCommonName(commonName);
        if (!string.IsNullOrWhiteSpace(organization))
        {
            subject.AddOrganizationName(organization.Trim());
        }

        CertificateRequest request = new(subject.Build(), rsa, HashAlgorithmName.SHA512, RSASignaturePadding.Pss);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(usage, critical: true));
        return request.CreateSelfSigned(from, until);
    }

    private static string Encode(byte[]? value) => Base64Url.EncodeToString(value);
}
