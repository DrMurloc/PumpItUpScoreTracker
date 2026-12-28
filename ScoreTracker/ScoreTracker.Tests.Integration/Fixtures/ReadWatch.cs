using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Tests.Integration.Fixtures;

[ExcludeFromCodeCoverage]
internal sealed class ReadWatch : DbCommandInterceptor
{
    public List<(string Sql, int Limit)> Reads { get; } = new();

    public IEnumerable<string> Of(string table) =>
        Reads.Select(read => read.Sql).Where(sql => sql.Contains($"[scores].[{table}]"));

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.CommandSource != CommandSource.SaveChanges)
            lock (Reads) Reads.Add((command.CommandText, command.CommandTimeout));
        return ValueTask.FromResult(result);
    }

    public IDbContextFactory<ChartAttemptDbContext> On(SqlServerFixture fixture, params IInterceptor[] others)
    {
        return new Factory(new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(fixture.ConnectionString).AddInterceptors([this, ..others]).Options);
    }

    private sealed class Factory(DbContextOptions<ChartAttemptDbContext> options)
        : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext() => new(options, VerticalModelContributions.All());
    }
}
