using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.MessageTypes;

public sealed record MessageTypeDto(
    Guid Id,
    string Name,
    string ServiceIdentifier,
    string? ServiceName,
    PayloadFormat Format,
    string? SchemaUri,
    bool HasSchema,
    DateTimeOffset? SchemaLoadedAt,
    string? Description,
    int BusinessMessageCount,
    DateTimeOffset CreatedAt);
