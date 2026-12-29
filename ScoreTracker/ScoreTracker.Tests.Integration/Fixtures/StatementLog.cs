using System.Collections.Concurrent;
using System.Data.Common;
using System.Diagnostics;

namespace ScoreTracker.Tests.Integration.Fixtures;

public sealed class StatementLog : IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>
{
    private const string EveryCommandWhoeverWroteIt = "SqlClientDiagnosticListener";
    private const string BeforeItRuns = "Microsoft.Data.SqlClient.WriteCommandBefore";

    private readonly ConcurrentDictionary<ActivityTraceId, ConcurrentQueue<string>> _watched = new();

    public StatementLog()
    {
        DiagnosticListener.AllListeners.Subscribe(this);
    }

    public async Task<IReadOnlyList<string>> During(Func<Task> request)
    {
        using var trace = new Activity(nameof(StatementLog)).SetIdFormat(ActivityIdFormat.W3C).Start();
        var statements = _watched[trace.TraceId] = new ConcurrentQueue<string>();
        await request();
        _watched.TryRemove(trace.TraceId, out _);
        return statements.ToArray();
    }

    public void OnNext(DiagnosticListener listener)
    {
        if (listener.Name == EveryCommandWhoeverWroteIt) listener.Subscribe(this);
    }

    public void OnNext(KeyValuePair<string, object?> said)
    {
        if (said.Key != BeforeItRuns || Activity.Current is not { } current || !_watched.TryGetValue(current.TraceId, out var statements)) return;
        if (said.Value?.GetType().GetProperty("Command")?.GetValue(said.Value) is DbCommand command) statements.Enqueue(command.CommandText);
    }

    public void OnCompleted()
    {
    }

    public void OnError(Exception error)
    {
    }
}
