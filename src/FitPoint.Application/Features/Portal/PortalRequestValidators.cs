using FitPoint.Application.Features.FitConnect;
using FluentValidation;

namespace FitPoint.Application.Features.Portal;

internal sealed class ContactInfoValidator : AbstractValidator<ContactInfoDto>
{
    public ContactInfoValidator()
    {
        RuleFor(c => c.LegalName).NotEmpty().WithMessage("Bitte die Organisation angeben.");
        RuleFor(c => c.Address).NotEmpty().WithMessage("Bitte die Anschrift angeben.");
        RuleFor(c => c.Phone).NotEmpty().WithMessage("Bitte eine Telefonnummer angeben.");
        RuleFor(c => c.Email).NotEmpty().WithMessage("Bitte eine E-Mail-Adresse angeben.")
            .EmailAddress().WithMessage("Das ist keine gültige E-Mail-Adresse.");
    }
}

internal sealed class UpdatePortalDestinationRequestValidator : AbstractValidator<UpdatePortalDestinationRequest>
{
    /// <summary>Stilllegen ist endgültig und bleibt deshalb dem Self-Service-Portal vorbehalten.</summary>
    private static readonly string[] AllowedStatuses = ["Created", "Active", "Inactive"];

    public UpdatePortalDestinationRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("Bitte einen Namen angeben.")
            .MaximumLength(PortalLimits.MaxNameLength)
            .When(r => r.Name is not null);
        RuleFor(r => r.Status).Must(s => s is null || AllowedStatuses.Contains(s))
            .WithMessage("Dieser Status lässt sich nur im Self-Service-Portal setzen.");
        RuleFor(r => r.Contact!).SetValidator(new ContactInfoValidator()).When(r => r.Contact is not null);
    }
}

internal sealed class CreatePortalDestinationRequestValidator : AbstractValidator<CreatePortalDestinationRequest>
{
    public CreatePortalDestinationRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().WithMessage("Bitte einen Namen angeben.").MaximumLength(PortalLimits.MaxNameLength);
        RuleFor(r => r.Contact).NotNull().SetValidator(new ContactInfoValidator());
        RuleFor(r => r.ServiceIdentifier).NotEmpty().WithMessage("Bitte die Leistung (URN) angeben.");
        RuleFor(r => r.Regions).NotEmpty().WithMessage("Bitte mindestens eine Region angeben.");
        RuleForEach(r => r.Regions).Matches("^DE[0-9]{2,12}$").WithMessage("Regionen beginnen mit DE, z. B. DE02.");
        RuleFor(r => r.SchemaUri).Must(IsAbsoluteUri).WithMessage("Bitte die Schema-URI als absolute URI angeben.");
        RuleFor(r => r.Format).IsInEnum();
        RuleFor(r => r.ReplySchemaUri).Must(u => string.IsNullOrWhiteSpace(u) || IsAbsoluteUri(u))
            .WithMessage("Bitte die Schema-URI für Antworten als absolute URI angeben.");
    }

    private static bool IsAbsoluteUri(string? uri) => Uri.TryCreate(uri, UriKind.Absolute, out _);
}

internal static class PortalLimits
{
    /// <summary>Vorgabe von FIT-Connect.</summary>
    public const int MaxNameLength = 128;
}
