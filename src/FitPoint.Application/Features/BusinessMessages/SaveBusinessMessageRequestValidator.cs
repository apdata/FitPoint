using FluentValidation;

namespace FitPoint.Application.Features.BusinessMessages;

internal sealed class SaveBusinessMessageRequestValidator : AbstractValidator<SaveBusinessMessageRequest>
{
    /// <summary>Obergrenze für eine Fachnachricht (Zeichen); Anhänge gehören nicht in die Fachdaten.</summary>
    public const int MaxContentLength = 5_000_000;

    public SaveBusinessMessageRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("Bitte einen Namen angeben.").MaximumLength(200);
        RuleFor(r => r.Format).IsInEnum();
        RuleFor(r => r.OriginalFileName).MaximumLength(260);
        // Kein Syntax-Zwang: Auch unfertige Inhalte dürfen gespeichert werden; die Validierung zeigt Fehler an.
        RuleFor(r => r.Content).NotEmpty().WithMessage("Bitte einen Inhalt angeben.").MaximumLength(MaxContentLength);
    }
}
