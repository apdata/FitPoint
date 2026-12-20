using System.ComponentModel.DataAnnotations;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.System;

/// <summary>Konfigurationsabschnitt "FitConnect".</summary>
public sealed class FitConnectOptions
{
    public const string SectionName = "FitConnect";

    /// <summary>Mock: simulierte Kommunikation ohne Netz. Production: echte FIT-Connect-API über das SDK.</summary>
    [EnumDataType(typeof(FitConnectMode), ErrorMessage = "FitConnect:Mode muss Mock oder Production sein.")]
    public FitConnectMode Mode { get; init; } = FitConnectMode.Mock;
}
