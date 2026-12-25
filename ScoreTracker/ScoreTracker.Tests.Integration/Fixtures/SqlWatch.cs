using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Tests.Integration.Fixtures;

[ExcludeFromCodeCoverage]
internal sealed class CutOffException : Exception;

[ExcludeFromCodeCoverage]
internal sealed class SqlWatch : DbCommandInterceptor, IDbTransactionInterceptor
{
    public List<(string Sql, int Rows)> Changes { get; } = new();

    public List<string> Reads { get; } = new();

    public int Commits { get; private set; }

    public Func<string, Task> AfterChange { get; set; } = _ => Task.CompletedTask;

    public Func<Task> AfterCommit { get; set; } = () => Task.CompletedTask;

    public override async ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
        int result, CancellationToken cancellationToken = default)
    {
        Changes.Add((command.CommandText, result));
        await AfterChange(command.CommandText);
        return result;
    }

    public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command,
        CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
    {
        Reads.Add(command.CommandText);
        if (eventData.CommandSource == CommandSource.SaveChanges) await AfterChange(command.CommandText);
        return result;
    }

    public async Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        Commits++;
        await AfterCommit();
    }

    public IDbContextFactory<ChartAttemptDbContext> On(SqlServerFixture fixture)
    {
        return new Factory(new DbContextOptionsBuilder<ChartAttemptDbContext>()
            .UseSqlServer(fixture.ConnectionString).AddInterceptors(this).Options);
    }

    private sealed class Factory(DbContextOptions<ChartAttemptDbContext> options)
        : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext() => new(options, VerticalModelContributions.All());
    }
}
