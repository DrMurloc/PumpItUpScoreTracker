using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RebuildRecapsTests
{
    private static readonly DateTimeOffset December = new(2026, 12, 14, 11, 45, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Closed = new(2027, 2, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Played = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();

    private readonly Mock<IDateTimeOffsetAccessor> _clock = FakeDateTime.At(December);
    private readonly Mock<IStoredScoreReader> _scores = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IRecapRepository> _recaps = new();
    private readonly Mock<IAccountPurgeRepository> _purge = new();
    private readonly List<ScoreJournalEntry> _plays = new();
    private readonly List<KeptRecord> _records = new();
    private readonly Dictionary<Guid, (DateTimeOffset At, Recap Recap)> _saved = new();
    private readonly RecapGate _gate = new();
    private readonly PurgedAccounts _purged = new();
    private readonly HashSet<Guid> _removed = new();
    private readonly Dictionary<Guid, Name?> _countries = new();
    private readonly Mock<ITitleRepository> _titles = new();
    private readonly List<TitleAchievedRecord> _titlesHeld = new();
    private readonly Mock<IChartSkillReader> _skills = new();
    private readonly Mock<IPlayerHistoryRepository> _ratingHistory = new();
    private readonly RecapSaga _saga;

    private Chart _chart = new ChartBuilder().WithLevel(21).Build();
    private decimal _brackets;
    private RecapShared? _shared;

    public RebuildRecapsTests()
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[] { _chart });
        _scores.Setup(s => s.GetPlays(RecapEditions.Year2026.Mixes, RecapEditions.Year2026.From,
                RecapEditions.Year2026.Until, null, It.IsAny<CancellationToken>()))
            .Returns(() => Streamed(_plays));
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>()))
            .Returns(() => Streamed(_records));
        _scores.Setup(s => s.GetPassesBefore(MixEnum.Phoenix, RecapEditions.Year2026.From, null,
                It.IsAny<CancellationToken>()))
            .Returns(Streamed(Array.Empty<EarlierPass>()));
        _scores.Setup(s => s.GetLastDatedPlaysBefore(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(), null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreJournalEntry>());
        _scores.Setup(s => s.GetOfficialImports(It.IsAny<MixEnum>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OfficialImportRun>());
        _recaps.Setup(r => r.Save("2026", It.IsAny<DateTimeOffset>(), It.IsAny<IReadOnlyCollection<Recap>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, DateTimeOffset, IReadOnlyCollection<Recap>, CancellationToken>((_, at, recaps, _) =>
            {
                foreach (var recap in recaps) _saved[recap.UserId] = (at, recap);
            })
            .Returns(Task.CompletedTask);
        _recaps.Setup(r => r.SaveShared("2026", December, It.IsAny<RecapShared>(), It.IsAny<CancellationToken>()))
            .Callback<string, DateTimeOffset, RecapShared, CancellationToken>((_, _, shared, _) => _shared = shared)
            .Returns(Task.CompletedTask);

        _recaps.Setup(r => r.GetSummaries("2026", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _saved.ToDictionary(saved => saved.Key, saved => saved.Value.Recap.Summary));

        _saga = new RecapSaga(Reader(), new RecapMaker(NullLogger<RecapMaker>.Instance), _recaps.Object, _gate,
            _clock.Object, NullLogger<RecapSaga>.Instance);
        GivenAPass(PlayerOne);
        GivenAPass(PlayerTwo);
    }

    private EverybodyReader Reader()
    {
        var boards = new Mock<IOfficialPlacementReader>();
        boards.Setup(b => b.GetAccountPlacements(It.IsAny<MixEnum>(), RecapEditions.Year2026.From,
                RecapEditions.Year2026.Until, 100, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPlacement>());
        boards.Setup(b => b.GetAccountsOnChartBoards(MixEnum.Phoenix2, RecapEditions.Year2026.From,
            RecapEditions.Year2026.Until, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<AccountOnBoard>());
        boards.Setup(b => b.GetAveragePopularity(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        var challenges = new Mock<IChallengeEntryReader>();
        challenges.Setup(c => c.GetDailyEntries(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<DayEntry>());
        challenges.Setup(c => c.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyBoardChart>());
        var communities = new Mock<ICommunityReader>();
        communities.Setup(c => c.GetPlayerMadeCommunities(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerMadeCommunity>());
        var hardmode = new Mock<IHardmodeChartReader>();
        hardmode.Setup(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        var ratings = new Mock<IPlayerStatsReader>();
        ratings.Setup(r => r.GetEveryonesStats(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<(PlayerStatsRecord, HardmodeTotals)>());
        _ratingHistory.Setup(r => r.GetFirstSeen(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, DateTimeOffset>());
        _ratingHistory.Setup(r => r.GetHistory(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerRatingRecord>());
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Where(id => !_removed.Contains(id))
                .Select(id => new UserBuilder().WithId(id).Build() with { Country = _countries.GetValueOrDefault(id) })
                .ToArray());
        users.Setup(u => u.GetUiSetting(It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(() => _titlesHeld);
        _skills.Setup(s => s.GetBracketShares(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<Guid, decimal> { [_chart.Id] = _brackets });
        return new EverybodyReader(_scores.Object, _charts.Object, boards.Object, challenges.Object,
            communities.Object, hardmode.Object, ratings.Object, _ratingHistory.Object, _titles.Object, _skills.Object,
            users.Object, _purged);
    }

    private static async IAsyncEnumerable<T> Streamed<T>(IEnumerable<T> rows, Task? isReady = null)
    {
        await (isReady ?? Task.CompletedTask);
        foreach (var row in rows.ToArray()) yield return row;
    }

    private void GivenAPass(Guid userId, Guid? chartId = null)
    {
        _plays.Add(new PlayBuilder().By(userId).On(chartId ?? _chart.Id).At(Played.AddMinutes(4 * _plays.Count)));
    }

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    private Task WorkEverybodyOut()
    {
        return _saga.Consume(Message(new RebuildRecapsCommand()));
    }

    private Task Delete(bool bestScores = true, bool playHistory = false, MixEnum mix = MixEnum.Phoenix2)
    {
        return _saga.Consume(Message(new PlayerScoreDataDeletedEvent(PlayerOne, mix, bestScores, playHistory, true,
            true, true)));
    }

    private Task Purge(Guid userId)
    {
        return new AccountPurgeConsumer(_purge.Object, _gate, _purged).Consume(
            Message(new AccountPurgeStartedEvent(userId)));
    }

    private void VerifyDeleted(Times times)
    {
        _recaps.Verify(r => r.Delete("2026", PlayerOne, It.IsAny<CancellationToken>()), times);
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task EverybodyWhoShouldHaveARecapIsWorkedOutAndNobodyElseKeepsOne()
    {
        var neverPassed = Guid.NewGuid();
        _plays.Add(new PlayBuilder().By(neverPassed).On(_chart).At(Played).Broken());

        await WorkEverybodyOut();

        Assert.Equal(new[] { PlayerOne, PlayerTwo }.ToHashSet(), _saved.Keys.ToHashSet());
        _recaps.Verify(r => r.DeleteAllBut("2026", December,
            It.Is<IReadOnlySet<Guid>>(p => p.SetEquals(new[] { PlayerOne, PlayerTwo })),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(2, _shared!.Players);
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task ACorrectedLevelShowsFromTheNextRun()
    {
        await WorkEverybodyOut();
        Assert.Equal(21, HardestPassOf(PlayerOne).Level);

        _chart = _chart with { Level = 22 };
        await WorkEverybodyOut();

        Assert.Equal(22, HardestPassOf(PlayerOne).Level);
    }

    private HardestPass HardestPassOf(Guid player)
    {
        return Assert.Single(_saved[player].Recap.Deck.Facts).HardestPass!;
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public void TheDailyRunIsAtAQuarterToNoonAfterThePurgesAndIsParkedWithTheOthers()
    {
        var host = SourceTree.ReadAllText("ScoreTracker/ScoreTracker/Program.cs");
        var jobs = host[host.IndexOf("var recurringJobs =", StringComparison.Ordinal)..];
        var listed = jobs[..jobs.IndexOf("};", StringComparison.Ordinal)];

        Assert.Matches(@"\(""rebuild-recaps"",\s+r => r\.PublishRebuildRecaps\(\),\s+""45 11 \* \* \*""\)", listed);
        Assert.Matches(@"\(""process-account-purges"",\s+r => r\.PublishProcessAccountPurges\(\),\s+""30 11 \* \* \*""\)",
            listed);
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    public async Task ASecondRunWaitsUntilTheFirstIsDone()
    {
        var reading = new TaskCompletionSource();
        var runsReading = 0;
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>())).Returns(() =>
        {
            Interlocked.Increment(ref runsReading);
            return Streamed(_records, reading.Task);
        });

        var first = WorkEverybodyOut();
        var second = WorkEverybodyOut();

        Assert.Equal(1, runsReading);
        reading.SetResult();
        await Task.WhenAll(first, second);
        Assert.Equal(2, runsReading);
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    public async Task ARecapIsAsOldAsTheScoresItWasWorkedOutFrom()
    {
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>())).Returns(() =>
        {
            _clock.SetupGet(c => c.Now).Returns(December.AddSeconds(40));
            return Streamed(_records);
        });

        await WorkEverybodyOut();

        Assert.Equal(December, _saved[PlayerOne].At);
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    public async Task ARecapThatCantBeWorkedOutStaysAndEverybodyElsesGoesOn()
    {
        var broken = new ChartBuilder().Build() with { Song = null! };
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
            It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { _chart, broken });
        _plays.Add(new PlayBuilder().By(PlayerOne).Playing(MixEnum.Phoenix).On(broken).At(Played));

        await WorkEverybodyOut();

        VerifyOnlyPlayerTwoIsWorkedOutAndPlayerOneKeepsTheirs();
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    public async Task BadgesThatCantBeMeasuredStopNobodyElses()
    {
        _countries[PlayerOne] = default(Name);

        await WorkEverybodyOut();

        VerifyOnlyPlayerTwoIsWorkedOutAndPlayerOneKeepsTheirs();
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    public async Task AchievementsThatCantBeWorkedOutStopNobodyElses()
    {
        _records.Add(new KeptRecord(PlayerOne, MixEnum.Phoenix2, _chart.Id, 1_000_001, null, false, Played));

        await WorkEverybodyOut();

        VerifyOnlyPlayerTwoIsWorkedOutAndPlayerOneKeepsTheirs();
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    [Trait("Verifies", "Y26TYPE-008")]
    [Trait("Verifies", "Y26TYPE-018")]
    public async Task ATypeAndAKindOfYearThatStillHoldStayUntilTheRulesChange()
    {
        for (var i = 0; i < 50; i++)
        {
            var play = new PlayBuilder().By(PlayerOne).On(_chart).At(Played.AddDays(7 + i / 40).AddMinutes(4 * i));
            _plays.Add(i < 8 ? play.Broken() : play);
        }

        await WorkEverybodyOut();
        var chosen = _saved[PlayerOne].Recap.Summary;
        Assert.Equal((PlayerType2026.Specialist, Badge2026.WhatsTheOtherPadFor, KindOfYear2026.TheGrudgeMatch),
            (chosen.Type, chosen.BehindTheType, chosen.Year));

        var before = chosen with { Type = PlayerType2026.Collector, Year = KindOfYear2026.TheMarathon };
        Assert.Equal(before, await SummaryAfterAnotherRun(before));
        Assert.Equal(chosen, await SummaryAfterAnotherRun(before with { Rules = chosen.Rules - 1 }));
        Assert.Equal(chosen, await SummaryAfterAnotherRun(before with
            { BehindTheType = Badge2026.MainDancer, Year = KindOfYear2026.TheComeback }));
    }

    private async Task<RecapSummary> SummaryAfterAnotherRun(RecapSummary before)
    {
        var (at, recap) = _saved[PlayerOne];
        _saved[PlayerOne] = (at, recap with { Summary = before });
        await WorkEverybodyOut();
        var after = _saved[PlayerOne].Recap.Summary;
        return after with { Badges = before.Badges, Achievements = before.Achievements };
    }

    private void VerifyOnlyPlayerTwoIsWorkedOutAndPlayerOneKeepsTheirs()
    {
        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
        _recaps.Verify(r => r.DeleteAllBut("2026", December,
            It.Is<IReadOnlySet<Guid>>(p => p.Contains(PlayerOne) && p.Contains(PlayerTwo)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    public async Task RecapsThatCantBeSavedStopNobodyElses()
    {
        for (var i = 0; i < 100; i++) GivenAPass(Guid.NewGuid());
        var calls = 0;
        _recaps.Setup(r => r.Save("2026", It.IsAny<DateTimeOffset>(), It.IsAny<IReadOnlyCollection<Recap>>(),
                It.IsAny<CancellationToken>()))
            .Returns(() => ++calls == 1 ? Task.FromException(new TimeoutException()) : Task.CompletedTask);

        await WorkEverybodyOut();

        Assert.Equal(5, calls);
        _recaps.Verify(r => r.SaveShared("2026", December, It.IsAny<RecapShared>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private async Task<IReadOnlyList<(LogLevel Level, string Said)>> WhatARunLogs()
    {
        var log = new Mock<ILogger<RecapSaga>>();
        await new RecapSaga(Reader(), new RecapMaker(NullLogger<RecapMaker>.Instance), _recaps.Object, _gate,
            _clock.Object, log.Object).Consume(Message(new RebuildRecapsCommand()));
        return log.Invocations.Where(call => call.Method.Name == nameof(ILogger.Log))
            .Select(call => ((LogLevel)call.Arguments[0], call.Arguments[2].ToString()!)).ToArray();
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task ARunSaysThatItStartedAndThenHowManyItWorkedOutInWhatTime()
    {
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>())).Returns(() =>
        {
            _clock.SetupGet(c => c.Now).Returns(December.AddMinutes(12));
            return Streamed(_records);
        });

        Assert.Equal(new[]
        {
            (LogLevel.Information, "Working out the 2026 recaps started"),
            (LogLevel.Information, "Worked out the 2026 recaps of 2 of 2 players in 00:12:00")
        }, await WhatARunLogs());
    }

    [Fact]
    [Trait("Verifies", "DECK-005")]
    public async Task ARunThatFailsLeavesEveryRecapAsItWasAndTheNextOneStartsFromTheBeginning()
    {
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>()))
            .Returns(() => Streamed(_records, Task.FromException(new TimeoutException())));

        Assert.Equal((LogLevel.Error, "Working out the 2026 recaps failed"), (await WhatARunLogs()).Last());

        _recaps.Verify(r => r.Save(It.IsAny<string>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<IReadOnlyCollection<Recap>>(), It.IsAny<CancellationToken>()), Times.Never);
        _recaps.Verify(r => r.DeleteAllBut(It.IsAny<string>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<IReadOnlySet<Guid>>(), It.IsAny<CancellationToken>()), Times.Never);
        _recaps.Verify(r => r.SaveShared(It.IsAny<string>(), It.IsAny<DateTimeOffset>(), It.IsAny<RecapShared>(),
            It.IsAny<CancellationToken>()), Times.Never);

        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>())).Returns(() => Streamed(_records));
        await WorkEverybodyOut();
        Assert.Equal(new[] { PlayerOne, PlayerTwo }.ToHashSet(), _saved.Keys.ToHashSet());
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task FromNoonOnTheFirstOfFebruaryARunChangesNothing()
    {
        _clock.SetupGet(c => c.Now).Returns(Closed);

        await WorkEverybodyOut();

        _recaps.VerifyNoOtherCalls();
        _scores.VerifyNoOtherCalls();
    }

    [Theory]
    [Trait("Verifies", "DECK-008")]
    [Trait("Verifies", "DECK-009")]
    [InlineData(true, false, MixEnum.Phoenix2)]
    [InlineData(false, true, MixEnum.Phoenix)]
    [InlineData(true, true, MixEnum.Rise)]
    public async Task OnceItsFinalADeletionOfScoresOrPlaysTakesTheWholeRecap(bool bestScores, bool playHistory,
        MixEnum mix)
    {
        _clock.SetupGet(c => c.Now).Returns(Closed.AddDays(40));

        await Delete(bestScores, playHistory, mix);

        VerifyDeleted(Times.Once());
    }

    [Theory]
    [Trait("Verifies", "DECK-009")]
    [InlineData(false, MixEnum.Phoenix2)]
    [InlineData(true, MixEnum.XX)]
    public async Task ADeletionOfSomethingElseOrOnAnotherMixLeavesAFinalRecapAlone(bool bestScores, MixEnum mix)
    {
        _clock.SetupGet(c => c.Now).Returns(Closed);

        await Delete(bestScores, false, mix);

        VerifyDeleted(Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task BeforeItsFinalADeletionWaitsForTheNextRunWhichTakesWhatIsLeft()
    {
        await WorkEverybodyOut();

        await Delete();
        VerifyDeleted(Times.Never());

        _plays.RemoveAll(p => p.UserId == PlayerOne);
        await WorkEverybodyOut();
        _recaps.Verify(r => r.DeleteAllBut("2026", December, It.Is<IReadOnlySet<Guid>>(p => !p.Contains(PlayerOne)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task APurgeWaitsForARunSoTheRunCantBringTheRecapBack()
    {
        var run = await _gate.Enter(CancellationToken.None);

        var purging = Purge(PlayerOne);
        _purge.Verify(p => p.DeleteAllForUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Never);

        run.Dispose();
        await purging;
        _purge.Verify(p => p.DeleteAllForUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "PURGE-010")]
    public async Task APurgedAccountGetsNoNewRecapWhileItsScoresAreStillBeingDeleted()
    {
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(990_000).At(Played.AddDays(8)));
        await Purge(PlayerOne);

        await WorkEverybodyOut();

        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
        Assert.Null(Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf);
        _recaps.Verify(r => r.DeleteAllBut("2026", December,
            It.Is<IReadOnlySet<Guid>>(p => !p.Contains(PlayerOne)), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task ScoresARemovedAccountLeftBehindMakeNoRecapAndCountInNobodyElses()
    {
        var removed = Guid.NewGuid();
        _removed.Add(removed);
        GivenAPass(removed);
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(990_000).At(Played.AddDays(8)));

        await WorkEverybodyOut();

        Assert.Equal(new[] { PlayerOne, PlayerTwo }.ToHashSet(), _saved.Keys.ToHashSet());
        Assert.Equal(1, Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf!.People);
        _recaps.Verify(r => r.DeleteAllBut("2026", December, It.Is<IReadOnlySet<Guid>>(p => !p.Contains(removed)),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(2, _shared!.Players);
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    public async Task ASecondAccountGetsARecapOfItsOwnAndIsCountedInNobodyElses()
    {
        var second = Guid.NewGuid();
        for (var i = 0; i < 10; i++)
            foreach (var userId in new[] { PlayerOne, second })
                _plays.Add(new PlayBuilder().By(userId).On(_chart).Judged().At(Played.AddDays(7).AddMinutes(4 * i)));
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(990_000).At(Played.AddDays(8)));

        await WorkEverybodyOut();

        Assert.True(_saved[second].Recap.Summary.IsSecondAccount);
        Assert.False(_saved[PlayerOne].Recap.Summary.IsSecondAccount);
        Assert.Equal(1, Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf!.People);
        Assert.Equal(2, _shared!.Players);
    }
    [Fact]
    [Trait("Verifies", "Y26BADGE-001")]
    [Trait("Verifies", "DECK-010")]
    public async Task WhoHoldsABadgeIsSavedAndCountedAndASecondAccountIsNot()
    {
        var second = Guid.NewGuid();
        for (var i = 0; i < 50; i++)
            foreach (var userId in new[] { PlayerOne, second })
                _plays.Add(new PlayBuilder().By(userId).On(_chart).At(Played.AddDays(7).AddMinutes(4 * i)));

        await WorkEverybodyOut();

        Assert.Contains(Badge2026.WhatsTheOtherPadFor, _saved[PlayerOne].Recap.Summary.Badges);
        Assert.Contains(Badge2026.WhatsTheOtherPadFor, _saved[second].Recap.Summary.Badges);
        Assert.DoesNotContain(Badge2026.JoinedAtTheBar, _saved[second].Recap.Summary.Badges);
        Assert.Empty(_saved[PlayerTwo].Recap.Summary.Badges);
        Assert.Equal(1, _shared!.BadgeHolders[Badge2026.WhatsTheOtherPadFor]);
        Assert.Equal(0, _shared.BadgeHolders[Badge2026.IPaidForTheWholeStage]);
    }

    [Fact]
    [Trait("Verifies", "Y26TYPE-017")]
    public async Task ThePassCountsOfTheLastRatingBeforeTheYearAndOfTheLastInItAreRead()
    {
        _plays.Add(new PlayBuilder().By(PlayerOne).Playing(MixEnum.Phoenix).On(_chart.Id).At(Played));
        PlayerRatingRecord ARating(DateTimeOffset at, double level, int passes) => new(PlayerOne, at, level, 9, 9, 9, passes);
        var reader = Reader();
        _ratingHistory.Setup(r => r.GetHistory(MixEnum.Phoenix, It.Is<IEnumerable<Guid>>(ids => ids.Contains(PlayerOne)),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[]
        {
            ARating(RecapEditions.Year2026.From.AddDays(30), 17.5, 120), ARating(RecapEditions.Year2026.From.AddHours(-1), 17, 100),
            ARating(RecapEditions.Year2026.From.AddDays(-90), 16, 40), ARating(RecapEditions.Year2026.Until.AddHours(-1), 18, 131),
            ARating(RecapEditions.Year2026.Until, 19, 400)
        });

        var everybody = await reader.Read(RecapEditions.Year2026, CancellationToken.None);

        var ratings = everybody.Players.Single(player => player.Id == PlayerOne).PhoenixRatings;
        Assert.Equal(new RatedOnPhoenix(new Rated(new DateOnly(2026, 1, 1), 17, 100), new Rated(new DateOnly(2027, 1, 1), 18, 131)), ratings);
        Assert.Equal(31, ratings.PassesGained);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-001")]
    [Trait("Verifies", "DECK-010")]
    public async Task WhoHoldsAnAchievementIsSavedWithWhatTheyDidAndCountedAndASecondAccountIsNot()
    {
        var second = Guid.NewGuid();
        for (var i = 0; i < 11; i++)
            foreach (var userId in new[] { PlayerOne, second })
                _plays.Add(new PlayBuilder().By(userId).On(_chart).Scoring(i < 10 ? 950_000 : 1_000_000).Judged()
                    .At(Played.AddDays(7).AddMinutes(4 * i)));

        await WorkEverybodyOut();

        var million = new Achieved(_chart.Id, null, null, null);
        Assert.Equal(million, _saved[PlayerOne].Recap.Summary.Achievements[Achievement2026.ACoolMillion]);
        Assert.Equal(million, _saved[second].Recap.Summary.Achievements[Achievement2026.ACoolMillion]);
        Assert.DoesNotContain(Achievement2026.PerfectCouple, _saved[PlayerOne].Recap.Summary.Achievements.Keys);
        Assert.Empty(_saved[PlayerTwo].Recap.Summary.Achievements);
        Assert.Equal(1, _shared!.AchievementHolders[Achievement2026.ACoolMillion]);
        Assert.Equal(0, _shared.AchievementHolders[Achievement2026.TacoCat]);
    }

    [Fact]
    [Trait("Verifies", "Y26FEAT-007")]
    [Trait("Verifies", "Y26FEAT-008")]
    public async Task TitlesAndTheChartsPiuCenterCallsBracketsAreReadForThem()
    {
        var titles = Phoenix2TitleList.BuildList().Select(title => title.Name).ToArray();
        _titlesHeld.AddRange(titles.Take(68).Select(title => new TitleAchievedRecord(PlayerOne, title, ParagonLevel.None)));
        _brackets = .75m;
        _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).Scoring(995_400).At(Played.AddDays(1)));

        await WorkEverybodyOut();

        var achieved = _saved[PlayerOne].Recap.Summary.Achievements;
        Assert.Equal(new Achieved(null, 68, 272, null), achieved[Achievement2026.TitleHunter]);
        Assert.Equal(new Achieved(_chart.Id, null, null, 995_400), achieved[Achievement2026.BigFeetOrInjuredBack]);
        _titles.Verify(t => t.GetUsersWithTitles(MixEnum.Phoenix2,
            It.Is<IEnumerable<Name>>(asked => asked.ToHashSet().SetEquals(titles)), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "Y26FEAT-012")]
    [InlineData(28, true)]
    [InlineData(27, false)]
    public async Task ADayAloneIsSettledFourWeeksBeforeTheRun(int daysAgo, bool isHeld)
    {
        var alone = DateOnly.FromDateTime(December.UtcDateTime).AddDays(-daysAgo);
        var others = Guid.NewGuid();
        foreach (var userId in new[] { PlayerOne, PlayerTwo, others }) _countries[userId] = "Peru";
        _plays.Clear();
        for (var day = -9; day <= 9; day++)
            _plays.Add(new PlayBuilder().By(day == 0 ? PlayerOne : PlayerTwo).On(_chart)
                .At(new DateTimeOffset(alone.AddDays(day), new TimeOnly(19, 0), TimeSpan.Zero).ToOffset(TimeSpan.FromHours(9))));
        _plays.Add(new PlayBuilder().By(others).On(_chart).At(Played));

        await WorkEverybodyOut();

        Assert.Equal(isHeld, _saved[PlayerOne].Recap.Summary.Achievements.ContainsKey(Achievement2026.NotOnMyWatch));
    }
}
