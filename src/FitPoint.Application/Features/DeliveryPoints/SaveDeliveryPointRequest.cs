using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.DeliveryPoints;

public sealed record SaveDeliveryPointRequest(
    string Name,
    Guid DestinationId,
    DeliveryPointType Type,
    Guid CredentialId,
    bool IsActive);
