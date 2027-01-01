using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Data.DevTooling;

public sealed class DevEnvironmentSeeder : IDevEnvironmentSeeder
{
    private readonly IMemoryCache _cache;
    private readonly IChartRepository _charts;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly IOptions<ProdSyncConfiguration> _options;

    public DevEnvironmentSeeder(IDbContextFactory<ChartAttemptDbContext> factory,
        IOptions<ProdSyncConfiguration> options, IMemoryCache cache, IChartRepository charts)
    {
        _factory = factory;
        _options = options;
        _cache = cache;
        _charts = charts;
    }

    public async Task PopulateFromApi(string apiToken, Guid localUserId, Action<string> reportProgress,
        CancellationToken cancellationToken = default)
    {
        var reader = new DevApiReader(new DevCatalogWriter(_factory),
            _options.Value.BaseUrl, _cache);
        await reader.Populate(apiToken, localUserId, reportProgress, cancellationToken);
        _charts.ClearCache();
    }
}

[ExcludeFromCodeCoverage]
public sealed class ProdSyncConfiguration
{
    public const string SectionName = "ProdSync";

    public string BaseUrl { get; set; } = "https://piuscores.arroweclip.se/";
}
