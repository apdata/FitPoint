using FluentValidation;

namespace FitPoint.Application.Features.Outbox;

internal sealed class SendReplyRequestValidator : AbstractValidator<SendReplyRequest>
{
    public SendReplyRequestValidator()
    {
        RuleFor(r => r.Subject).MaximumLength(500);
        Include(new SendContentValidator());
    }
}
