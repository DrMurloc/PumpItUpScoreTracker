using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartListCacheTests
{
    [Fact]
    [Trait("Verifies", "CATALOG-013")]
    [Trait("Verifies", "PQL-015")]
    public void ClearCacheDropsEveryMixsChartListAndWhatFiltersAskOfIt()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var mixes = Enum.GetValues<MixEnum>();
        foreach (var mix in mixes)
        {
            cache.Set(EFChartRepository.ChartCacheKey(MixIds.For(mix), SeasonId.AllTime), new object(),
                TimeSpan.FromDays(14));
            cache.Set(PqlMix.CacheKey(mix), new object(), TimeSpan.FromDays(1));
        }

        new EFChartRepository(cache, Mock.Of<IDbContextFactory<ChartAttemptDbContext>>()).ClearCache();

        Assert.All(mixes, mix =>
            Assert.False(cache.TryGetValue(EFChartRepository.ChartCacheKey(MixIds.For(mix), SeasonId.AllTime), out _),
                $"{mix}'s chart list survived Clear Cache"));
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public async Task AMixTheSiteDoesNotHaveIsRefusedAndNothingIsKeptForIt()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var charts = new EFChartRepository(cache, Mock.Of<IDbContextFactory<ChartAttemptDbContext>>());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => charts.GetChartsWithGhosts((MixEnum)999));

        Assert.Equal(0, cache.Count);
    }
}
