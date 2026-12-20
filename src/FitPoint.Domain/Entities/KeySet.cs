namespace FitPoint.Domain.Entities;

/// <summary>
/// Vom Assistenten erzeugte Schlüssel, die noch keinem Zustellpunkt gehören. Zwischen Erzeugen und Anlegen liegt die
/// Eingabe im Self-Service-Portal; deshalb werden sie sofort gespeichert. Beim Anlegen gehen sie an den Zustellpunkt über.
/// </summary>
public sealed class KeySet
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public DateTimeOffset CertificatesValidUntil { get; init; }

    /// <summary>Öffentlicher Verschlüsselungsschlüssel (JWK mit Zertifikat) für das Portal.</summary>
    public required string EncryptionPublicJwk { get; init; }

    public required string EncryptionCertificatePem { get; init; }

    /// <summary>Privater Entschlüsselungsschlüssel (JWK), per DPAPI geschützt.</summary>
    public required byte[] ProtectedDecryptionJwk { get; init; }

    /// <summary>Öffentlicher Schlüssel zur Signaturprüfung (JWK mit Zertifikat) für das Portal.</summary>
    public required string SignaturePublicJwk { get; init; }

    public required string SignatureCertificatePem { get; init; }

    /// <summary>Privater Signaturschlüssel (JWK), per DPAPI geschützt.</summary>
    public required byte[] ProtectedSignatureJwk { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
