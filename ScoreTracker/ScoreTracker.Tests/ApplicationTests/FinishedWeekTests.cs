using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Messages;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.WeeklyChallenge.Domain;
using Xunit;
using IAccountPurgeRepository = ScoreTracker.WeeklyChallenge.Domain.IAccountPurgeRepository;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class FinishedWeekTests
{
    private static readonly DateTimeOffset LastWeek = new(2026, 11, 23, 5, 0, 6, TimeSpan.Zero);
    private static readonly DateTimeOffset TheWeekBefore = new(2026, 11, 16, 5, 0, 3, TimeSpan.Zero);
    private static readonly (Guid Me, Guid First, Guid Second, Guid Third) P = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    private static readonly Chart D24 = On(ChartType.Double, 24);
    private static readonly Chart S20 = On(ChartType.Single, 20);
    private static readonly Chart D19 = On(ChartType.Double, 19);
    private static readonly Chart CoOp3 = On(ChartType.CoOp, 3);

    private readonly List<(MixEnum Mix, DateTimeOffset Date, WeeklyTournamentEntry Entry)> _kept = [];
    private readonly Mock<IWeeklyTournamentRepository> _weeks = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IPlayerStatsReader> _stats = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly FinishedWeeks _finished = new(new MemoryCache(new MemoryCacheOptions()));

    private DateTimeOffset _now = LastWeek.AddDays(3);

    public FinishedWeekTests()
    {
        _weeks.Setup(weeks => weeks.GetPastDates(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, CancellationToken _) => _kept.Where(each => each.Mix == mix).Select(each => each.Date).Distinct().Order().ToArray());
        _weeks.Setup(weeks => weeks.GetPastEntries(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, DateTimeOffset date, CancellationToken _) => _kept.Where(each => each.Mix == mix && each.Date == date).Select(each => each.Entry).ToArray());
        _weeks.Setup(weeks => weeks.GetPastEntriesByWeek(It.IsAny<MixEnum>(), It.IsAny<IReadOnlyCollection<DateTimeOffset>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, IReadOnlyCollection<DateTimeOffset> dates, CancellationToken _) => _kept.Where(each => each.Mix == mix && dates.Contains(each.Date)).ToLookup(each => each.Date, each => each.Entry));
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray());
        _charts.Setup(charts => charts.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, DifficultyLevel? _, ChartType? _, IEnumerable<Guid>? ids, CancellationToken _) => new[] { S20, CoOp3, D19, D24 }.Where(chart => ids == null || ids.Contains(chart.Id)).ToArray());
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    [Trait("Verifies", "WEEKPAGE-009")]
    public async Task ItHasTheChartsThatHadAnEntryInTheWeeksOrderAndTheFinishedWeeksNewestFirst()
    {
        Keep(LastWeek, CoOp3, (P.First, 990_000));
        Keep(LastWeek, S20, (P.First, 980_000));
        Keep(LastWeek, D24, (P.Second, 910_000));
        Keep(TheWeekBefore, D19, (P.First, 970_000));

        var week = await OpenAsync();

        Assert.Equal(new[] { D24, S20, CoOp3 }, week.Boards.Select(board => board.Chart));
        Assert.Equal(LastWeek, week.FinishedOn);
        Assert.Equal(new[] { LastWeek, TheWeekBefore }, week.FinishedWeeks);
        Assert.Null(week.EndsAt);
        Assert.Null(week.Daily);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    [Trait("Verifies", "WEEKPAGE-009")]
    public async Task ItsPlacesAreTheOnesTodaysPageShowsAndNothingSaysWhenWhereFromOrWhatTheNextOneTakes()
    {
        Keep(LastWeek, S20, (P.Third, 940_000), (P.First, 990_000), (P.Second, 960_000));
        _kept.Add((MixEnum.Phoenix2, LastWeek, new WeeklyTournamentEntry(P.Me, S20.Id, 960_000, null, true, null, 20)));
        var saga = new WeeklyTournamentSaga(_charts.Object, _weeks.Object, _stats.Object, NullLogger<WeeklyTournamentSaga>.Instance, _users.Object, Mock.Of<IBus>(),
            FakeDateTime.At(LastWeek.AddDays(2)).Object, Mock.Of<IRandomNumberGenerator>(), new MemoryCache(new MemoryCacheOptions()), _finished);
        var today = (await saga.Handle(new GetWeeklyBoardQuery(MixEnum.Phoenix2, LastWeek, P.Me), CancellationToken.None)).Charts.Single();

        var board = (await OpenAsync(P.Me)).Boards.Single();

        Assert.Equal(new[] { (1, P.First), (2, P.Second), (2, P.Me), (4, P.Third) }, board.Rows.Select(row => (row.Place, row.UserId)));
        Assert.Equal(today.TopPlaces.Select(row => (row.Place, row.Entry.UserId)), board.Rows.Take(3).Select(row => (row.Place, row.UserId)));
        Assert.Equal((today.MyRow!.Place, today.EntryCount), (board.Yours!.Place, board.Rows.Count));
        Assert.Equal(new WeekStanding(2), board.Yours);
        Assert.All(board.Rows, row => Assert.Equal((null, false), (row.ScoreSetAt, row.IsImported)));
        Assert.Equal(new[] { P.Me }, board.Rows.Where(row => row.IsBroken).Select(row => row.UserId));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task ItOpensWhereYouCameHighestAndElseOnTheFullestBoard()
    {
        Keep(LastWeek, D24, (P.First, 990_000), (P.Second, 980_000), (P.Me, 970_000));
        Keep(LastWeek, S20, (P.First, 990_000), (P.Me, 980_000));

        Assert.Equal(S20.Id, (await OpenAsync(P.Me)).OpensOn);
        Assert.Equal(D24.Id, (await OpenAsync()).OpensOn);
        Assert.Equal(D24.Id, (await OpenAsync(P.Third)).OpensOn);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-004")]
    public async Task ATieGoesToTheBoardWithMorePlayersAndThenToTheFirstInTheWeeksOrder()
    {
        Keep(LastWeek, D24, (P.First, 990_000));
        Keep(LastWeek, D19, (P.First, 990_000), (P.Me, 980_000));
        Keep(LastWeek, S20, (P.First, 990_000), (P.Me, 980_000), (P.Second, 970_000));
        Keep(LastWeek, CoOp3, (P.First, 990_000), (P.Second, 980_000), (P.Third, 970_000));

        Assert.Equal(S20.Id, (await OpenAsync(P.Me)).OpensOn);
        Assert.Equal(S20.Id, (await OpenAsync()).OpensOn);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    public async Task ADateNoWeekRotatedOnOpensTheCurrentWeek()
    {
        Keep(LastWeek, S20, (P.First, 990_000));
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([new WeeklyTournamentChart(D19.Id, LastWeek.AddDays(7))]);

        var week = await OpenAsync(week: DateOnly.FromDateTime(LastWeek.UtcDateTime).AddDays(1));

        Assert.Null(week.FinishedOn);
        Assert.Equal(new[] { D19 }, week.Boards.Select(board => board.Chart));
        Assert.Equal(new[] { LastWeek }, week.FinishedWeeks);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-009")]
    public async Task TheSecondVisitAsksNothingAndEveryReaderGetsOnlyTheirOwnPlace()
    {
        Keep(LastWeek, S20, (P.First, 990_000), (P.Me, 980_000));
        Keep(LastWeek, D24, (P.Me, 910_000), (P.Second, 900_000), (P.Third, 890_000));
        _now = LastWeek.AddDays(10);
        var mine = await OpenAsync(P.Me);
        Forget();

        var others = await OpenAsync(P.Second);
        var nobodys = await OpenAsync();
        var mineAgain = await OpenAsync(P.Me);

        Assert.Empty(_weeks.Invocations);
        Assert.Empty(_users.Invocations);
        Assert.Empty(_stats.Invocations);
        Assert.Equal(new int?[] { 1, 2 }, mine.Boards.Select(board => board.Yours?.Place));
        Assert.Equal(new int?[] { 2, null }, others.Boards.Select(board => board.Yours?.Place));
        Assert.All(nobodys.Boards, board => Assert.Null(board.Yours));
        Assert.Equal(mine.Boards, mineAgain.Boards);
    }

    [Fact]
    public async Task AnotherWeekAndAnotherMixAreKeptApart()
    {
        Keep(LastWeek, S20, (P.First, 990_000));
        Keep(TheWeekBefore, D19, (P.Second, 980_000));
        _kept.Add((MixEnum.Phoenix, LastWeek, new WeeklyTournamentEntry(P.Third, D24.Id, 970_000, null, false, null, 20)));

        Assert.Equal(new[] { S20, D19, D24 }, new[]
        {
            (await OpenAsync()).Boards.Single().Chart, (await OpenAsync(week: DateOnly.FromDateTime(TheWeekBefore.UtcDateTime))).Boards.Single().Chart,
            (await OpenAsync(mix: MixEnum.Phoenix)).Boards.Single().Chart
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "WEEKLY-023")]
    public async Task OnceTheirEntriesOrAccountAreDeletedAPlayerIsGoneAndWhoWasBehindThemMovesUp(bool isTheAccount)
    {
        Keep(LastWeek, S20, (P.First, 990_000), (P.Second, 980_000), (P.Me, 970_000));
        Keep(TheWeekBefore, D19, (P.First, 990_000));
        Assert.Equal(3, (await OpenAsync(P.Me)).Boards.Single().Yours!.Place);

        await DeleteAsync(P.First, isTheAccount);

        var week = await OpenAsync(P.Me);
        Assert.Equal(new[] { (1, P.Second), (2, P.Me) }, week.Boards.Single().Rows.Select(row => (row.Place, row.UserId)));
        Assert.Equal(2, week.Boards.Single().Yours!.Place);
        Assert.Equal(new[] { LastWeek }, week.FinishedWeeks);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-023")]
    public async Task AVisitThatBeganBeforeADeletionLeavesNothingBehind()
    {
        Keep(LastWeek, S20, (P.First, 990_000), (P.Me, 980_000));
        var (hasRead, mayGoOn) = (new TaskCompletionSource(), new TaskCompletionSource());
        _users.Setup(users => users.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).Returns(async (IEnumerable<Guid> ids, CancellationToken _) =>
        {
            hasRead.TrySetResult();
            await mayGoOn.Task;
            return ids.Select(id => new UserBuilder().WithId(id).Build()).ToArray();
        });
        var underway = OpenAsync(P.Me);
        await hasRead.Task;

        await DeleteAsync(P.First, isTheAccount: true);
        mayGoOn.SetResult();

        Assert.Equal(2, (await underway).Boards.Single().Rows.Count);
        Assert.Equal(new[] { P.Me }, (await OpenAsync(P.Me)).Boards.Single().Rows.Select(row => row.UserId));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-012")]
    public async Task AWeekThatHasJustFinishedIsThereToPickAtOnce()
    {
        Keep(TheWeekBefore, D19, (P.First, 990_000));
        _weeks.Setup(weeks => weeks.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([new WeeklyTournamentChart(S20.Id, LastWeek.AddSeconds(-6))]);
        _weeks.Setup(weeks => weeks.GetEntriesWithSources(MixEnum.Phoenix2, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([(new WeeklyTournamentEntry(P.Second, S20.Id, 980_000, null, false, null, 20), ChallengeEntrySource.Official)]);
        _weeks.Setup(weeks => weeks.WriteHistories(MixEnum.Phoenix2, It.IsAny<IEnumerable<UserTourneyHistory>>(), It.IsAny<CancellationToken>()))
            .Callback((MixEnum mix, IEnumerable<UserTourneyHistory> finished, CancellationToken _) => _kept.AddRange(finished.Select(each =>
                (mix, each.ReceivedOn, new WeeklyTournamentEntry(each.UserId, each.ChartId, each.Score, each.Plate, each.IsBroken, null, 20)))));
        Assert.Equal(new[] { TheWeekBefore }, (await OpenAsync(week: null, isCurrent: true)).FinishedWeeks);
        var saga = new WeeklyTournamentSaga(_charts.Object, _weeks.Object, _stats.Object, NullLogger<WeeklyTournamentSaga>.Instance, _users.Object, Mock.Of<IBus>(),
            FakeDateTime.At(LastWeek).Object, Mock.Of<IRandomNumberGenerator>(), new MemoryCache(new MemoryCacheOptions()), _finished);

        await saga.Consume(Message(new RotateWeeklyChartsCommand(MixEnum.Phoenix2)));

        Assert.Equal(new[] { LastWeek, TheWeekBefore }, (await OpenAsync(week: null, isCurrent: true)).FinishedWeeks);
        Assert.Equal(new[] { P.Second }, (await OpenAsync()).Boards.Single().Rows.Select(row => row.UserId));
    }

    private static Chart On(ChartType type, int level) => new ChartBuilder().WithType(type).WithLevel(level).WithMix(MixEnum.Phoenix2).Build();

    private void Keep(DateTimeOffset date, Chart chart, params (Guid Player, int Score)[] entries)
    {
        _kept.AddRange(entries.Select(entry => (MixEnum.Phoenix2, date, new WeeklyTournamentEntry(entry.Player, chart.Id, entry.Score, PhoenixPlate.SuperbGame, false, null, 20))));
    }

    private void Forget()
    {
        foreach (var mock in new Mock[] { _weeks, _users, _stats }) mock.Invocations.Clear();
    }

    private async Task DeleteAsync(Guid player, bool isTheAccount)
    {
        void Delete() => _kept.RemoveAll(each => each.Entry.UserId == player);
        if (isTheAccount)
        {
            var purge = new Mock<IAccountPurgeRepository>();
            purge.Setup(each => each.DeleteAllForUser(player, It.IsAny<CancellationToken>())).Callback(Delete).Returns(Task.CompletedTask);
            await new AccountPurgeConsumer(purge.Object, _finished).Consume(Message(new AccountPurgeStartedEvent(player)));
            return;
        }

        var deletions = new Mock<IContributionDeletionRepository>();
        deletions.Setup(each => each.Delete(player, ContributionDeletionItems.WeeklyAndDailyStep, It.IsAny<CancellationToken>())).Callback(Delete).Returns(Task.CompletedTask);
        await new ContributionsDeletionConsumer(deletions.Object, Mock.Of<IBus>(), _finished).Consume(Message(new ContributionsDeletionRequestedEvent(player, ContributionDeletionItems.WeeklyAndDailyStep)));
    }

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(each => each.Message).Returns(message);
        return context.Object;
    }

    private Task<WeekView> OpenAsync(Guid? reader = null, DateOnly? week = null, MixEnum mix = MixEnum.Phoenix2, bool isCurrent = false)
    {
        return new GetWeekHandler(_weeks.Object, Mock.Of<IDailyStepRepository>(), _charts.Object, _users.Object, _stats.Object, AudienceBuilder.NobodyKnowsAnybody, Mock.Of<IScoreReader>(), _finished, new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(_now).Object)
            .Handle(new GetWeekQuery(mix, reader, isCurrent ? null : week ?? DateOnly.FromDateTime(LastWeek.UtcDateTime)), CancellationToken.None);
    }
}
