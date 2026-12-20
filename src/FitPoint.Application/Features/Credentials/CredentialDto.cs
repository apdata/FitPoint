using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Credentials;

/// <summary>API-Zugangsdaten ohne Secret; das Secret verlässt die Anwendung nie.</summary>
public sealed record CredentialDto(
    Guid Id,
    string Name,
    FitConnectEnvironment Environment,
    string ClientId,
    int DeliveryPointCount,
    DateTimeOffset CreatedAt);
