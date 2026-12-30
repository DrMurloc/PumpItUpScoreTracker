using System.Collections.Concurrent;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

internal sealed class Server
{
    private static readonly ConcurrentDictionary<int, Server> ByLine = new();

    private readonly Lock _turn = new();
    private readonly Queue<TaskCompletionSource> _asked = new();
    private LabPart? _part;
    private bool _waits;

    public static Server Behind(Uri line) => ByLine.GetOrAdd(line.Port, _ => new Server());

    public static void Forget(Uri line) => ByLine.TryRemove(line.Port, out _);

    public void Waits()
    {
        lock (_turn) _waits = true;
    }

    public void Answers()
    {
        lock (_turn) _waits = false;
        AnswersSoFar();
    }

    public void AnswersSoFar()
    {
        lock (_turn)
            while (_asked.TryDequeue(out var one)) one.SetResult();
    }

    public async Task IsAskedAsync()
    {
        for (var until = DateTime.UtcNow + StorybookFixture.LongerThanItEverTakes; DateTime.UtcNow < until; await Task.Delay(20))
            lock (_turn)
                if (_asked.Count > 0)
                    return;

        throw new TimeoutException("Nobody asked the server for anything.");
    }

    public Task<int> RedrawAsync() => _part?.RedrawAsync() ?? throw new InvalidOperationException("No live page is up behind this line.");

    public void HasUp(LabPart part) => _part = part;

    public Task AnswerAsync()
    {
        lock (_turn)
        {
            if (!_waits) return Task.CompletedTask;
            var one = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _asked.Enqueue(one);
            return one.Task;
        }
    }
}
