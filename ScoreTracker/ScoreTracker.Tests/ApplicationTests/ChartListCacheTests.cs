using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartListCacheTests
{
    private ChartCatalog _made = Catalogs.Of();

    [Fact]
    [Trait("Verifies", "CATALOG-013")]
    public async Task ClearCacheMakesEveryMixsChartListAgain()
    {
        var mixes = Enum.GetValues<MixEnum>();
        var charts = Charts();
        foreach (var mix in mixes) Assert.Empty(await charts.GetChartsWithGhosts(mix));
        _made = Catalogs.Of(mixes.Select(mix => new ChartBuilder().WithMix(mix).Build()).ToArray());
        foreach (var mix in mixes) Assert.Empty(await charts.GetChartsWithGhosts(mix));

        charts.ClearCache();

        foreach (var mix in mixes) Assert.Single(await charts.GetChartsWithGhosts(mix));
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public async Task AMixTheSiteDoesNotHaveIsRefusedAndNothingIsKeptForIt()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Charts(cache).GetChartsWithGhosts((MixEnum)999));

        Assert.Equal(0, cache.Count);
    }

    private EFChartRepository Charts(IMemoryCache? cache = null)
    {
        return new EFChartRepository(cache ?? new MemoryCache(new MemoryCacheOptions()),
            Mock.Of<IDbContextFactory<ChartAttemptDbContext>>(),
            new ChartCatalogKeeper(() => Task.FromResult(_made), FakeDateTime.At(2027, 1, 1, 9).Object,
                NullLogger<ChartCatalogKeeper>.Instance));
    }
}
