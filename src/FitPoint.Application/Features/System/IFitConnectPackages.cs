namespace FitPoint.Application.Features.System;

/// <summary>Die mitgelieferten NuGet-Pakete des FIT-Connect-SDK.</summary>
public interface IFitConnectPackages
{
    IReadOnlyList<PackageVersionDto> All { get; }
}
