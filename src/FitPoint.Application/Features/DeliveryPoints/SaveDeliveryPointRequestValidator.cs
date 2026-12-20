using FluentValidation;

namespace FitPoint.Application.Features.DeliveryPoints;

internal sealed class SaveDeliveryPointRequestValidator : AbstractValidator<SaveDeliveryPointRequest>
{
    public SaveDeliveryPointRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("Bitte einen Namen angeben.").MaximumLength(200);
        RuleFor(r => r.DestinationId).NotEmpty().WithMessage("Bitte die Destination-ID angeben.");
        RuleFor(r => r.Type).IsInEnum();
        RuleFor(r => r.CredentialId).NotEmpty().WithMessage("Bitte Zugangsdaten auswählen.");
    }
}
