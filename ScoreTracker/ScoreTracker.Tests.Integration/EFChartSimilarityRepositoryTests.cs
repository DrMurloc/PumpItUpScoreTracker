using Microsoft.EntityFrameworkCore;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.ChartIntelligence.Infrastructure;
using ScoreTracker.ChartIntelligence.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFChartSimilarityRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;

    public EFChartSimilarityRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static readonly DateTimeOffset ComputedAt = new(2026, 7, 14, 12, 0, 0, TimeSpan.Zero);

    private static readonly SharedBadgeCoverage[] NoBadges = Array.Empty<SharedBadgeCoverage>();

    private EFChartSimilarityRepository BuildRepository() => new(_fixture.DbContextFactory);

    private static Task Replace(EFChartSimilarityRepository repository, MixEnum mix, Guid chart, DateTimeOffset at,
        params ChartSimilarityEdge[] edges)
    {
        return repository.ReplaceEdges(mix,
            new Dictionary<Guid, IReadOnlyList<ChartSimilarityEdge>> { [chart] = edges }, at, CancellationToken.None);
    }

    private async Task<(Guid ChartId, Guid SimilarChartId, DateTimeOffset ComputedAt)[]> Stored()
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<ChartSimilarityEntity>().ToArrayAsync())
            .Select(e => (e.ChartId, e.SimilarChartId, e.ComputedAt)).Order().ToArray();
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-017")]
    public async Task ReplaceEdgesAndGetEdgesRoundTripPreservesTheSignalBreakdown()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var chart = await seeder.SeedChartAsync();
        var neighbor = await seeder.SeedChartAsync();

        var edge = new ChartSimilarityEdge(neighbor, 0.87, SkillScore: 0.91, IntensityScore: 0.75,
            SharedBadges: new[]
            {
                new SharedBadgeCoverage("bracket", 0.5),
                new SharedBadgeCoverage("anchor_run", 0.25)
            });
        await Replace(BuildRepository(), MixEnum.Phoenix, chart, ComputedAt, edge);

        var edges = await BuildRepository().GetEdges(MixEnum.Phoenix, chart, CancellationToken.None);

        var stored = Assert.Single(edges);
        Assert.Equal(neighbor, stored.SimilarChartId);
        Assert.Equal(0.87, stored.Score);
        Assert.Equal(0.91, stored.SkillScore);
        Assert.Equal(0.75, stored.IntensityScore);
        Assert.Equal(new[] { "bracket", "anchor_run" }, stored.SharedBadges.Select(b => b.Badge).ToArray());
        Assert.Equal(0.5, stored.SharedBadges[0].Coverage);
        Assert.Equal(0.25, stored.SharedBadges[1].Coverage);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public async Task ReplaceEdgesIsWholesalePerChart()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var chart = await seeder.SeedChartAsync();
        var oldNeighbor = await seeder.SeedChartAsync();
        var newNeighbor = await seeder.SeedChartAsync();
        var writer = BuildRepository();
        await Replace(writer, MixEnum.Phoenix, chart, ComputedAt,
            new ChartSimilarityEdge(oldNeighbor, 0.9, 0.9, 0.9, NoBadges));

        await Replace(writer, MixEnum.Phoenix, chart, ComputedAt.AddDays(1),
            new ChartSimilarityEdge(newNeighbor, 0.7, 0.7, 0.7, NoBadges));

        var edges = await BuildRepository().GetEdges(MixEnum.Phoenix, chart, CancellationToken.None);
        var stored = Assert.Single(edges);
        Assert.Equal(newNeighbor, stored.SimilarChartId);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public async Task ARunWritesOnlyTheNeighborsThatChanged()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var (chart, same, rescored) = (await seeder.SeedChartAsync(), await seeder.SeedChartAsync(), await seeder.SeedChartAsync());
        var (rebadged, gone, joined) = (await seeder.SeedChartAsync(), await seeder.SeedChartAsync(), await seeder.SeedChartAsync());
        ChartSimilarityEdge Edge(Guid neighbor, double score, double coverage) => new(neighbor, score, 1 / 3d, 2 / 7d,
            new[] { new SharedBadgeCoverage("bracket", coverage) });
        var (first, second, third) = (ComputedAt, ComputedAt.AddDays(1), ComputedAt.AddDays(2));
        var writes = 0;
        var watch = new SqlWatch { AfterChange = _ => Task.FromResult(writes++) };
        var repository = new EFChartSimilarityRepository(watch.On(_fixture));

        await Replace(repository, MixEnum.Phoenix, chart, first,
            Edge(same, 0.9, 1 / 9d), Edge(rescored, 0.8, 0.5), Edge(rebadged, 0.7, 0.5), Edge(gone, 0.6, 0.5));
        Assert.NotEqual(0, writes);
        writes = 0;
        await Replace(repository, MixEnum.Phoenix, chart, second,
            Edge(same, 0.9, 1 / 9d), Edge(rescored, 0.8, 0.5), Edge(rebadged, 0.7, 0.5), Edge(gone, 0.6, 0.5));
        Assert.Equal(0, writes);
        await Replace(repository, MixEnum.Phoenix, chart, third,
            Edge(same, 0.9, 1 / 9d), Edge(rescored, 0.8 + 1e-15, 0.5), Edge(rebadged, 0.7, 0.4), Edge(joined, 0.6, 0.5));

        Assert.Equal(new[] { (chart, same, first), (chart, rescored, third), (chart, rebadged, third), (chart, joined, third) }.Order(),
            await Stored());
        var edges = (await repository.GetEdges(MixEnum.Phoenix, chart, CancellationToken.None)).ToDictionary(e => e.SimilarChartId);
        Assert.Equal((0.8 + 1e-15, 0.4), (edges[rescored].Score, Assert.Single(edges[rebadged].SharedBadges).Coverage));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public async Task EveryChartOfABigFolderIsReplacedAndOneWithNoneIsLeftWithNone()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var charts = new List<Guid>();
        while (charts.Count < 201) charts.Add(await seeder.SeedChartAsync());
        IReadOnlyDictionary<Guid, IReadOnlyList<ChartSimilarityEdge>> EachWithTheOne(int further) => charts
            .Select((chart, i) => (chart, neighbor: charts[(i + further) % charts.Count]))
            .ToDictionary(c => c.chart, c => (IReadOnlyList<ChartSimilarityEdge>)new[]
                { new ChartSimilarityEdge(c.neighbor, 0.9, 0.9, 0.9, NoBadges) });
        var next = EachWithTheOne(2).ToDictionary(kv => kv.Key, kv => kv.Value);
        next[charts[0]] = next[charts[200]] = Array.Empty<ChartSimilarityEdge>();

        await BuildRepository().ReplaceEdges(MixEnum.Phoenix, EachWithTheOne(1), ComputedAt, CancellationToken.None);
        await BuildRepository().ReplaceEdges(MixEnum.Phoenix, next, ComputedAt.AddDays(1), CancellationToken.None);

        Assert.Equal(next.SelectMany(kv => kv.Value.Select(e => (kv.Key, e.SimilarChartId, ComputedAt.AddDays(1)))).Order(),
            await Stored());
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-017")]
    public async Task GetEdgesReturnsBestMatchFirstAndOnlyTheRequestedMix()
    {
        var seeder = new TestDataSeeder(_fixture.DbContextFactory);
        var chart = await seeder.SeedChartAsync();
        var closest = await seeder.SeedChartAsync();
        var farther = await seeder.SeedChartAsync();
        var phoenix2Neighbor = await seeder.SeedChartAsync();
        var writer = BuildRepository();
        await Replace(writer, MixEnum.Phoenix, chart, ComputedAt,
            new ChartSimilarityEdge(farther, 0.6, 0.6, 0.6, NoBadges),
            new ChartSimilarityEdge(closest, 0.92, 0.92, 0.92, NoBadges));
        await Replace(writer, MixEnum.Phoenix2, chart, ComputedAt,
            new ChartSimilarityEdge(phoenix2Neighbor, 0.5, 0.5, 0.5, NoBadges));

        var phoenix = await BuildRepository().GetEdges(MixEnum.Phoenix, chart, CancellationToken.None);
        var phoenix2 = await BuildRepository().GetEdges(MixEnum.Phoenix2, chart, CancellationToken.None);

        Assert.Equal(new[] { closest, farther }, phoenix.Select(e => e.SimilarChartId).ToArray());
        Assert.Equal(new[] { phoenix2Neighbor }, phoenix2.Select(e => e.SimilarChartId).ToArray());
    }
}
