using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.BusinessMessages;

public sealed record BusinessMessageListItemDto(
    Guid Id,
    string Name,
    Guid? MessageTypeId,
    string? MessageTypeName,
    PayloadFormat Format,
    string? OriginalFileName,
    DateTimeOffset UpdatedAt);

public sealed record BusinessMessageDto(
    Guid Id,
    string Name,
    Guid? MessageTypeId,
    string? MessageTypeName,
    PayloadFormat Format,
    string Content,
    bool HasOriginal,
    string? OriginalFileName,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <param name="OriginalFileName">Beim Import aus einer Datei gesetzt; dann wird der Inhalt zusätzlich unverändert als Original gespeichert.</param>
public sealed record SaveBusinessMessageRequest(
    string Name,
    Guid? MessageTypeId,
    PayloadFormat Format,
    string Content,
    string? OriginalFileName);
