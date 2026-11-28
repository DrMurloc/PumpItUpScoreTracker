using System;
using System.Threading;
using System.Threading.Tasks;
using ScoreTracker.Domain.Events;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PumbilityProjectionCacheConsumerTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "PMBPLAY-009")]
    public async Task RecalculatedStatsDropTheProjectionBuiltBeforeThem()
    {
        using var cache = new PumbilityProjectionCache();
        var computed = 0;
        Task<ProjectionSweep> Compute()
        {
            computed++;
            return Task.FromResult<ProjectionSweep>(null!);
        }

        await cache.GetOrAdd(UserId, MixEnum.Phoenix2, Compute);
        await new PumbilityProjectionCacheConsumer(cache)
            .Handle(new PlayerStatsUpdatedEvent(UserId, null!, MixEnum.Phoenix2), CancellationToken.None);
        await cache.GetOrAdd(UserId, MixEnum.Phoenix2, Compute);

        Assert.Equal(2, computed);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-009")]
    public async Task StatsOnOneMixLeaveTheOthersProjectionAlone()
    {
        using var cache = new PumbilityProjectionCache();
        var computed = 0;
        Task<ProjectionSweep> Compute()
        {
            computed++;
            return Task.FromResult<ProjectionSweep>(null!);
        }

        await cache.GetOrAdd(UserId, MixEnum.Phoenix, Compute);
        await new PumbilityProjectionCacheConsumer(cache)
            .Handle(new PlayerStatsUpdatedEvent(UserId, null!, MixEnum.Phoenix2), CancellationToken.None);
        await cache.GetOrAdd(UserId, MixEnum.Phoenix, Compute);

        Assert.Equal(1, computed);
    }
}
