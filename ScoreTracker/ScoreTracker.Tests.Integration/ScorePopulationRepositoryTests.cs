using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ScoreLedger.Application;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ScorePopulationRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    public ScorePopulationRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFScorePopulationRepository BuildRepository() => new(_cache, _fixture.DbContextFactory);

    private async Task SeedRecord(Guid chartId, int score, bool isBroken = false,
        int? perfects = null, int greats = 0, int goods = 0, int bads = 0, int misses = 0,
        int? maxCombo = null, Guid? mixId = null, short season = 0)
    {
        var userId = await _seed.SeedUserAsync();
        await using var ctx = await _fixture.DbContextFactory.CreateDbContextAsync();
        ctx.Set<PhoenixRecordEntity>().Add(new PhoenixRecordEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ChartId = chartId,
            MixId = mixId ?? TestDataSeeder.PhoenixMixId,
            SeasonId = season,
            RecordedDate = Now,
            Score = score,
            IsBroken = isBroken,
            Perfects = perfects,
            Greats = perfects == null ? null : greats,
            Goods = perfects == null ? null : goods,
            Bads = perfects == null ? null : bads,
            Misses = perfects == null ? null : misses,
            MaxCombo = maxCombo
        });
        await ctx.SaveChangesAsync();
    }

    [Fact]
    public async Task PopulationBandsNonBrokenSinglesAndDoublesBestsByTheMixesLevel()
    {
        var single18 = await _seed.SeedPhoenixChartAsync(18);
        var double20 = await _seed.SeedPhoenixChartAsync(20, "Double");
        var coOp = await _seed.SeedPhoenixChartAsync(3, "CoOp");
        foreach (var score in new[] { 890_000, 910_000, 955_000, 973_000, 984_000, 991_000, 997_000 })
            await SeedRecord(single18, score);
        await SeedRecord(single18, 999_000, isBroken: true);
        await SeedRecord(double20, 940_000);
        await SeedRecord(coOp, 990_000);

        var population = (await BuildRepository().ReadBests(MixEnum.Phoenix, CancellationToken.None)).ByLevel;

        Assert.Equal(2, population.Count);
        var s18 = population.Single(p => p.Level == 18);
        Assert.Equal(7, s18.Total);
        Assert.Equal(1, s18.Below900k);
        Assert.Equal(1, s18.From900k);
        Assert.Equal(1, s18.From950k);
        Assert.Equal(1, s18.From970k);
        Assert.Equal(1, s18.From980k);
        Assert.Equal(1, s18.From990k);
        Assert.Equal(1, s18.From995k);
        var d20 = population.Single(p => p.Level == 20);
        Assert.Equal(1, d20.Total);
        Assert.Equal(1, d20.From900k);
    }

    [Fact]
    public async Task JudgedBestsCarryOnlyJudgementBearingNonBrokenRows()
    {
        var chart = await _seed.SeedPhoenixChartAsync();
        await SeedRecord(chart, 985_000, perfects: 950, greats: 30, goods: 10, bads: 5, misses: 5,
            maxCombo: 400);
        await SeedRecord(chart, 700_000, isBroken: true, perfects: 500, greats: 100, misses: 400);
        await SeedRecord(chart, 960_000);

        var judged = (await BuildRepository().ReadBests(MixEnum.Phoenix, CancellationToken.None)).Judged;

        var best = Assert.Single(judged);
        Assert.Equal(985_000, best.Score);
        Assert.Equal(950, best.Perfects);
        Assert.Equal(5, best.Misses);
        Assert.Equal(400, best.MaxCombo);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-024")]
    public async Task ThePartsAddUpToEveryBestOnceAndTakeNothingFromAnotherMixOrASeason()
    {
        const int charts = 40;
        for (var i = 0; i < charts; i++)
        {
            var chart = await _seed.SeedPhoenixChartAsync(18);
            await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 19);
            await SeedRecord(chart, 960_000 + i, perfects: 900 + i);
            await SeedRecord(chart, 910_000 + i, mixId: TestDataSeeder.Phoenix2MixId);
            await SeedRecord(chart, 999_000, perfects: 1, season: 1);
        }

        var phoenix = await BuildRepository().ReadBests(MixEnum.Phoenix, CancellationToken.None);
        var phoenix2 = await BuildRepository().ReadBests(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(new LevelScorePopulation(18, charts, 0, 0, charts, 0, 0, 0, 0), Assert.Single(phoenix.ByLevel));
        Assert.Equal(Enumerable.Range(0, charts).Select(i => (960_000 + i, 900 + i)),
            phoenix.Judged.Select(j => (j.Score, j.Perfects)).Order());
        Assert.Equal(new LevelScorePopulation(19, charts, 0, charts, 0, 0, 0, 0, 0), Assert.Single(phoenix2.ByLevel));
        Assert.Empty(phoenix2.Judged);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-021")]
    [Trait("Verifies", "PSCALC-024")]
    public async Task BothSectionsShowEachMixesOwnLastFiguresWhileTheBestsThemselvesAreLocked()
    {
        Assert.Equal((null, null), await Ask(MixEnum.Phoenix));
        await Keep(MixEnum.Phoenix, 10);
        await Keep(MixEnum.Phoenix2, 20);
        Assert.Equal(10, (await Ask(MixEnum.Phoenix)).Population!.Single().Total);
        var latest = await Keep(MixEnum.Phoenix2, 30);

        await using var somebodyElse = await _fixture.DbContextFactory.CreateDbContextAsync();
        await using var transaction = await somebodyElse.Database.BeginTransactionAsync();
        await somebodyElse.Database.ExecuteSqlRawAsync(
            "SELECT TOP (1) 1 FROM scores.PhoenixRecord WITH (TABLOCKX, HOLDLOCK);");
        var phoenix = await Ask(MixEnum.Phoenix).WaitAsync(TimeSpan.FromSeconds(10));
        var phoenix2 = await Ask(MixEnum.Phoenix2).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(10, phoenix.Population!.Single().Total);
        Assert.Equal(latest.Population, phoenix2.Population);
        Assert.Equal(latest.Spreads, phoenix2.Spreads);
        Assert.Equal(2, await somebodyElse.Set<CalculatorScoresEntity>().CountAsync());
    }

    [Fact]
    [Trait("Verifies", "PSCALC-016")]
    [Trait("Verifies", "PSCALC-017")]
    [Trait("Verifies", "PSCALC-024")]
    public async Task AMixMeasuredWithNoScoresIsNotAMixNeverMeasured()
    {
        await BuildRepository().Keep(MixEnum.Phoenix2, new CalculatorScores([], []), Now, CancellationToken.None);

        var (population, spreads) = await Ask(MixEnum.Phoenix2);

        Assert.Empty(population!);
        Assert.Empty(spreads!);
    }

    private async Task<CalculatorScores> Keep(MixEnum mix, int bests)
    {
        var scores = new CalculatorScores(new[] { new LevelScorePopulation(18, bests, 0, bests, 0, 0, 0, 0, 0) },
            new[] { new GradeJudgementSpread(PhoenixLetterGrade.SSPlus, bests, 1000.0 / 3, 2.0 / 3, .1, 0, 1e-7, 462.7, 9) });
        await BuildRepository().Keep(mix, scores, Now, CancellationToken.None);
        return scores;
    }

    private async Task<(IReadOnlyList<LevelScorePopulation>? Population, IReadOnlyList<GradeJudgementSpread>? Spreads)>
        Ask(MixEnum mix)
    {
        return (await new GetScorePopulationHandler(BuildRepository())
                .Handle(new GetScorePopulationQuery(mix), CancellationToken.None),
            await new GetJudgementSpreadsHandler(BuildRepository())
                .Handle(new GetJudgementSpreadsQuery(mix), CancellationToken.None));
    }
}
