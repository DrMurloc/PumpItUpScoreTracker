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
        var reader = new ChartCatalogReader(database, NullLogger<ChartCatalogReader>.Instance);
        return new ChartCatalogKeeper(reader.Read, new FixedClock(DateTimeOffset.UnixEpoch),
            NullLogger<ChartCatalogKeeper>.Instance);
    }

    public static EFChartRepository Charts(IDbContextFactory<ChartAttemptDbContext> database,
        ChartCatalogKeeper? keeper = null)
    {
        return new EFChartRepository(new MemoryCache(new MemoryCacheOptions()), database, keeper ?? Keeper(database));
    }
}
