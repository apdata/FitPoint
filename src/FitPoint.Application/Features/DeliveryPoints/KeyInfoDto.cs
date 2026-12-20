namespace FitPoint.Application.Features.DeliveryPoints;

/// <summary>Metadaten eines gespeicherten Schlüssels; der Schlüssel selbst wird nie ausgeliefert.</summary>
/// <param name="IsPrimary">Der neueste Entschlüsselungsschlüssel ist der primäre.</param>
/// <param name="CertificateValidUntil">Null, solange unbekannt; der Verbindungstest liest das Datum bei FIT-Connect nach.</param>
public sealed record KeyInfoDto(Guid Id, string KeyId, bool IsPrimary, DateTimeOffset CreatedAt, DateTimeOffset? CertificateValidUntil);
