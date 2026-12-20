namespace FitPoint.Application.Features.KeySets;

/// <summary>Noch nicht zugeordneter Schlüsselsatz. Enthält nur öffentliche Teile.</summary>
public sealed record KeySetDto(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset CertificatesValidUntil,
    PublicKeyDto Encryption,
    PublicKeyDto Signature);

/// <param name="Jwk">Öffentlicher Schlüssel als JWK mit Zertifikat (x5c), wie ihn das Self-Service-Portal erwartet.</param>
public sealed record PublicKeyDto(string Jwk, string CertificatePem);

/// <param name="Name">Steht als Common Name im Zertifikat.</param>
/// <param name="Organization">Steht als Organisation im Zertifikat.</param>
public sealed record CreateKeySetRequest(string Name, string? Organization);

/// <summary>Legt mit einem Schlüsselsatz einen Verwaltungs-Zustellpunkt an.</summary>
public sealed record CreateDeliveryPointFromKeySetRequest(string Name, Guid DestinationId, Guid CredentialId);
