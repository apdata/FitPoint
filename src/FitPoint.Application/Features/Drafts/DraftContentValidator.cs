using FitPoint.Application.Features.Outbox;
using FluentValidation;

namespace FitPoint.Application.Features.Drafts;

/// <summary>Entwürfe dürfen unvollständig sein; begrenzt sind nur die Anhänge.</summary>
internal sealed class DraftContentValidator : AbstractValidator<DraftContent>
{
    public DraftContentValidator()
    {
        RuleFor(r => r.Format).IsInEnum();
        RuleFor(r => r.Attachments)
            .Must(a => a is null || a.Count <= SendContentValidator.MaxAttachmentCount)
            .WithMessage($"Höchstens {SendContentValidator.MaxAttachmentCount} Anhänge.")
            .Must(a => a is null || a.Sum(x => (long)(x.Content?.Length ?? 0)) <= SendContentValidator.MaxTotalAttachmentBytes)
            .WithMessage($"Die Anhänge sind zusammen größer als {SendContentValidator.MaxTotalAttachmentBytes / 1024 / 1024} MB.");
    }
}
