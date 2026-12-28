using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Data.Repositories;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class BestsFromBeforeTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset WeekEnd = new(2026, 11, 30, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset InOctober = new(2026, 10, 12, 18, 30, 0, TimeSpan.Zero);

    private readonly TestDataSeeder _seed = new(fixture.DbContextFactory);
    private readonly Dictionary<string, Guid> _players = [];

    private Guid _chart;

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    [Trait("Verifies", "VISIBLE-002")]
    public async Task OfTheRowsAsTheyAreOnlyThePassesFromBeforeOfPeopleYouMaySeeStandUnderTheBoardAndAllOfThemAreCounted()
    {
        _chart = await _seed.SeedPhoenixChartAsync(20);
        foreach (var (name, country, isPublic) in new[] { ("me", "Peru", false), ("rival", null, false), ("countryman", "Peru", true), ("hidden", "Peru", false), ("broken", "Peru", true), ("recent", "Peru", true), ("stranger", "Chile", true) })
        {
            _players[name] = await _seed.SeedUserAsync(isPublic: isPublic);
            await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
            await database.User.Where(user => user.Id == _players[name]).ExecuteUpdateAsync(user => user.SetProperty(each => each.CountryName, country));
        }

        await PassedAsync("me", 930_000);
        await PassedAsync("rival", 940_000);
        await PassedAsync("countryman", 951_204);
        await PassedAsync("hidden", 990_000);
        await PassedAsync("broken", 980_000, isBroken: true);
        await PassedAsync("recent", 970_000, WeekEnd.AddDays(-7));
        await PassedAsync("stranger", 995_000);

        var week = await WeekAsync();

        var board = Assert.Single(week.Boards);
        Assert.Equal(new[] { (_players["countryman"], 951_204, InOctober), (_players["rival"], 940_000, InOctober), (_players["me"], 930_000, InOctober) }, board.Before.Select(best => (best.Player.Id, (int)best.Score, best.SetAt)));
        Assert.Equal(new BestStanding(930_000, 1, true), board.YourBest);
        Assert.Equal(new[] { WeekCrowd.Rivals, WeekCrowd.Country, WeekCrowd.Known }, week.Groups.Select(group => group.Crowd));
        Assert.All(week.Groups, group => Assert.DoesNotContain(group.Boards[0].Before, best => best.Player.Id == _players["hidden"]));

        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync()) await database.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM [scores].[PhoenixRecord] WHERE [UserId] IN ({_players["me"]}, {_players["rival"]}, {_players["countryman"]})");
        var without = Assert.Single((await WeekAsync()).Boards);
        Assert.Equal((0, 4, null), (without.Before.Count, without.PlayersBefore, without.YourBest));
    }

    private async Task PassedAsync(string player, int score, DateTimeOffset? on = null, bool isBroken = false)
    {
        await Scores().UpdateBestAttempt(MixEnum.Phoenix, _players[player], new RecordedPhoenixScore(_chart, PhoenixScore.From(score), isBroken ? null : PhoenixPlate.FairGame, isBroken, on ?? InOctober));
    }

    private EFPhoenixRecordsRepository Scores() => new(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()), Mock.Of<IChartRepository>(), new EFXXChartAttemptRepository(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())),
        Mock.Of<IMediator>(), Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(fixture.DbContextFactory));

    private async Task<WeekView> WeekAsync()
    {
        var weeks = new EFWeeklyTourneyRepository(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        if (!(await weeks.GetWeeklyCharts(MixEnum.Phoenix, CancellationToken.None)).Any()) await weeks.RegisterWeeklyChart(MixEnum.Phoenix, new WeeklyTournamentChart(_chart, WeekEnd), CancellationToken.None);
        var chart = new Chart(_chart, MixEnum.Phoenix, new Song("Conflict", SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromMinutes(2), "Artist", null), ChartType.Single, 20, MixEnum.Phoenix, null, null);
        var charts = new Mock<IChartRepository>();
        charts.Setup(each => each.GetCharts(MixEnum.Phoenix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([chart]);
        var visibility = new Mock<IPlayerVisibilityReader>();
        visibility.Setup(each => each.GetAudience(_players["me"], It.IsAny<CancellationToken>())).ReturnsAsync(new PlayerAudience(_players["me"], new Dictionary<Guid, IReadOnlyList<Name>>(), new HashSet<Guid> { _players["rival"] }));
        var cache = new MemoryCache(new MemoryCacheOptions());
        return await new GetWeekHandler(weeks, Mock.Of<IDailyStepRepository>(), charts.Object, new EFUserRepository(fixture.DbContextFactory, cache), Mock.Of<IPlayerStatsReader>(), visibility.Object, Scores(), new FinishedWeeks(cache), cache, Mock.Of<IDateTimeOffsetAccessor>(clock => clock.Now == WeekEnd.AddDays(-3)))
            .Handle(new GetWeekQuery(MixEnum.Phoenix, _players["me"], Country: "Peru"), CancellationToken.None);
    }
}
