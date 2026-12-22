using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class GhostChartTests : IAsyncLifetime
{
    private static readonly DateTimeOffset RecordedAt = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private Guid _ghost;
    private Guid _ordinary;
    private Guid _userId;

    public GhostChartTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _userId = await _seed.SeedUserAsync();
        _ordinary = await _seed.SeedPhoenixChartAsync(20);
        _ghost = await _seed.SeedGhostChartAsync(20);
        foreach (var chartId in new[] { _ordinary, _ghost })
            await Records().UpdateBestAttempt(MixEnum.Phoenix, _userId, new RecordedPhoenixScore(chartId,
                PhoenixScore.From(1_000_000), PhoenixPlate.PerfectGame, IsBroken: false, RecordedAt));
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private EFChartRepository Charts() => new(new MemoryCache(new MemoryCacheOptions()), _fixture.DbContextFactory);

    private EFPhoenixRecordsRepository Records() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()), Charts(),
            new EFXXChartAttemptRepository(_fixture.DbContextFactory), Mock.Of<IMediator>(),
            Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory));

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public async Task AMixsChartsAreItsOrdinaryOnesUnlessGhostsAreAskedFor()
    {
        var charts = Charts();

        var all = await charts.GetCharts(MixEnum.Phoenix);
        var folder = await charts.GetCharts(MixEnum.Phoenix, level: 20, type: ChartType.Single);
        var withGhosts = await charts.GetChartsWithGhosts(MixEnum.Phoenix, 20, ChartType.Single);

        Assert.Equal(_ordinary, Assert.Single(all).Id);
        Assert.Equal(_ordinary, Assert.Single(folder).Id);
        Assert.Equal(new[] { _ordinary, _ghost }.Order(), withGhosts.Select(c => c.Id).Order());
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public async Task AChartReadByItsIdOrItsSongIsFoundWhetherOrNotItIsAGhost()
    {
        var charts = Charts();

        var byId = Assert.Single(await charts.GetCharts(MixEnum.Phoenix, chartIds: new[] { _ghost }));
        var bySong = Assert.Single(await charts.GetChartsForSong(MixEnum.Phoenix, byId.Song.Name));

        Assert.True(byId.IsGhost);
        Assert.Equal(_ghost, bySong.Id);
        Assert.Equal(_ghost, (await charts.GetChart(MixEnum.Phoenix, _ghost)).Id);
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    public async Task AScoreOnAGhostIsInNoReadThatPlayersOrFoldersAreMeasuredFrom()
    {
        IScoreReader scores = Records();
        var players = new[] { _userId };
        var none = CancellationToken.None;

        Assert.Equal(_ordinary, Assert.Single(await scores.GetBestScores(MixEnum.Phoenix, _userId, none)).ChartId);
        Assert.Equal(_ordinary,
            Assert.Single(await scores.GetScores(MixEnum.Phoenix, ChartType.Single, 20, none)).Record.ChartId);
        Assert.Equal(_ordinary,
            Assert.Single(await scores.GetScores(MixEnum.Phoenix, players, ChartType.Single, 19, 21, none)).ChartId);
        Assert.Equal(_ordinary,
            Assert.Single(await scores.GetPgUsers(MixEnum.Phoenix, ChartType.Single, 20, none)).ChartId);
        Assert.Equal(_ordinary,
            Assert.Single(await scores.GetPlayerScores(MixEnum.Phoenix, players, ChartType.Single, 20, none)).record
                .ChartId);
        Assert.Equal(_ordinary, Assert.Single(await scores.GetPlayerScoresInLevelRange(MixEnum.Phoenix, players,
            ChartType.Single, 19, 21, none)).ChartId);
        Assert.Equal(_ordinary,
            Assert.Single(await scores.GetVerifiedBests(MixEnum.Phoenix, players, none)).Record.ChartId);
        Assert.Equal(_ordinary,
            Assert.Single(await scores.GetChartScoreAggregates(MixEnum.Phoenix, none)).ChartId);
        Assert.Equal(1, await scores.GetClearCount(MixEnum.Phoenix, _userId, ChartType.Single, 20, none));
        Assert.Equal(1, Assert.Single(await new EFScorePopulationRepository(_fixture.DbContextFactory)
            .GetPopulationByLevel(MixEnum.Phoenix, none)).Total);
    }

    [Fact]
    [Trait("Verifies", "GHOST-004")]
    public async Task AScoreOnAGhostIsKeptAndListedOnItsChart()
    {
        IScoreReader scores = Records();
        var none = CancellationToken.None;

        var kept = await scores.GetBestScoresWithGhosts(MixEnum.Phoenix, _userId, none);
        var onChart = Assert.Single(await scores.GetChartScores(MixEnum.Phoenix, _ghost, none));
        var amongPlayers = Assert.Single(await scores.GetPlayerScores(MixEnum.Phoenix, new[] { _userId },
            new[] { _ghost }, none));
        var leaderboard = Assert.Single(await scores.GetPhoenixScores(MixEnum.Phoenix, new[] { _userId }, _ghost, none));

        Assert.Equal(new[] { _ordinary, _ghost }.Order(), kept.Select(s => s.ChartId).Order());
        Assert.Equal(_userId, onChart.UserId);
        Assert.Equal(_ghost, amongPlayers.ChartId);
        Assert.Equal(1_000_000, (int)leaderboard.Score);
    }
}
