using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.DeliveryPoints;

/// <param name="Jwk">Privater Schlüssel als JWK-JSON.</param>
/// <param name="CertificateValidUntil">Ablauf des Zertifikats. Leer: wird aus dem JWK (x5c) gelesen, falls enthalten.</param>
public sealed record AddKeyRequest(KeyPurpose Purpose, string Jwk, DateTimeOffset? CertificateValidUntil = null);
