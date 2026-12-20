using FluentValidation;

namespace FitPoint.Application.Features.KeySets;

internal sealed class CreateKeySetRequestValidator : AbstractValidator<CreateKeySetRequest>
{
    public CreateKeySetRequestValidator()
    {
        // Common Name und Organisation sind in X.509 auf 64 Zeichen begrenzt; beim Namen kommt der Zweck dazu.
        RuleFor(r => r.Name)
            .NotEmpty().WithMessage("Bitte einen Namen angeben.")
            .MaximumLength(40).WithMessage("Höchstens 40 Zeichen.");
        RuleFor(r => r.Organization).MaximumLength(64).WithMessage("Höchstens 64 Zeichen.");
    }
}
