using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.Dashboard;

/// <param name="RenewKeysFor">Zustellpunkt, dessen Schlüssel erneuert werden sollten.</param>
public sealed record SystemNoticeDto(
    Guid Id, SystemNoticeSeverity Severity, string Text, DateTimeOffset CreatedAt, Guid? RenewKeysFor = null);
