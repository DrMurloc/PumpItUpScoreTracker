using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

public sealed class SeedGuardedCacheTests
{
    private readonly SeedGuardedCache _guard = new();

    [Fact]
    public async Task AReadThatStartedBeforeASeedIsNotKeptWhenItFinishesAfterIt()
    {
        var finish = new TaskCompletionSource();
        var lateRead = Read("the old catalog", finish.Task);

        _guard.Forget();
        finish.SetResult();

        Assert.Equal("the old catalog", await lateRead);
        Assert.Equal("the new catalog", await Read("the new catalog", Task.CompletedTask));
    }

    [Fact]
    public async Task AReadIsKeptUntilTheNextSeed()
    {
        await Read("the first catalog", Task.CompletedTask);
        Assert.Equal("the first catalog", await Read("the second catalog", Task.CompletedTask));

        _guard.Forget();

        Assert.Equal("the second catalog", await Read("the second catalog", Task.CompletedTask));
    }

    private Task<string?> Read(string catalog, Task finished)
    {
        return ((IMemoryCache)_guard).GetOrCreateAsync("charts", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(14);
            await finished;
            return catalog;
        });
    }
}
