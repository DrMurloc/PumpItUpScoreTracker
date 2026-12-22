using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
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
    [Trait("Verifies", "GHOST-002")]
    public async Task AScoreOnAGhostIsNeverSuggestedAndStopsNoSuggestion()
    {
        await _seed.AddToMixAsync(_ordinary, MixIds.For(MixEnum.Rise), 20);
        await _seed.AddToMixAsync(_ghost, MixIds.For(MixEnum.Rise), 23, isGhost: true);
        foreach (var chartId in new[] { _ordinary, _ghost })
            await Records().UpdateBestAttempt(MixEnum.Rise, _userId, new RecordedPhoenixScore(chartId,
                PhoenixScore.From(991_500), null, IsBroken: false, RecordedAt));
        await using var services = Services();

        var suggested = (await services.GetRequiredService<IMediator>().Send(new GetRecommendedChartsQuery(
            ChartType: null, LevelOffset: 0, MixEnum.Rise,
            Enum.GetValues<RecommendationCategory>().ToHashSet()))).ToArray();

        Assert.Contains(suggested, s => (string)s.Category == RecommendationCategories.PushPGs);
        Assert.Contains(suggested, s => (string)s.Category == RecommendationCategories.ImproveTop50);
        Assert.All(suggested, s => Assert.Equal(_ordinary, s.ChartId));
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task AMarkedChartIsToDoOnTheMixThatHoldsItUntilPassedThereAndNeverWhereItIsAGhost()
    {
        await _seed.AddToMixAsync(_ghost, MixIds.For(MixEnum.Rise), 23);
        await using var services = Services();
        foreach (var chartId in new[] { _ordinary, _ghost })
            await services.GetRequiredService<IChartListRepository>()
                .SaveChart(_userId, ChartListType.ToDo, chartId, CancellationToken.None);

        async Task<IEnumerable<Guid>> ToDo(MixEnum mix, bool includePassed) =>
            (await services.GetRequiredService<IMediator>().Send(new GetRecommendedChartsQuery(ChartType: null,
                LevelOffset: 0, mix, new HashSet<RecommendationCategory> { RecommendationCategory.ToDo },
                IncludePassed: includePassed))).Select(s => s.ChartId);

        Assert.Empty(await ToDo(MixEnum.Phoenix, includePassed: false));
        Assert.Equal(new[] { _ordinary }, await ToDo(MixEnum.Phoenix, includePassed: true));
        Assert.Equal(new[] { _ghost }, await ToDo(MixEnum.Rise, includePassed: false));
    }

    private ServiceProvider Services()
    {
        var player = new User(_userId, "PlayerOne", true, null, new Uri("https://example.invalid/avatar.png"), null);
        var services = new ServiceCollection();
        services.AddLogging().AddMemoryCache()
            .AddMediatR(o => o.RegisterServicesFromAssemblies(VerticalAssemblies.All()))
            .AddInfrastructure(new AzureBlobConfiguration(),
                new SqlConfiguration { ConnectionString = _fixture.ConnectionString }, new SendGridConfiguration())
            .AddTransient<IScoreProjector, ScoreProjector>()
            .AddSingleton<IDateTimeOffsetAccessor>(new FixedClock(RecordedAt.AddDays(60)))
            .AddSingleton(Mock.Of<ICurrentUserAccessor>(u => u.IsLoggedIn && u.User == player))
            .AddSingleton(Mock.Of<IRandomNumberGenerator>())
            .AddSingleton(Mock.Of<IBus>());
        return services.BuildServiceProvider();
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
