using FitPoint.Application.Common;
using FitPoint.Domain.Enums;
using FluentValidation;

namespace FitPoint.Application.Features.Outbox;

/// <summary>Regeln für Fachdaten und Anhänge, gleich für Einreichung und Antwort.</summary>
internal sealed class SendContentValidator : AbstractValidator<ISendContent>
{
    /// <summary>Obergrenze für alle Anhänge zusammen; der Inhalt läuft als Base64 durch die lokale API.</summary>
    public const long MaxTotalAttachmentBytes = 50L * 1024 * 1024;

    public const int MaxAttachmentCount = 50;

    public SendContentValidator()
    {
        RuleFor(r => r.Format).IsInEnum();
        RuleFor(r => r.DataSchemaUri)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out _))
            .WithMessage("Bitte die Schema-URI der Fachdaten als absolute URI angeben.");
        RuleFor(r => r.Data)
            .NotEmpty().WithMessage("Bitte Fachdaten angeben.")
            .Must((r, data) => IsWellFormed(r.Format, data))
            .WithMessage(r => r.Format == PayloadFormat.Xml ? "Die Fachdaten sind kein wohlgeformtes XML." : "Die Fachdaten sind kein gültiges JSON.");
        RuleFor(r => r.Attachments)
            .Must(a => a is null || a.Count <= MaxAttachmentCount)
            .WithMessage($"Höchstens {MaxAttachmentCount} Anhänge.")
            .Must(a => a is null || a.Sum(x => (long)(x.Content?.Length ?? 0)) <= MaxTotalAttachmentBytes)
            .WithMessage($"Die Anhänge sind zusammen größer als {MaxTotalAttachmentBytes / 1024 / 1024} MB.");
        RuleForEach(r => r.Attachments).ChildRules(a =>
        {
            a.RuleFor(x => x.FileName).NotEmpty().WithMessage("Jeder Anhang braucht einen Dateinamen.").MaximumLength(260);
            a.RuleFor(x => x.MimeType).MaximumLength(200);
            a.RuleFor(x => x.Description).MaximumLength(2000);
            a.RuleFor(x => x.Content).NotEmpty().WithMessage(x => $"Der Anhang „{x.FileName}“ ist leer.");
        });
    }

    private static bool IsWellFormed(PayloadFormat format, string data) =>
        string.IsNullOrWhiteSpace(data) || PayloadSyntax.IsWellFormed(format, data); // leer meldet NotEmpty
}
