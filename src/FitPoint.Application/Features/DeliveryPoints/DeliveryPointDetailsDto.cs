using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.DeliveryPoints;

public sealed record DeliveryPointDetailsDto(
    Guid Id,
    string Name,
    Guid DestinationId,
    DeliveryPointType Type,
    Guid CredentialId,
    string CredentialName,
    FitConnectEnvironment Environment,
    bool IsActive,
    DateTimeOffset? LastSuccessfulSyncAt,
    string? LastSyncError,
    DateTimeOffset CreatedAt,
    IReadOnlyList<KeyInfoDto> DecryptionKeys,
    KeyInfoDto? SignatureKey);
