using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FitPoint.Infrastructure.Persistence;

internal static class SqliteDbContextOptions
{
    public static string ConnectionString(string path) =>
        new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString();

    public static DbContextOptions<FitPointDbContext> For(string path) =>
        new DbContextOptionsBuilder<FitPointDbContext>().UseSqlite(ConnectionString(path)).Options;
}
