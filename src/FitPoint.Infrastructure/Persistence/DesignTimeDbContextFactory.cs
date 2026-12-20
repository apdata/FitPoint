using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FitPoint.Infrastructure.Persistence;

/// <summary>Nur für "dotnet ef migrations add"; die Laufzeit nutzt den vom Benutzer gewählten Pfad.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FitPointDbContext>
{
    public FitPointDbContext CreateDbContext(string[] args) =>
        new(SqliteDbContextOptions.For(Path.Combine(Path.GetTempPath(), "fitpoint-design.db")));
}
