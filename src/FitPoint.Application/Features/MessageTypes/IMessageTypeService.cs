using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.MessageTypes;

public interface IMessageTypeService
{
    Task<IReadOnlyList<MessageTypeDto>> ListAsync(CancellationToken ct);

    Task<Result<MessageTypeDto>> CreateAsync(SaveMessageTypeRequest request, CancellationToken ct);

    Task<Result<MessageTypeDto>> UpdateAsync(Guid id, SaveMessageTypeRequest request, CancellationToken ct);

    /// <summary>Löscht den Typ; gespeicherte Fachnachrichten bleiben ohne Typ erhalten.</summary>
    Task<Error?> DeleteAsync(Guid id, CancellationToken ct);

    /// <summary>Lädt das Schema von der hinterlegten Schema-URI und speichert es für die Offline-Validierung.</summary>
    Task<Result<MessageTypeDto>> LoadSchemaAsync(Guid id, CancellationToken ct);
}
