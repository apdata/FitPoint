using FitPoint.Application.Common;
using FitPoint.Application.Features.BusinessMessages;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Verwaltet gespeicherte Fachnachrichten. Beim Import bleibt das Original unverändert erhalten; Bearbeiten ändert nur
/// den Arbeitsstand.
/// </summary>
internal sealed class BusinessMessageService(
    FitPointDbContext db,
    IValidator<SaveBusinessMessageRequest> validator,
    TimeProvider clock) : IBusinessMessageService
{
    public async Task<IReadOnlyList<BusinessMessageListItemDto>> ListAsync(Guid? messageTypeId, string? search, CancellationToken ct)
    {
        IQueryable<BusinessMessage> query = db.BusinessMessages.AsNoTracking();
        if (messageTypeId is { } typeId)
        {
            query = query.Where(m => m.MessageTypeId == typeId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term)
                || (m.MessageType != null && m.MessageType.Name.ToLower().Contains(term)));
        }

        return await query
            .OrderByDescending(m => m.UpdatedAt)
            .Select(m => new BusinessMessageListItemDto(
                m.Id, m.Name, m.MessageTypeId, m.MessageType!.Name, m.Format, m.OriginalFileName, m.UpdatedAt))
            .ToListAsync(ct);
    }

    public async Task<Result<BusinessMessageDto>> GetAsync(Guid id, CancellationToken ct)
    {
        BusinessMessageDto? dto = await db.BusinessMessages.AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new BusinessMessageDto(
                m.Id, m.Name, m.MessageTypeId, m.MessageType!.Name, m.Format, m.Content, m.OriginalContent != null,
                m.OriginalFileName, m.CreatedAt, m.UpdatedAt))
            .FirstOrDefaultAsync(ct);
        return dto is null ? NotFound() : dto;
    }

    public async Task<Result<string>> GetOriginalAsync(Guid id, CancellationToken ct)
    {
        var found = await db.BusinessMessages.AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new { m.OriginalContent })
            .FirstOrDefaultAsync(ct);
        if (found is null)
        {
            return NotFound();
        }

        return found.OriginalContent is { } original
            ? original
            : Error.NotFound("original-missing", "Zu dieser Fachnachricht gibt es kein importiertes Original.");
    }

    public async Task<Result<BusinessMessageDto>> CreateAsync(SaveBusinessMessageRequest request, CancellationToken ct)
    {
        if (await ValidateAsync(request, ct) is { } error)
        {
            return error;
        }

        DateTimeOffset now = clock.GetUtcNow();
        bool imported = !string.IsNullOrWhiteSpace(request.OriginalFileName);
        BusinessMessage message = new()
        {
            Id = Guid.CreateVersion7(),
            Name = request.Name.Trim(),
            MessageTypeId = request.MessageTypeId,
            Format = request.Format,
            Content = request.Content,
            OriginalContent = imported ? request.Content : null,
            OriginalFileName = imported ? request.OriginalFileName!.Trim() : null,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.BusinessMessages.Add(message);
        await db.SaveChangesAsync(ct);
        return await GetAsync(message.Id, ct);
    }

    public async Task<Result<BusinessMessageDto>> UpdateAsync(Guid id, SaveBusinessMessageRequest request, CancellationToken ct)
    {
        BusinessMessage? message = await db.BusinessMessages.FirstOrDefaultAsync(m => m.Id == id, ct);
        if (message is null)
        {
            return NotFound();
        }

        if (await ValidateAsync(request, ct) is { } error)
        {
            return error;
        }

        message.Name = request.Name.Trim();
        message.MessageTypeId = request.MessageTypeId;
        message.Format = request.Format;
        message.Content = request.Content;
        message.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return await GetAsync(id, ct);
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct)
    {
        int deleted = await db.BusinessMessages.Where(m => m.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFound() : null;
    }

    public async Task<Result<BusinessMessageDto>> DuplicateAsync(Guid id, CancellationToken ct)
    {
        BusinessMessage? source = await db.BusinessMessages.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);
        if (source is null)
        {
            return NotFound();
        }

        DateTimeOffset now = clock.GetUtcNow();
        string name = $"{source.Name} (Kopie)";
        // Ohne Original: Die Kopie wurde nicht importiert.
        BusinessMessage copy = new()
        {
            Id = Guid.CreateVersion7(),
            Name = name.Length > 200 ? name[..200] : name,
            MessageTypeId = source.MessageTypeId,
            Format = source.Format,
            Content = source.Content,
            CreatedAt = now,
            UpdatedAt = now,
        };
        db.BusinessMessages.Add(copy);
        await db.SaveChangesAsync(ct);
        return await GetAsync(copy.Id, ct);
    }

    private async Task<Error?> ValidateAsync(SaveBusinessMessageRequest request, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Die Fachnachricht ist unvollständig.");
        }

        if (request.MessageTypeId is { } typeId && !await db.MessageTypes.AnyAsync(t => t.Id == typeId, ct))
        {
            return ValidationErrors.Field("messageTypeId", "Der Nachrichtentyp wurde nicht gefunden.");
        }

        return null;
    }

    private static Error NotFound() => Error.NotFound("business-message-not-found", "Die Fachnachricht wurde nicht gefunden.");
}
