using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ChallengeEntryReaderTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Rotated = new(2026, 12, 21, 5, 0, 13, TimeSpan.Zero);
    private static readonly DateTimeOffset Expired = new(2026, 12, 21, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly LastWeek = new(2026, 12, 14);
    private static readonly DateOnly ThisWeek = new(2026, 12, 21);
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();

    private readonly SqlServerFixture _fixture;
    private readonly EFDailyStepRepository _daily;
    private readonly EFWeeklyTourneyRepository _weekly;
    private readonly EFChallengeEntryReader _reader;

    public ChallengeEntryReaderTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _daily = new EFDailyStepRepository(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        _weekly = new EFWeeklyTourneyRepository(fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()));
        _reader = new EFChallengeEntryReader(fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private Task GivenAFinishedEntry(Guid player, Guid chart, DateTimeOffset rotated, int score = 950_000,
        PhoenixPlate? plate = null, bool isBroken = false, MixEnum mix = MixEnum.Phoenix2)
    {
        return _weekly.WriteHistories(mix, new[]
        {
            new UserTourneyHistory(player, chart, rotated, 1, 20, score, plate, isBroken, true, ChallengeEntrySource.Official)
        }, CancellationToken.None);
    }

    private async Task GivenALiveEntry(Guid player, Guid chart, DateTimeOffset? expires, int score = 950_000,
        PhoenixPlate? plate = null, MixEnum mix = MixEnum.Phoenix2)
    {
        if (expires is { } ends)
            await _weekly.RegisterWeeklyChart(mix, new WeeklyTournamentChart(chart, ends), CancellationToken.None);
        await _weekly.SaveEntry(mix, new WeeklyTournamentEntry(player, chart, score, plate, false, null, 20),
            ChallengeEntrySource.Manual, true, CancellationToken.None);
    }

    private Task GivenAFinishedDay(Guid player, DateTimeOffset day, bool isLimbo = false,
        MixEnum mix = MixEnum.Phoenix2, Guid? chart = null)
    {
        return _daily.WriteHistories(mix, new[]
        {
            new DailyStepPlacing(player, chart ?? Guid.NewGuid(), day, isLimbo, 1, 940_000, PhoenixPlate.FairGame, false, 20,
                ChallengeEntrySource.Tool)
        }, CancellationToken.None);
    }

    private async Task<(Guid, DateOnly, bool)[]> Weeks(params Guid[] players)
    {
        return (await _reader.GetWeeklyEntries(MixEnum.Phoenix2, players, CancellationToken.None))
            .Select(e => (e.ChartId, e.Week, e.IsLive)).OrderBy(e => e.Week).ToArray();
    }

    [Fact]
    public async Task AWeeksChartsAreTheOnesDrawnForItTheOnesEnteredInItAndTheOnesOnTheBoardNow()
    {
        var drawn = Guid.NewGuid();
        var drawnAgainSince = Guid.NewGuid();
        var live = Guid.NewGuid();
        await _weekly.WriteAlreadyPlayedCharts(MixEnum.Phoenix2, new[] { drawn }, CancellationToken.None);
        await _weekly.WriteAlreadyPlayedCharts(MixEnum.Phoenix, new[] { Guid.NewGuid() }, CancellationToken.None);
        await SetDrawnOn(drawn, new DateTimeOffset(2026, 12, 14, 5, 0, 9, TimeSpan.Zero));
        await GivenAFinishedEntry(PlayerOne, drawn, Rotated);
        await GivenAFinishedEntry(PlayerOne, drawnAgainSince, Rotated);
        await GivenAFinishedEntry(PlayerTwo, drawnAgainSince, Rotated);
        await GivenALiveEntry(PlayerOne, live, Expired.AddDays(7));

        var charts = await _reader.GetWeeklyCharts(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(3, charts.Count);
        Assert.Equal(new[]
        {
            new WeeklyBoardChart(LastWeek, drawn), new WeeklyBoardChart(LastWeek, drawnAgainSince),
            new WeeklyBoardChart(ThisWeek, live)
        }.ToHashSet(), charts.ToHashSet());
    }

    private async Task SetDrawnOn(Guid chart, DateTimeOffset at)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.Set<PastTourneyChartsEntity>().Where(c => c.ChartId == chart)
            .ExecuteUpdateAsync(c => c.SetProperty(p => p.PlayedOn, at));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public async Task FinishedAndLiveWeeksAreReadForTheAskedPlayersAlone()
    {
        var finished = Guid.NewGuid();
        var live = Guid.NewGuid();
        await GivenAFinishedEntry(PlayerOne, finished, Rotated, 987_000, PhoenixPlate.UltimateGame);
        await GivenAFinishedEntry(PlayerOne, finished, new DateTimeOffset(2024, 7, 22, 4, 0, 0, TimeSpan.Zero), 700_000,
            isBroken: true);
        await GivenAFinishedEntry(PlayerTwo, finished, Rotated);
        await GivenAFinishedEntry(PlayerOne, finished, Rotated, mix: MixEnum.Phoenix);
        await GivenALiveEntry(PlayerOne, live, Expired.AddDays(7), 912_000);
        await GivenALiveEntry(PlayerOne, live, Expired.AddDays(7), mix: MixEnum.Rise);

        var entries = await _reader.GetWeeklyEntries(MixEnum.Phoenix2, new[] { PlayerOne }, CancellationToken.None);

        Assert.Equal(new[]
        {
            new WeekEntry(PlayerOne, new DateOnly(2024, 7, 15), false, finished, 700_000, null, true),
            new WeekEntry(PlayerOne, LastWeek, false, finished, 987_000, PhoenixPlate.UltimateGame, false),
            new WeekEntry(PlayerOne, ThisWeek, true, live, 912_000, null, false)
        }, entries.OrderBy(e => e.Week));
        Assert.Equal(4, (await Weeks(PlayerOne, PlayerTwo)).Length);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public async Task InTheMiddleOfARotationAnEntryIsReadOnceAndNoneIsMissing()
    {
        var moved = Guid.NewGuid();
        var notYet = Guid.NewGuid();
        await GivenALiveEntry(PlayerOne, moved, Expired);
        await GivenALiveEntry(PlayerOne, notYet, Expired);
        await GivenAFinishedEntry(PlayerOne, moved, Rotated);

        Assert.Equal(new[] { (moved, LastWeek, false), (notYet, LastWeek, true) }.Order(),
            (await Weeks(PlayerOne)).Order());

        await GivenAFinishedEntry(PlayerOne, notYet, Rotated);
        await _weekly.ClearTheBoard(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(new[] { (moved, LastWeek, false), (notYet, LastWeek, false) }.Order(),
            (await Weeks(PlayerOne)).Order());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public async Task AChartDrawnAgainCountsInBothWeeks()
    {
        var chart = Guid.NewGuid();
        await GivenAFinishedEntry(PlayerOne, chart, Rotated);
        await GivenALiveEntry(PlayerOne, chart, Expired.AddDays(7));

        Assert.Equal(new[] { (chart, LastWeek, false), (chart, ThisWeek, true) }, await Weeks(PlayerOne));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-016")]
    public async Task AnEntryLeftOnAChartThatIsntOnTheBoardIsntThisWeeks()
    {
        await GivenALiveEntry(PlayerOne, Guid.NewGuid(), expires: null);

        Assert.Empty(await Weeks(PlayerOne));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-017")]
    public async Task FinishedDaysAndTodayAreReadEachOnceEvenWhileTheBoardTurns()
    {
        var chart = Guid.NewGuid();
        var limbo = new DateTimeOffset(2026, 12, 18, 5, 0, 10, TimeSpan.Zero);
        var today = new DateTimeOffset(2026, 12, 21, 5, 0, 12, 784, TimeSpan.Zero).AddTicks(9114);
        await GivenAFinishedDay(PlayerOne, limbo, isLimbo: true);
        await GivenAFinishedDay(PlayerOne, limbo.AddDays(1), mix: MixEnum.Phoenix);
        await GivenAFinishedDay(PlayerTwo, limbo.AddDays(1));
        await _daily.RegisterDailyChart(MixEnum.Phoenix2, new DailyStepBoard(chart, today, false, today.AddDays(1)),
            CancellationToken.None);
        await _daily.SaveEntry(MixEnum.Phoenix2, new DailyStepEntry(PlayerOne, chart, 940_000, PhoenixPlate.FairGame, false,
            20, ChallengeEntrySource.Tool), CancellationToken.None);

        async Task<(DateOnly, bool IsLive, bool IsLimbo)[]> Days() =>
            (await _reader.GetDailyEntries(MixEnum.Phoenix2, new[] { PlayerOne }, CancellationToken.None))
            .Select(e => (e.Day, e.IsLive, e.IsLimbo)).OrderBy(e => e.Day).ToArray();

        Assert.Equal(new[] { (LastWeek.AddDays(4), false, true), (ThisWeek, true, false) }, await Days());

        await GivenAFinishedDay(PlayerOne, today, chart: chart);
        Assert.Equal(new[] { (LastWeek.AddDays(4), false, true), (ThisWeek, false, false) }, await Days());

        await _daily.ClearBoard(MixEnum.Phoenix2, CancellationToken.None);
        Assert.Equal(new[] { (LastWeek.AddDays(4), false, true), (ThisWeek, false, false) }, await Days());
        var entry = (await _reader.GetDailyEntries(MixEnum.Phoenix2, new[] { PlayerOne }, CancellationToken.None))
            .Single(e => e.Day == ThisWeek);
        Assert.Equal(new DayEntry(PlayerOne, ThisWeek, false, false, chart, 940_000, PhoenixPlate.FairGame, false), entry);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task EveryoneWithAnEntryOnAnyBoardOfTheMixIsListedOnce()
    {
        var typedToday = Guid.NewGuid();
        var playedADay = Guid.NewGuid();
        var elsewhere = Guid.NewGuid();
        var chart = Guid.NewGuid();
        await GivenAFinishedEntry(PlayerOne, Guid.NewGuid(), Rotated);
        await GivenALiveEntry(PlayerOne, chart, Expired.AddDays(7));
        await GivenALiveEntry(PlayerTwo, Guid.NewGuid(), Expired.AddDays(7));
        await GivenAFinishedDay(playedADay, Rotated);
        await _daily.SaveEntry(MixEnum.Phoenix2, new DailyStepEntry(typedToday, chart, 940_000, null, false, 20,
            ChallengeEntrySource.Manual), CancellationToken.None);
        await GivenAFinishedEntry(elsewhere, chart, Rotated, mix: MixEnum.Rise);

        Assert.Equal(new[] { PlayerOne, PlayerTwo, typedToday, playedADay }.Order(),
            (await _reader.GetPlayers(MixEnum.Phoenix2, CancellationToken.None)).Order());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-005")]
    public async Task AMixsFirstBoardsAreItsOldestFinishedOnes()
    {
        var seed = new TestDataSeeder(_fixture.DbContextFactory);
        await seed.EnsureMixAsync(MixIds.For(MixEnum.Phoenix2));
        await seed.EnsureMixAsync(MixIds.For(MixEnum.RiseArcade));
        await GivenAFinishedEntry(PlayerOne, Guid.NewGuid(), new DateTimeOffset(2026, 7, 20, 5, 0, 6, TimeSpan.Zero));
        await GivenAFinishedEntry(PlayerOne, Guid.NewGuid(), Rotated);
        await GivenAFinishedDay(PlayerOne, new DateTimeOffset(2026, 7, 24, 5, 0, 2, TimeSpan.Zero));
        await GivenAFinishedDay(PlayerOne, Rotated);
        await GivenAFinishedDay(PlayerOne, Rotated.AddDays(-300), mix: MixEnum.Phoenix);

        Assert.Equal(new FirstBoards(new DateOnly(2026, 7, 13), new DateOnly(2026, 7, 24)),
            await _reader.GetFirstBoards(MixEnum.Phoenix2, CancellationToken.None));
        Assert.Equal(new FirstBoards(null, null),
            await _reader.GetFirstBoards(MixEnum.RiseArcade, CancellationToken.None));
    }
}
