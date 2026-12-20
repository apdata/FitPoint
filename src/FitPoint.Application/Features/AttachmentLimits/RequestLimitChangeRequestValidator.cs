using FluentValidation;

namespace FitPoint.Application.Features.AttachmentLimits;

internal sealed class RequestLimitChangeRequestValidator : AbstractValidator<RequestLimitChangeRequest>
{
    public RequestLimitChangeRequestValidator()
    {
        RuleFor(r => r.Side).IsInEnum();
        RuleFor(r => r.MaxCount).GreaterThan(0).WithMessage("Bitte eine Anzahl größer als 0 angeben.");
        RuleFor(r => r.MaxFileBytes).GreaterThan(0).WithMessage("Bitte eine Größe größer als 0 angeben.");
        RuleFor(r => r.MaxTotalBytes).GreaterThanOrEqualTo(r => r.MaxFileBytes)
            .WithMessage("Die Gesamtgröße muss mindestens so groß sein wie eine einzelne Datei.");
        RuleFor(r => r.Reason).NotEmpty().WithMessage("Bitte eine Begründung angeben.");
        RuleFor(r => r.ContactEmail).EmailAddress().WithMessage("Das ist keine gültige E-Mail-Adresse.")
            .When(r => !string.IsNullOrWhiteSpace(r.ContactEmail));
    }
}
