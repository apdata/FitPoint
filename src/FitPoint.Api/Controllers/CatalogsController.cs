using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.Catalogs;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

/// <summary>Lokal gespeicherte Schemas und Codelisten sowie die lesbare Ansicht von Fachdaten.</summary>
[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/catalogs")]
public sealed class CatalogsController(ICatalogService catalogs) : ApiControllerBase
{
    [HttpGet("schemas")]
    [ProducesResponseType<IReadOnlyList<LocalSchemaDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LocalSchemaDto>>> ListSchemasAsync(CancellationToken ct) =>
        Ok(await catalogs.ListSchemasAsync(ct));

    /// <summary>Hinterlegt ein Schema aus einer Datei oder, ohne Inhalt, von seiner Adresse.</summary>
    [HttpPut("schemas")]
    [ProducesResponseType<LocalSchemaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<LocalSchemaDto>> SaveSchemaAsync(SaveLocalSchemaRequest request, CancellationToken ct) =>
        ToActionResult(await catalogs.SaveSchemaAsync(request, ct));

    [HttpDelete("schemas/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSchemaAsync(Guid id, CancellationToken ct) =>
        await catalogs.DeleteSchemaAsync(id, ct) is { } error ? Problem(error) : NoContent();

    /// <summary>Lädt fehlende Codelisten des Schemas aus dem FIM-Portal.</summary>
    [HttpPost("schemas/{id:guid}/code-lists")]
    [ProducesResponseType<LoadCodeListsResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<LoadCodeListsResultDto>> LoadCodeListsAsync(Guid id, CancellationToken ct) =>
        ToActionResult(await catalogs.LoadCodeListsAsync(id, ct));

    [HttpGet("code-lists")]
    [ProducesResponseType<IReadOnlyList<CodeListDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CodeListDto>>> ListCodeListsAsync(CancellationToken ct) =>
        Ok(await catalogs.ListCodeListsAsync(ct));

    /// <summary>Importiert eine Genericode-Datei.</summary>
    [HttpPost("code-lists")]
    [ProducesResponseType<CodeListDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CodeListDto>> ImportCodeListAsync(ImportCodeListRequest request, CancellationToken ct) =>
        ToActionResult(await catalogs.ImportCodeListAsync(request, ct));

    [HttpDelete("code-lists/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCodeListAsync(Guid id, CancellationToken ct) =>
        await catalogs.DeleteCodeListAsync(id, ct) is { } error ? Problem(error) : NoContent();

    /// <summary>Beschriftet Fachdaten für die Anzeige; sie werden weder gespeichert noch weitergegeben.</summary>
    [HttpPost("readable")]
    [ProducesResponseType<ReadablePayloadDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ReadablePayloadDto>> ReadAsync(ReadPayloadRequest request, CancellationToken ct) =>
        ToActionResult(await catalogs.ReadAsync(request, ct));

    private ActionResult<T> ToActionResult<T>(Result<T> result) => result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
}
