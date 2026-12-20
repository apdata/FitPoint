using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Drafts;

/// <summary>Entwürfe für den Versand.</summary>
public interface IDraftService
{
    /// <summary>Zuletzt geänderte zuerst.</summary>
    Task<IReadOnlyList<DraftListItemDto>> ListAsync(CancellationToken ct);

    Task<Result<DraftDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Speichert einen Entwurf; ohne <paramref name="id"/> wird er neu angelegt.</summary>
    Task<Result<DraftListItemDto>> SaveAsync(Guid? id, DraftContent content, CancellationToken ct);

    /// <summary>Liefert null bei Erfolg.</summary>
    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);
}
