using System.Text.Json.Serialization;

namespace FitPoint.Application.Features.Settings;

public enum AppTheme
{
    [JsonStringEnumMemberName("light")]
    Light,
    [JsonStringEnumMemberName("dark")]
    Dark,
    [JsonStringEnumMemberName("system")]
    System,
}
