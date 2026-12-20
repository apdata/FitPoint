using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.MessageTypes;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/message-types")]
public sealed class MessageTypesController(IMessageTypeService types) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MessageTypeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MessageTypeDto>>> ListAsync(CancellationToken ct) => Ok(await types.ListAsync(ct));

    [HttpPost]
    [ProducesResponseType<MessageTypeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageTypeDto>> CreateAsync(SaveMessageTypeRequest request, CancellationToken ct)
    {
        Result<MessageTypeDto> result = await types.CreateAsync(request, ct);
        return result.IsSuccess ? Created($"{Request.Path}/{result.Value!.Id}", result.Value) : Problem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<MessageTypeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageTypeDto>> UpdateAsync(Guid id, SaveMessageTypeRequest request, CancellationToken ct) =>
        ToActionResult(await types.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await types.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();

    /// <summary>Lädt das Schema von der Schema-URI und speichert es beim Typ.</summary>
    [HttpPost("{id:guid}/schema")]
    [ProducesResponseType<MessageTypeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MessageTypeDto>> LoadSchemaAsync(Guid id, CancellationToken ct) =>
        ToActionResult(await types.LoadSchemaAsync(id, ct));

    private ActionResult<MessageTypeDto> ToActionResult(Result<MessageTypeDto> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
}
