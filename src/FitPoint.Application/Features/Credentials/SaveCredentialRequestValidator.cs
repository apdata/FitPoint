using FluentValidation;

namespace FitPoint.Application.Features.Credentials;

internal sealed class SaveCredentialRequestValidator : AbstractValidator<SaveCredentialRequest>
{
    public SaveCredentialRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("Bitte einen Namen angeben.").MaximumLength(200);
        RuleFor(r => r.Environment).IsInEnum();
        RuleFor(r => r.ClientId).NotEmpty().WithMessage("Bitte die Client-ID angeben.").MaximumLength(200);
        RuleFor(r => r.ClientSecret).MaximumLength(1000);
    }
}
