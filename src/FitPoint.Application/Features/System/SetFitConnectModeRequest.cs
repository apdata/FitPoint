using System.ComponentModel.DataAnnotations;
using FitPoint.Domain.Enums;

namespace FitPoint.Application.Features.System;

public sealed record SetFitConnectModeRequest(
    [Required(ErrorMessage = "Der Modus fehlt.")]
    [EnumDataType(typeof(FitConnectMode), ErrorMessage = "Der Modus muss Mock oder Production sein.")]
    FitConnectMode? Mode);
