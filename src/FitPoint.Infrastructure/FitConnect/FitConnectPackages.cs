using System.Diagnostics;
using FitPoint.Application.Features.System;

namespace FitPoint.Infrastructure.FitConnect;

/// <summary>Liest die Versionen aus den mitgelieferten Dateien; so erscheinen auch indirekt verwendete SDK-Pakete.</summary>
internal sealed class FitConnectPackages : IFitConnectPackages
{
    public IReadOnlyList<PackageVersionDto> All { get; } =
    [
        .. Directory.EnumerateFiles(AppContext.BaseDirectory, "Fitko.FitConnect.*.dll")
            .Order(StringComparer.OrdinalIgnoreCase)
            .Select(file => new PackageVersionDto(Path.GetFileNameWithoutExtension(file), ReadVersion(file))),
    ];

    // Die Produktversion entspricht der Paketversion, ergänzt um "+<Commit>".
    private static string ReadVersion(string file) =>
        FileVersionInfo.GetVersionInfo(file).ProductVersion?.Split('+')[0] ?? "unbekannt";
}
