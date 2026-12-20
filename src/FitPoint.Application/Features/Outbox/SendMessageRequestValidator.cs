using FitPoint.Application.Features.FitConnect;
using FluentValidation;

namespace FitPoint.Application.Features.Outbox;

internal sealed class SendMessageRequestValidator : AbstractValidator<SendMessageRequest>
{
    public SendMessageRequestValidator()
    {
        RuleFor(r => r.SenderDeliveryPointId).NotEmpty().WithMessage("Bitte einen Absender wählen.");
        RuleFor(r => r.RecipientDestinationId).NotEmpty().WithMessage("Bitte die Destination-ID des Empfängers angeben.");
        RuleFor(r => r.ServiceIdentifier).NotEmpty().WithMessage("Bitte die Leistung (URN) angeben.").MaximumLength(500);
        RuleFor(r => r.ServiceName).MaximumLength(500);
        RuleFor(r => r.Region).MaximumLength(200);
        RuleFor(r => r.Subject).MaximumLength(500);
        RuleFor(r => r.ReplySchemaUri)
            .Must(u => string.IsNullOrWhiteSpace(u) || Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("Bitte die Schema-URI für Antworten als absolute URI angeben.");
        RuleFor(r => r.ExternalReplyChannel!).SetValidator(new ExternalReplyChannelValidator()).When(r => r.ExternalReplyChannel is not null);
        RuleFor(r => r.ExternalReplyChannel)
            .Null().WithMessage("Bitte nur einen Antwortkanal angeben.").When(r => !string.IsNullOrWhiteSpace(r.ReplySchemaUri));
        Include(new SendContentValidator());
    }
}
