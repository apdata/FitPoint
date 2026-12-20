using FitPoint.Application.Common;
using FitPoint.Application.Features.MessageTypes;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Infrastructure.Persistence;
using FitPoint.Infrastructure.Validation;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FitPoint.Infrastructure.Services;

internal sealed class MessageTypeService(
    FitPointDbContext db,
    IValidator<SaveMessageTypeRequest> validator,
    SchemaDownloader downloader,
    TimeProvider clock,
    ILogger<MessageTypeService> logger) : IMessageTypeService
{
    public async Task<IReadOnlyList<MessageTypeDto>> ListAsync(CancellationToken ct) =>
        await db.MessageTypes.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new MessageTypeDto(
                t.Id, t.Name, t.ServiceIdentifier, t.ServiceName, t.Format, t.SchemaUri, t.SchemaContent != null,
                t.SchemaLoadedAt, t.Description, db.BusinessMessages.Count(m => m.MessageTypeId == t.Id), t.CreatedAt))
            .ToListAsync(ct);

    public async Task<Result<MessageTypeDto>> CreateAsync(SaveMessageTypeRequest request, CancellationToken ct)
    {
        if (await ValidateAsync(request, null, ct) is { } error)
        {
            return error;
        }

        MessageType type = new()
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            ServiceIdentifier = request.ServiceIdentifier.Trim(),
            CreatedAt = clock.GetUtcNow(),
        };
        Apply(type, request);
        db.MessageTypes.Add(type);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Nachrichtentyp {MessageTypeId} angelegt", type.Id);
        return await GetAsync(type.Id, ct);
    }

    public async Task<Result<MessageTypeDto>> UpdateAsync(Guid id, SaveMessageTypeRequest request, CancellationToken ct)
    {
        MessageType? type = await db.MessageTypes.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (type is null)
        {
            return NotFound();
        }

        if (await ValidateAsync(request, id, ct) is { } error)
        {
            return error;
        }

        // Neue Schema-URI: zwischengespeichertes Schema gehört zur alten und wird verworfen.
        string? schemaUri = Normalize(request.SchemaUri);
        if (schemaUri != type.SchemaUri && string.IsNullOrWhiteSpace(request.SchemaContent))
        {
            type.SchemaContent = null;
            type.SchemaLoadedAt = null;
        }

        Apply(type, request);
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct)
    {
        int deleted = await db.MessageTypes.Where(t => t.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : null;
    }

    public async Task<Result<MessageTypeDto>> LoadSchemaAsync(Guid id, CancellationToken ct)
    {
        MessageType? type = await db.MessageTypes.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (type is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(type.SchemaUri))
        {
            return Error.Unprocessable("schema-uri-missing", "Beim Nachrichtentyp ist keine Schema-URI hinterlegt.");
        }

        try
        {
            string schema = await downloader.GetAsync(type.SchemaUri, ct);
            if (PayloadSyntax.FindSyntaxError(type.Format, schema) is { } syntaxError)
            {
                return Error.Unprocessable("schema-invalid", "Das geladene Schema ist nicht lesbar: " + syntaxError);
            }

            type.SchemaContent = schema;
            type.SchemaLoadedAt = clock.GetUtcNow();
            await db.SaveChangesAsync(ct);
            return await GetAsync(id, ct);
        }
        catch (SchemaDownloadException ex)
        {
            logger.LogWarning(ex, "Schema für Nachrichtentyp {MessageTypeId} nicht ladbar", id);
            return Error.Unprocessable("schema-download-failed", ex.Message);
        }
    }

    private void Apply(MessageType type, SaveMessageTypeRequest request)
    {
        type.Name = request.Name.Trim();
        type.ServiceIdentifier = request.ServiceIdentifier.Trim();
        type.ServiceName = Normalize(request.ServiceName);
        type.Format = request.Format;
        type.SchemaUri = Normalize(request.SchemaUri);
        type.Description = Normalize(request.Description);
        if (!string.IsNullOrWhiteSpace(request.SchemaContent))
        {
            type.SchemaContent = request.SchemaContent;
            type.SchemaLoadedAt = clock.GetUtcNow();
        }
    }

    private async Task<MessageTypeDto> GetAsync(Guid id, CancellationToken ct) =>
        (await ListAsync(ct)).First(t => t.Id == id);

    private async Task<Error?> ValidateAsync(SaveMessageTypeRequest request, Guid? id, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Der Nachrichtentyp ist unvollständig.");
        }

        string name = request.Name.Trim();
        bool duplicate = await db.MessageTypes.AnyAsync(t => t.Name == name && t.Id != id, ct);
        return duplicate ? ValidationErrors.Field("name", "Es gibt bereits einen Nachrichtentyp mit diesem Namen.") : null;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Error NotFound() => Error.NotFound("message-type-not-found", "Der Nachrichtentyp wurde nicht gefunden.");
}
