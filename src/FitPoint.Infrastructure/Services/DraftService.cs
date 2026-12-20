using System.Text.Json;
using FitPoint.Application.Common;
using FitPoint.Application.Features.Drafts;
using FitPoint.Domain.Common;
using FitPoint.Domain.Entities;
using FitPoint.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Services;

/// <summary>
/// Speichert Entwürfe als JSON. Nur die Angaben für die Liste (Titel, Anzahl der Anhänge) stehen zusätzlich in Spalten.
/// </summary>
internal sealed class DraftService(FitPointDbContext db, IValidator<DraftContent> validator, TimeProvider clock) : IDraftService
{
    private const int MaxTitleLength = 500;

    public async Task<IReadOnlyList<DraftListItemDto>> ListAsync(CancellationToken ct) =>
        await db.MessageDrafts.AsNoTracking()
            .OrderByDescending(d => d.UpdatedAt)
            .Select(d => new DraftListItemDto(d.Id, d.Title, d.AttachmentCount, d.UpdatedAt))
            .ToListAsync(ct);

    public async Task<Result<DraftDto>> GetAsync(Guid id, CancellationToken ct) =>
        await db.MessageDrafts.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct) is { } draft
            ? new DraftDto(draft.Id, JsonSerializer.Deserialize<DraftContent>(draft.ContentJson)!)
            : NotFound();

    public async Task<Result<DraftListItemDto>> SaveAsync(Guid? id, DraftContent content, CancellationToken ct)
    {
        ValidationResult validation = await validator.ValidateAsync(content, ct);
        if (!validation.IsValid)
        {
            return validation.ToError("Der Entwurf kann nicht gespeichert werden.");
        }

        string title = CreateTitle(content);
        string json = JsonSerializer.Serialize(content);
        MessageDraft? draft;
        if (id is null)
        {
            draft = new MessageDraft { Id = Guid.CreateVersion7(), Title = title, ContentJson = json };
            db.MessageDrafts.Add(draft);
        }
        else
        {
            draft = await db.MessageDrafts.FindAsync([id.Value], ct);
            if (draft is null)
            {
                return NotFound();
            }

            draft.Title = title;
            draft.ContentJson = json;
        }

        draft.AttachmentCount = content.Attachments?.Count ?? 0;
        draft.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return new DraftListItemDto(draft.Id, draft.Title, draft.AttachmentCount, draft.UpdatedAt);
    }

    public async Task<Error?> DeleteAsync(Guid id, CancellationToken ct) =>
        await db.MessageDrafts.Where(d => d.Id == id).ExecuteDeleteAsync(ct) == 0 ? NotFound() : null;

    private static string CreateTitle(DraftContent content)
    {
        string title = new[] { content.Subject, content.ServiceName, content.ServiceIdentifier }
            .FirstOrDefault(t => !string.IsNullOrWhiteSpace(t))?.Trim() ?? "Ohne Betreff";
        return title.Length > MaxTitleLength ? title[..MaxTitleLength] : title;
    }

    private static Error NotFound() => Error.NotFound("draft-not-found", "Der Entwurf wurde nicht gefunden.");
}
