using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.MessageTypes;

/// <param name="SchemaContent">Optional: Schema direkt hinterlegen (z. B. aus einer Datei). Leer lässt ein vorhandenes Schema unverändert.</param>
public sealed record SaveMessageTypeRequest(
    string Name,
    string ServiceIdentifier,
    string? ServiceName,
    PayloadFormat Format,
    string? SchemaUri,
    string? SchemaContent,
    string? Description);
