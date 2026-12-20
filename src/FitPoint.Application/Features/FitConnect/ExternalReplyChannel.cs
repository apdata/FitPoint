using FluentValidation;

namespace FitPoint.Application.Features.FitConnect;

/// <summary>Antwortkanäle außerhalb von FIT-Connect.</summary>
public enum ExternalReplyChannelType
{
    Email,
    DeMail,
    Elster,
    Fink,

    /// <summary>Postfach der DeutschlandID (früher BundID).</summary>
    IdBundDeMailbox,
}

/// <summary>
/// Adresse, an die der Empfänger außerhalb von FIT-Connect antworten soll. FIT-Connect übermittelt nur diese Angaben.
/// </summary>
/// <param name="Address">E-Mail- oder De-Mail-Adresse, ELSTER-Konto-ID, FINK-Postfachreferenz oder Postfach-UUID.</param>
/// <param name="PgpPublicKey">Nur E-Mail: öffentlicher Schlüssel, mit dem die Antwort verschlüsselt werden soll.</param>
/// <param name="DeliveryTicket">Nur ELSTER: Lieferticket.</param>
/// <param name="Reference">Nur ELSTER: Geschäftszeichen.</param>
/// <param name="Host">Nur FINK: Adresse des Servicekontos.</param>
/// <param name="UseStatusMonitor">Nur DeutschlandID: Statusmonitor nutzen.</param>
public sealed record ExternalReplyChannel(
    ExternalReplyChannelType Type,
    string Address,
    string? PgpPublicKey = null,
    string? DeliveryTicket = null,
    string? Reference = null,
    string? Host = null,
    bool UseStatusMonitor = false)
{
    /// <summary>Bezeichnung, unter der ein Zustellpunkt den Kanal in <see cref="PublicServiceInfoDto.ReplyChannels"/> anbietet.</summary>
    public static string NameOf(ExternalReplyChannelType type) => type switch
    {
        ExternalReplyChannelType.Email => "E-Mail",
        ExternalReplyChannelType.DeMail => "De-Mail",
        ExternalReplyChannelType.Elster => "ELSTER",
        ExternalReplyChannelType.Fink => "FINK",
        _ => "DeutschlandID-Postfach",
    };
}

internal sealed class ExternalReplyChannelValidator : AbstractValidator<ExternalReplyChannel>
{
    private const string PgpHeader = "-----BEGIN PGP PUBLIC KEY BLOCK-----";

    public ExternalReplyChannelValidator()
    {
        RuleFor(c => c.Type).IsInEnum();
        RuleFor(c => c.Address).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Bitte die Adresse für Antworten angeben.")
            .MaximumLength(500)
            .EmailAddress().WithMessage("Das ist keine gültige Adresse.")
            .When(c => c.Type is ExternalReplyChannelType.Email or ExternalReplyChannelType.DeMail, ApplyConditionTo.CurrentValidator)
            .Must(a => Guid.TryParse(a, out _)).WithMessage("Die Kennung des Postfachs ist eine UUID.")
            .When(c => c.Type == ExternalReplyChannelType.IdBundDeMailbox, ApplyConditionTo.CurrentValidator);
        RuleFor(c => c.PgpPublicKey)
            .Must(k => string.IsNullOrWhiteSpace(k) || k.Trim().StartsWith(PgpHeader, StringComparison.Ordinal))
            .WithMessage($"Der öffentliche PGP-Schlüssel beginnt mit {PgpHeader}")
            .MaximumLength(50_000);
        RuleFor(c => c.DeliveryTicket).MaximumLength(500);
        RuleFor(c => c.Reference).MaximumLength(500);
        RuleFor(c => c.Host)
            .Must(h => string.IsNullOrWhiteSpace(h) || Uri.TryCreate(h, UriKind.Absolute, out _))
            .WithMessage("Bitte eine vollständige Adresse angeben, z. B. https://…");
    }
}
