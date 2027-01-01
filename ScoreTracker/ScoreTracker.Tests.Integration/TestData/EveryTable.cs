using Microsoft.EntityFrameworkCore;
using ScoreTracker.Tests.Integration.Fixtures;

namespace ScoreTracker.Tests.Integration.TestData;

[ExcludeFromCodeCoverage]
internal static class EveryTable
{
    public static async Task<IReadOnlyDictionary<string, string>> Of(SqlServerFixture fixture, params string[] but)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var tables = await database.Database.SqlQueryRaw<string>("SELECT QUOTENAME(s.name) + '.' + QUOTENAME(t.name) AS [Value] FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name <> 'dbo'").ToArrayAsync();
        var held = new Dictionary<string, string>();
        foreach (var table in tables.Where(table => !but.Contains(table))) held[table] = (await database.Database.SqlQueryRaw<string>($"SELECT ISNULL((SELECT * FROM {table} FOR JSON PATH), '') AS [Value]").ToArrayAsync()).Single();
        return held;
    }
}
