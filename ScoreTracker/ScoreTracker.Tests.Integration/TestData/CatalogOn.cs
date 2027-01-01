using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Tests.Integration.TestData;

[ExcludeFromCodeCoverage]
internal static class CatalogOn
{
    public static ChartCatalogKeeper Keeper(IDbContextFactory<ChartAttemptDbContext> database)
    {
        return new ChartCatalogKeeper(new ChartCatalogReader(database).Read, new FixedClock(DateTimeOffset.UnixEpoch),
            NullLogger<ChartCatalogKeeper>.Instance);
    }

    public static EFChartRepository Charts(IDbContextFactory<ChartAttemptDbContext> database,
        ChartCatalogKeeper? keeper = null)
    {
        return new EFChartRepository(new MemoryCache(new MemoryCacheOptions()), database, keeper ?? Keeper(database));
    }
}
