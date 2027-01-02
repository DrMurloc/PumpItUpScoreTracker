using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFChartSkillMetricRepositoryTests : IAsyncLifetime
{
    private const string Source = "piucenter";
    private const string OtherSource = "someone-else";

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public EFChartSkillMetricRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private readonly IMemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    private EFChartSkillMetricRepository BuildRepository() => new(_cache, _fixture.DbContextFactory);

    private static ChartSkillMetric Metric(Guid chartId, string name, decimal value) =>
        new(chartId, name, value, null);

    [Fact]
    [Trait("Verifies", "PIUC-014")]
    public async Task ABatchReplaceSwapsEveryListedChartAndOnlyThose()
    {
        var first = await _seed.SeedChartAsync();
        var second = await _seed.SeedChartAsync();
        var untouched = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(first, Source,
            new[] { Metric(first, "nps", 1.0m), Metric(first, "badge_fraction:jack", 0.4m) },
            CancellationToken.None);
        await repository.ReplaceChartMetrics(untouched, Source,
            new[] { Metric(untouched, "nps", 5.5m) }, CancellationToken.None);
        await repository.ReplaceChartMetrics(untouched, OtherSource,
            new[] { Metric(untouched, "nps", 99m) }, CancellationToken.None);

        await repository.ReplaceChartMetrics(Source,
            new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [first] = new[] { Metric(first, "nps", 2.0m) },
                [second] = new[] { Metric(second, "nps", 3.0m) }
            }, CancellationToken.None);

        var bySource = await repository.GetMetricsByChart(Source, CancellationToken.None);
        Assert.Equal(2.0m, Assert.Single(bySource[first]).Value);
        Assert.Equal(3.0m, Assert.Single(bySource[second]).Value);
        Assert.Equal(5.5m, Assert.Single(bySource[untouched]).Value);
        Assert.Equal(99m,
            (await repository.GetMetrics(new[] { untouched }, OtherSource, CancellationToken.None))
            .Single().Value);
    }

    [Fact]
    public async Task SomebodyWhoLeavesDoesntMakeTheNextReaderStartOver()
    {
        var chart = await _seed.SeedChartAsync();
        await BuildRepository().ReplaceChartMetrics(chart, Source, [Metric(chart, "nps", 10.7m)], CancellationToken.None);
        var (watch, held) = (new ReadWatch(), new HeldRead());
        var repository = new EFChartSkillMetricRepository(_cache, watch.On(_fixture, held));
        using var leaving = new CancellationTokenSource();

        var left = repository.GetMetrics([chart], Source, leaving.Token);
        await held.Begun;
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left);
        held.LetGo();

        Assert.Equal(10.7m, Assert.Single(await repository.GetMetrics([chart], Source, CancellationToken.None)).Value);
        Assert.Single(watch.Of("ChartSkillMetric"));
    }

    [Fact]
    public async Task GetMetricsReturnsOnlyTheChartsAskedFor()
    {
        var wanted = await _seed.SeedChartAsync();
        var other = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(wanted, Source,
            new[] { Metric(wanted, "nps", 10.7m), Metric(wanted, "badge_fraction:bracket", 0.5m) },
            CancellationToken.None);
        await repository.ReplaceChartMetrics(other, Source,
            new[] { Metric(other, "nps", 3.1m) }, CancellationToken.None);

        var result = await repository.GetMetrics(new[] { wanted }, Source, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.All(result, m => Assert.Equal(wanted, m.ChartId));
        Assert.Equal(10.7m, result.Single(m => m.MetricName == "nps").Value);
    }

    [Fact]
    [Trait("Verifies", "PIUC-014")]
    public async Task AWriteIsVisibleToTheNextRead()
    {
        var chart = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(chart, Source, new[] { Metric(chart, "nps", 8.0m) },
            CancellationToken.None);
        Assert.Equal(8.0m, (await repository.GetMetrics(new[] { chart }, Source, CancellationToken.None))
            .Single().Value);

        await BuildRepository().ReplaceChartMetrics(chart, Source, new[] { Metric(chart, "nps", 12.5m) },
            CancellationToken.None);

        var result = await repository.GetMetrics(new[] { chart }, Source, CancellationToken.None);
        Assert.Equal(12.5m, Assert.Single(result).Value);
    }

    [Fact]
    public async Task SourcesAreCachedApart()
    {
        var chart = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(chart, Source, new[] { Metric(chart, "nps", 10.0m) },
            CancellationToken.None);
        await repository.ReplaceChartMetrics(chart, OtherSource, new[] { Metric(chart, "nps", 99.0m) },
            CancellationToken.None);

        Assert.Equal(10.0m, (await repository.GetMetrics(new[] { chart }, Source, CancellationToken.None))
            .Single().Value);
        Assert.Equal(99.0m, (await repository.GetMetrics(new[] { chart }, OtherSource, CancellationToken.None))
            .Single().Value);
    }

    [Fact]
    public async Task ReplacingWithNothingClearsTheChart()
    {
        var chart = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(chart, Source, new[] { Metric(chart, "nps", 8.0m) },
            CancellationToken.None);

        await repository.ReplaceChartMetrics(chart, Source, Array.Empty<ChartSkillMetric>(),
            CancellationToken.None);

        Assert.Empty(await repository.GetMetrics(new[] { chart }, Source, CancellationToken.None));
        Assert.DoesNotContain(chart, await repository.GetChartIdsWithMetrics(Source, CancellationToken.None));
    }

    [Fact]
    public async Task GetChartIdsWithMetricsSeesWritesAndIsSourceScoped()
    {
        var mine = await _seed.SeedChartAsync();
        var theirs = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(mine, Source, new[] { Metric(mine, "nps", 8.0m) },
            CancellationToken.None);
        await repository.ReplaceChartMetrics(theirs, OtherSource, new[] { Metric(theirs, "nps", 8.0m) },
            CancellationToken.None);

        var ids = await repository.GetChartIdsWithMetrics(Source, CancellationToken.None);

        Assert.Contains(mine, ids);
        Assert.DoesNotContain(theirs, ids);
    }

    [Fact]
    public async Task AChartWithNoMetricsIsAbsentRatherThanAnError()
    {
        var chart = await _seed.SeedChartAsync();

        Assert.Empty(await BuildRepository().GetMetrics(new[] { chart }, Source, CancellationToken.None));
    }

    [Fact]
    public async Task GetMetricsByChartReturnsTheWholeSourceKeyedByChart()
    {
        var first = await _seed.SeedChartAsync();
        var second = await _seed.SeedChartAsync();
        var foreign = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(first, Source,
            new[] { Metric(first, "top3:drill", 1m), Metric(first, "nps", 11.2m) }, CancellationToken.None);
        await repository.ReplaceChartMetrics(second, Source,
            new[] { Metric(second, "top3:twist_over90", 1m) }, CancellationToken.None);
        await repository.ReplaceChartMetrics(foreign, OtherSource,
            new[] { Metric(foreign, "nps", 9.9m) }, CancellationToken.None);

        var byChart = await repository.GetMetricsByChart(Source, CancellationToken.None);

        Assert.Equal(2, byChart.Count);
        Assert.Equal(11.2m, byChart[first].Single(m => m.MetricName == "nps").Value);
        Assert.Equal("top3:twist_over90", Assert.Single(byChart[second]).MetricName);
        Assert.DoesNotContain(foreign, byChart.Keys);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-008")]
    public async Task TheShareOfAChartThatIsBracketsIsPiuCentersAndNoOtherBadges()
    {
        var wall = await _seed.SeedChartAsync();
        var twisty = await _seed.SeedChartAsync();
        var repository = BuildRepository();
        await repository.ReplaceChartMetrics(wall, PiuCenterMetrics.Source,
            new[] { Metric(wall, "badge_fraction:bracket", 0.7143m), Metric(wall, "badge_fraction:bracket_run", 0.9m) });
        await repository.ReplaceChartMetrics(twisty, PiuCenterMetrics.Source,
            new[] { Metric(twisty, "badge_fraction:twist_90", 1m) });
        await repository.ReplaceChartMetrics(twisty, OtherSource,
            new[] { Metric(twisty, "badge_fraction:bracket", 1m) });

        Assert.Equal(new Dictionary<Guid, decimal> { [wall] = 0.7143m }, await repository.GetBracketShares());
    }
}
