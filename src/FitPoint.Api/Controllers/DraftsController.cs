using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.Drafts;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/drafts")]
public sealed class DraftsController(IDraftService drafts) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DraftListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DraftListItemDto>>> ListAsync(CancellationToken ct) => Ok(await drafts.ListAsync(ct));

    /// <summary>Entwurf mit Formularinhalt und Anhängen.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<DraftDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftDto>> GetAsync(Guid id, CancellationToken ct)
    {
        Result<DraftDto> result = await drafts.GetAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    [HttpPost]
    [RequestSizeLimit(80_000_000)] // wie beim Versand: 50 MB Anhänge als Base64 plus Fachdaten
    [ProducesResponseType<DraftListItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DraftListItemDto>> CreateAsync(DraftContent content, CancellationToken ct)
    {
        Result<DraftListItemDto> result = await drafts.SaveAsync(null, content, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [RequestSizeLimit(80_000_000)]
    [ProducesResponseType<DraftListItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftListItemDto>> UpdateAsync(Guid id, DraftContent content, CancellationToken ct)
    {
        Result<DraftListItemDto> result = await drafts.SaveAsync(id, content, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await drafts.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();
}
