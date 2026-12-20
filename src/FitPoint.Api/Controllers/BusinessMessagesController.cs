using System.Text;
using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.BusinessMessages;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/business-messages")]
public sealed class BusinessMessagesController(IBusinessMessageService messages) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BusinessMessageListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BusinessMessageListItemDto>>> ListAsync(
        [FromQuery] Guid? messageTypeId, [FromQuery] string? search, CancellationToken ct) =>
        Ok(await messages.ListAsync(messageTypeId, search, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<BusinessMessageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BusinessMessageDto>> GetAsync(Guid id, CancellationToken ct) =>
        ToActionResult(await messages.GetAsync(id, ct));

    /// <summary>Importierter Inhalt, unverändert, als Text.</summary>
    [HttpGet("{id:guid}/original")]
    [Produces("text/plain")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetOriginalAsync(Guid id, CancellationToken ct)
    {
        Result<string> result = await messages.GetOriginalAsync(id, ct);
        return result.IsSuccess ? Content(result.Value!, "text/plain", Encoding.UTF8) : Problem(result.Error!);
    }

    [HttpPost]
    [RequestSizeLimit(12_000_000)]
    [ProducesResponseType<BusinessMessageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BusinessMessageDto>> CreateAsync(SaveBusinessMessageRequest request, CancellationToken ct)
    {
        Result<BusinessMessageDto> result = await messages.CreateAsync(request, ct);
        return result.IsSuccess ? Created($"{Request.Path}/{result.Value!.Id}", result.Value) : Problem(result.Error!);
    }

    [HttpPut("{id:guid}")]
    [RequestSizeLimit(12_000_000)]
    [ProducesResponseType<BusinessMessageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BusinessMessageDto>> UpdateAsync(Guid id, SaveBusinessMessageRequest request, CancellationToken ct) =>
        ToActionResult(await messages.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await messages.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();

    [HttpPost("{id:guid}/duplicate")]
    [ProducesResponseType<BusinessMessageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BusinessMessageDto>> DuplicateAsync(Guid id, CancellationToken ct)
    {
        Result<BusinessMessageDto> result = await messages.DuplicateAsync(id, ct);
        return result.IsSuccess
            ? Created($"/api/v1/business-messages/{result.Value!.Id}", result.Value)
            : Problem(result.Error!);
    }

    private ActionResult<BusinessMessageDto> ToActionResult(Result<BusinessMessageDto> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
}
