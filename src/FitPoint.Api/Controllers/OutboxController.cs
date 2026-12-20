using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Messages;
using FitPoint.Application.Features.Outbox;
using FitPoint.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/outbox")]
public sealed class OutboxController(IOutboxService outbox) : ApiControllerBase
{
    /// <summary>Liest die Konfiguration des Empfängers (Leistungen, Fachdatenschemata) mit den Zugangsdaten des Absenders.</summary>
    [HttpGet("recipients/{destinationId:guid}")]
    [ProducesResponseType<DestinationInfoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<DestinationInfoDto>> GetRecipientAsync(
        Guid destinationId, [FromQuery] Guid senderDeliveryPointId, CancellationToken ct)
    {
        Result<DestinationInfoDto> result = await outbox.GetRecipientAsync(senderDeliveryPointId, destinationId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Sucht Gebiete (Name oder Postleitzahl) im Verzeichnis von FIT-Connect.</summary>
    [HttpGet("areas")]
    [ProducesResponseType<IReadOnlyList<AreaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<AreaDto>>> FindAreasAsync(
        [FromQuery] Guid senderDeliveryPointId, [FromQuery] string? search, CancellationToken ct)
    {
        Result<IReadOnlyList<AreaDto>> result = await outbox.FindAreasAsync(senderDeliveryPointId, search, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Sucht die zuständigen Zustellpunkte für eine Leistung in einem Gebiet.</summary>
    [HttpGet("recipients")]
    [ProducesResponseType<RecipientSearchResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RecipientSearchResultDto>> FindRecipientsAsync(
        [FromQuery] Guid senderDeliveryPointId,
        [FromQuery] string? serviceIdentifier,
        [FromQuery] string? areaId,
        CancellationToken ct)
    {
        Result<RecipientSearchResultDto> result = await outbox.FindRecipientsAsync(senderDeliveryPointId, serviceIdentifier, areaId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Versendet sofort. Ein fehlgeschlagener Versand liefert ebenfalls 201 mit Status Failed und Fehlertext.</summary>
    [HttpPost]
    [RequestSizeLimit(80_000_000)] // 50 MB Anhänge als Base64 plus Fachdaten
    [ProducesResponseType<MessageListItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageListItemDto>> SendAsync(SendMessageRequest request, CancellationToken ct)
    {
        Result<MessageListItemDto> result = await outbox.SendAsync(request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    /// <summary>Beantwortet eine angenommene Einreichung. Eine fehlgeschlagene Antwort liefert ebenfalls 201 mit Status Failed.</summary>
    [HttpPost("replies/{messageId:guid}")]
    [RequestSizeLimit(80_000_000)]
    [ProducesResponseType<MessageListItemDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MessageListItemDto>> SendReplyAsync(Guid messageId, SendReplyRequest request, CancellationToken ct)
    {
        Result<MessageListItemDto> result = await outbox.SendReplyAsync(messageId, request, ct);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : Problem(result.Error!);
    }

    /// <summary>Überträgt eine fehlgeschlagene Nachricht noch einmal. Scheitert auch das, liefert es 200 mit Status Failed.</summary>
    [HttpPost("{messageId:guid}/resend")]
    [ProducesResponseType<MessageListItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MessageListItemDto>> ResendAsync(Guid messageId, CancellationToken ct)
    {
        Result<MessageListItemDto> result = await outbox.ResendAsync(messageId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    [HttpPost("{messageId:guid}/refresh")]
    [ProducesResponseType<MessageListItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MessageListItemDto>> RefreshAsync(Guid messageId, CancellationToken ct)
    {
        Result<MessageListItemDto> result = await outbox.RefreshStatusAsync(messageId, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }
}
