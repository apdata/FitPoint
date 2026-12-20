using FitPoint.Domain.Common;

namespace FitPoint.Application.Features.Catalogs;

/// <summary>Lokal gespeicherte Schemas und Codelisten.</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<LocalSchemaDto>> ListSchemasAsync(CancellationToken ct);

    /// <summary>Hinterlegt ein Schema aus einer Datei oder von seiner Adresse; ein vorhandenes wird ersetzt.</summary>
    Task<Result<LocalSchemaDto>> SaveSchemaAsync(SaveLocalSchemaRequest request, CancellationToken ct);

    Task<Error?> DeleteSchemaAsync(Guid id, CancellationToken ct);

    /// <summary>Lädt fehlende Codelisten eines Schemas aus dem FIM-Portal.</summary>
    Task<Result<LoadCodeListsResultDto>> LoadCodeListsAsync(Guid schemaId, CancellationToken ct);

    Task<IReadOnlyList<CodeListDto>> ListCodeListsAsync(CancellationToken ct);

    Task<Result<CodeListDto>> ImportCodeListAsync(ImportCodeListRequest request, CancellationToken ct);

    Task<Error?> DeleteCodeListAsync(Guid id, CancellationToken ct);

    /// <summary>Beschriftet Fachdaten für die Anzeige.</summary>
    Task<Result<ReadablePayloadDto>> ReadAsync(ReadPayloadRequest request, CancellationToken ct);
}
