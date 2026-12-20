using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.DeliveryPoints;

public sealed record DeliveryPointListItemDto(
    Guid Id,
    string Name,
    Guid DestinationId,
    DeliveryPointType Type,
    string CredentialName,
    FitConnectEnvironment Environment,
    bool IsActive,
    DateTimeOffset? LastSuccessfulSyncAt,
    string? LastSyncError,
    int DecryptionKeyCount,
    bool HasSignatureKey);
