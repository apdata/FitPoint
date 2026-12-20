using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.BusinessMessages;

public interface IBusinessMessageService
{
    Task<IReadOnlyList<BusinessMessageListItemDto>> ListAsync(Guid? messageTypeId, string? search, CancellationToken ct);

    Task<Result<BusinessMessageDto>> GetAsync(Guid id, CancellationToken ct);

    /// <summary>Unveränderter Inhalt beim Import.</summary>
    Task<Result<string>> GetOriginalAsync(Guid id, CancellationToken ct);

    Task<Result<BusinessMessageDto>> CreateAsync(SaveBusinessMessageRequest request, CancellationToken ct);

    /// <summary>Ändert Name, Typ und Inhalt; das Original bleibt erhalten.</summary>
    Task<Result<BusinessMessageDto>> UpdateAsync(Guid id, SaveBusinessMessageRequest request, CancellationToken ct);

    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);

    Task<Result<BusinessMessageDto>> DuplicateAsync(Guid id, CancellationToken ct);
}
