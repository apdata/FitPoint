using FitPoint.Domain.Enums;

namespace FitPoint.Domain.Entities;

/// <summary>Systemmeldung für das Dashboard, z. B. Synchronisierungsfehler.</summary>
public sealed class SystemNotice
{
    public Guid Id { get; init; }

    public SystemNoticeSeverity Severity { get; init; }

    public required string Text { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
}
