using Asp.Versioning;
using FitPoint.Api.Filters;
using FitPoint.Application.Features.FitConnect;
using FitPoint.Application.Features.Messages;
using FitPoint.Domain.Common;
using FitPoint.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FitPoint.Api.Controllers;

[ApiVersion(1)]
[Authorize]
[RequiresDatabase]
[Route("api/v{version:apiVersion}/messages")]
public sealed class MessagesController(
    IMessageService messages,
    IMessageAcknowledgementService acknowledgements,
    IMessageHistoryService history,
    IMessageExportService export) : ApiControllerBase
{
    /// <summary>Nachrichtenliste, neueste zuerst. <paramref name="archived"/>: true nur archivierte, false nur aktive, leer alle.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<MessageListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MessageListItemDto>>> ListAsync(
        [FromQuery] MessageDirection? direction,
        [FromQuery] Guid? deliveryPointId,
        [FromQuery] string? search,
        [FromQuery] bool unreadOnly = false,
        [FromQuery] bool? archived = null,
        [FromQuery] int limit = 100,
        [FromQuery] MessageStatus? status = null,
        [FromQuery] string? messageType = null,
        [FromQuery] bool errorsOnly = false,
        CancellationToken ct = default) =>
        Ok(await messages.ListAsync(
            new MessageQuery(direction, deliveryPointId, search, unreadOnly, archived, limit, status, messageType, errorsOnly), ct));

    /// <summary>Leistungs-URNs, die in Nachrichten vorkommen.</summary>
    [HttpGet("message-types")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> ListMessageTypesAsync(CancellationToken ct) =>
        Ok(await messages.ListMessageTypesAsync(ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType<MessageDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageDetailsDto>> GetAsync(Guid id, CancellationToken ct) =>
        ToActionResult(await messages.GetAsync(id, ct));

    /// <summary>Gelesen- und Archiv-Markierung setzen.</summary>
    [HttpPatch("{id:guid}")]
    [ProducesResponseType<MessageDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MessageDetailsDto>> UpdateFlagsAsync(Guid id, UpdateMessageFlagsRequest request, CancellationToken ct) =>
        ToActionResult(await messages.UpdateFlagsAsync(id, request, ct));

    /// <summary>Ereignisse aus dem Protokoll von FIT-Connect, älteste zuerst.</summary>
    [HttpGet("{id:guid}/history")]
    [ProducesResponseType<IReadOnlyList<TransferEventDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<IReadOnlyList<TransferEventDto>>> GetHistoryAsync(Guid id, CancellationToken ct)
    {
        Result<IReadOnlyList<TransferEventDto>> result = await history.GetAsync(id, ct);
        return result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
    }

    /// <summary>Nimmt eine abgerufene Einreichung an, auf Wunsch mit Hinweisen; sie verlässt damit die Warteschlange.</summary>
    [HttpPost("{id:guid}/accept")]
    [ProducesResponseType<MessageDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MessageDetailsDto>> AcceptAsync(
        Guid id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] AcceptMessageRequest? request, CancellationToken ct) =>
        ToActionResult(await acknowledgements.AcceptAsync(id, request ?? new AcceptMessageRequest(null), ct));

    /// <summary>Lehnt eine abgerufene Einreichung endgültig ab. Erfordert <c>confirmed: true</c>.</summary>
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType<MessageDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<MessageDetailsDto>> RejectAsync(Guid id, RejectMessageRequest request, CancellationToken ct) =>
        ToActionResult(await acknowledgements.RejectAsync(id, request, ct));

    /// <summary>Löscht die Nachricht nur lokal, samt Anhängen.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        await messages.DeleteAsync(id, ct) is { } error ? Problem(error) : NoContent();

    [HttpGet("{id:guid}/attachments/{attachmentId:guid}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken ct)
    {
        Result<MessageAttachmentContent> result = await messages.GetAttachmentAsync(id, attachmentId, ct);
        if (!result.IsSuccess)
        {
            return Problem(result.Error!);
        }

        MessageAttachmentContent content = result.Value!;
        // Immer als Download, nie im WebView darstellen: Inhalt stammt vom Absender.
        return File(content.Content, "application/octet-stream", content.FileName);
    }

    /// <summary>Fachdaten, Metadaten, Kenndaten und Anhänge als ZIP-Datei.</summary>
    [HttpGet("{id:guid}/export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ExportAsync(Guid id, CancellationToken ct)
    {
        Result<MessageAttachmentContent> result = await export.ExportAsync(id, ct);
        return result.IsSuccess
            ? File(result.Value!.Content, result.Value.MimeType, result.Value.FileName)
            : Problem(result.Error!);
    }

    private ActionResult<MessageDetailsDto> ToActionResult(Result<MessageDetailsDto> result) =>
        result.IsSuccess ? Ok(result.Value) : Problem(result.Error!);
}
