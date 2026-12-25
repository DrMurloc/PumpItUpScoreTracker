using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ScoreTracker.Tests.E2E.Support;

public sealed class StatementLog : DbCommandInterceptor
{
    private readonly ConcurrentDictionary<ActivityTraceId, ConcurrentQueue<string>> _watched = new();

    public async Task<IReadOnlyList<string>> During(Func<Task> request)
    {
        using var trace = new Activity(nameof(StatementLog)).SetIdFormat(ActivityIdFormat.W3C).Start();
        var statements = _watched[trace.TraceId] = new ConcurrentQueue<string>();
        await request();
        _watched.TryRemove(trace.TraceId, out _);
        return statements.ToArray();
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        if (Activity.Current is { } current && _watched.TryGetValue(current.TraceId, out var statements))
            statements.Enqueue(command.CommandText);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
        CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        return ValueTask.FromResult(ReaderExecuting(command, eventData, result));
    }
}
