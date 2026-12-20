using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Credentials;

/// <param name="ClientSecret">Beim Anlegen Pflicht; beim Ändern bedeutet null "unverändert".</param>
public sealed record SaveCredentialRequest(
    string Name,
    FitConnectEnvironment Environment,
    string ClientId,
    string? ClientSecret);
