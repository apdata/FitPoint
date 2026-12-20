using FluentValidation;

namespace FitPoint.Application.Features.Settings;

internal sealed class AppSettingsValidator : AbstractValidator<AppSettingsDto>
{
    public const int MinSyncIntervalMinutes = 1;
    public const int MaxSyncIntervalMinutes = 1440;

    public AppSettingsValidator()
    {
        RuleFor(s => s.Theme).IsInEnum();
        RuleFor(s => s.LogLevel).IsInEnum();
        RuleFor(s => s.SyncIntervalMinutes)
            .InclusiveBetween(MinSyncIntervalMinutes, MaxSyncIntervalMinutes)
            .WithMessage($"Das Intervall muss zwischen {MinSyncIntervalMinutes} und {MaxSyncIntervalMinutes} Minuten liegen.");
        RuleFor(s => s.ExportDirectory)
            .Must(path => Path.IsPathFullyQualified(path!))
            .When(s => !string.IsNullOrWhiteSpace(s.ExportDirectory))
            .WithMessage("Das Exportverzeichnis muss ein vollständiger Pfad sein.");
        RuleFor(s => s.BackupDirectory)
            .Must(path => Path.IsPathFullyQualified(path!))
            .When(s => !string.IsNullOrWhiteSpace(s.BackupDirectory))
            .WithMessage("Das Sicherungsverzeichnis muss ein vollständiger Pfad sein.");
    }
}
