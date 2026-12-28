using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class KeptAnswersTests : IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private int _asked;

    public void Dispose() => _cache.Dispose();

    private Task<string> Ask(Func<Task<string>> ask, CancellationToken cancellationToken = default)
    {
        return _cache.Keep("answer", TimeSpan.FromHours(1), () =>
        {
            Interlocked.Increment(ref _asked);
            return ask();
        }, cancellationToken);
    }

    [Fact]
    public async Task AnAnswerIsAskedForOnce()
    {
        Assert.Equal("first", await Ask(() => Task.FromResult("first")));
        Assert.Equal("first", await Ask(() => Task.FromResult("second")));

        Assert.Equal(1, _asked);
    }

    [Fact]
    public async Task ClearingItWhileItIsStillBeingAskedLeavesNoOldAnswerBehind()
    {
        var database = new TaskCompletionSource<string>();
        var asking = Ask(() => database.Task);

        _cache.Remove("answer");
        database.SetResult("before the save");

        Assert.Equal("before the save", await asking);
        Assert.Equal("after the save", await Ask(() => Task.FromResult("after the save")));
    }

    [Fact]
    public async Task AnAnswerThatFailedIsAskedForAgain()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Ask(() => throw new InvalidOperationException("the database is having a day")));
        await Assert.ThrowsAsync<TimeoutException>(() => Ask(() => Task.FromException<string>(new TimeoutException())));

        Assert.Equal("there it is", await Ask(() => Task.FromResult("there it is")));
    }

    [Fact]
    public async Task AnAnswerThatFailedAfterEverybodyLeftIsNotKeptEither()
    {
        var database = new TaskCompletionSource<string>();
        using var leaving = new CancellationTokenSource();
        var left = Ask(() => database.Task, leaving.Token);
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left);

        database.SetException(new TimeoutException());
        var gaveUp = DateTime.UtcNow.AddSeconds(20);
        while (_cache.Count > 0 && DateTime.UtcNow < gaveUp) await Task.Delay(5);

        Assert.Equal("there it is", await Ask(() => Task.FromResult("there it is")));
    }

    [Fact]
    public async Task WhoeverLeavesEarlyDoesNotTakeTheAnswerFromTheOthers()
    {
        var database = new TaskCompletionSource<string>();
        using var leaving = new CancellationTokenSource();
        var left = Ask(() => database.Task, leaving.Token);
        var stayed = Ask(() => database.Task);

        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left);
        database.SetResult("answer");

        Assert.Equal("answer", await stayed);
        Assert.Equal("answer", await Ask(() => Task.FromResult("another")));
        Assert.Equal(1, _asked);
    }
}
