using System.Text.Json.Serialization;

namespace FitPoint.Application.Interfaces;

public enum DatabaseDialogMode
{
    [JsonStringEnumMemberName("create")]
    Create,
    [JsonStringEnumMemberName("open")]
    Open,
}
