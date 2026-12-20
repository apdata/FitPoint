using FitPoint.Application.Common;
using FluentValidation;

namespace FitPoint.Application.Features.MessageTypes;

internal sealed class SaveMessageTypeRequestValidator : AbstractValidator<SaveMessageTypeRequest>
{
    public SaveMessageTypeRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("Bitte einen Namen angeben.").MaximumLength(200);
        RuleFor(r => r.ServiceIdentifier).NotEmpty().WithMessage("Bitte die Leistung (URN) angeben.").MaximumLength(500);
        RuleFor(r => r.ServiceName).MaximumLength(500);
        RuleFor(r => r.Format).IsInEnum();
        RuleFor(r => r.Description).MaximumLength(2000);
        RuleFor(r => r.SchemaUri)
            .MaximumLength(1000)
            .Must(u => string.IsNullOrWhiteSpace(u) || Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("Bitte die Schema-URI als absolute URI angeben.");
        RuleFor(r => r.SchemaContent)
            .Must((r, schema) => string.IsNullOrWhiteSpace(schema) || PayloadSyntax.IsWellFormed(r.Format, schema))
            .WithMessage(r => r.Format == Domain.Enums.PayloadFormat.Xml
                ? "Das Schema ist kein wohlgeformtes XML (XSD)."
                : "Das Schema ist kein gültiges JSON.");
    }
}
