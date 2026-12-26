using System.Collections.Concurrent;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

internal sealed class Moment
{
    private static readonly ConcurrentDictionary<string, Moment> Waiting = new();

    private readonly TaskCompletionSource _comes = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _passed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Comes => _comes.Task;

    public static Moment Of(string? name)
    {
        if (name != null) return Waiting.GetOrAdd(name, _ => new Moment());
        var now = new Moment();
        now._comes.SetResult();
        return now;
    }

    public void Passes() => _passed.TrySetResult();

    public Task LetItComeAsync()
    {
        _comes.TrySetResult();
        return _passed.Task;
    }
}
