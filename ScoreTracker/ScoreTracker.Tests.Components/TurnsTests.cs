using Microsoft.AspNetCore.Components;
using ScoreTracker.Web.Components.CommunityTools.Wires;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TurnsTests
{
    private readonly Turns _turns = new();
    private readonly List<string> _happened = [];

    private Task Save(string what) => _turns.SaveAsync(() =>
    {
        _happened.Add(what);
        return Task.CompletedTask;
    });

    private Task Read(params TaskCompletionSource<string>[] answers)
    {
        var next = new Queue<TaskCompletionSource<string>>(answers);
        return _turns.ReadAsync(() => next.Dequeue().Task, _happened.Add);
    }

    [Fact]
    public async Task ASaveWaitsForTheOneBeforeItAndForNoReading()
    {
        var (first, answer) = (new TaskCompletionSource(), new TaskCompletionSource<string>());
        var slow = _turns.SaveAsync(async () =>
        {
            await first.Task;
            _happened.Add("the first");
        });
        var second = Save("the second");
        Assert.Empty(_happened);
        first.SetResult();
        await Task.WhenAll(slow, second);

        _ = Read(answer);
        await Save("the third");

        Assert.Equal(["the first", "the second", "the third"], _happened);
    }

    [Fact]
    public async Task AnAnswerFromBeforeASaveIsNeverTakenInAndWhoeverReadsWaitsForTheNextOne()
    {
        var (old, current) = (new TaskCompletionSource<string>(), new TaskCompletionSource<string>());
        var reading = Read(old, current);
        await Save("a save");

        old.SetResult("the old answer");
        await Task.Yield();
        Assert.False(reading.IsCompleted);
        current.SetResult("the current answer");
        await reading;

        Assert.Equal(["a save", "the current answer"], _happened);
    }

    [Fact]
    public async Task AnAnswerThatComesInTheMiddleOfASaveWaitsAndIsAskedForAgain()
    {
        var (saves, old, current) = (new TaskCompletionSource(), new TaskCompletionSource<string>(), new TaskCompletionSource<string>());
        var reading = Read(old, current);
        var saving = _turns.SaveAsync(() => saves.Task);

        old.SetResult("the old answer");
        current.SetResult("the current answer");
        await Task.Yield();
        Assert.Empty(_happened);
        saves.SetResult();
        await Task.WhenAll(saving, reading);

        Assert.Equal(["the current answer"], _happened);
    }

    [Fact]
    public Task WhoeverSavedFirstGoesOnFirstThoughTheirAnswerWasOvertaken() => AsOnAPage(async () =>
    {
        var (old, late, current) = (new TaskCompletionSource<string>(), new TaskCompletionSource<string>(), new TaskCompletionSource<string>());
        await Save("the first save");
        var first = GoesOnAsync("the first", Read(old, late));
        await Save("the second save");
        var second = GoesOnAsync("the second", Read(current));

        old.SetResult("the old answer");
        current.SetResult("the current answer");
        late.SetResult("the same again");
        await Task.WhenAll(first, second);

        Assert.Equal(["the first goes on", "the second goes on"], _happened.TakeLast(2));
    });

    private static Task AsOnAPage(Func<Task> test) => Dispatcher.CreateDefault().InvokeAsync(test);

    private async Task GoesOnAsync(string who, Task reading)
    {
        await reading;
        _happened.Add($"{who} goes on");
    }

    [Fact]
    public async Task AReadingThatFailsHoldsNobodyUp()
    {
        var (failing, current) = (new TaskCompletionSource<string>(), new TaskCompletionSource<string>());
        var first = Read(failing);
        var second = Read(current);

        current.SetResult("the current answer");
        failing.SetException(new TimeoutException());

        await Assert.ThrowsAsync<TimeoutException>(() => first);
        await second;
        Assert.Equal(["the current answer"], _happened);
    }

    [Fact]
    public async Task ASaveThatFailsSaysSoAndLetsTheNextOneThrough()
    {
        await Assert.ThrowsAsync<TimeoutException>(() => _turns.SaveAsync(() => throw new TimeoutException()));

        await Save("the next");

        Assert.Equal(["the next"], _happened);
    }
}
