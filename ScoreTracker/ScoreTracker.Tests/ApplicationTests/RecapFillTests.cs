using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RecapFillTests : RecapSagaTestBase
{
    private static readonly DateTimeOffset ThreeDaysLater = December.AddDays(3);

    private readonly Guid[] _tenMore = Enumerable.Range(0, 10).Select(_ => Guid.NewGuid()).ToArray();

    private void GivenTenMorePlayers()
    {
        foreach (var player in _tenMore) GivenAPass(player);
    }

    private IReadOnlyList<Guid[]> WhoWasSavedTogether()
    {
        return _recaps.Invocations.Where(call => call.Method.Name == nameof(IRecapRepository.Save))
            .Select(call => ((IReadOnlyCollection<WorkedOut>)call.Arguments[2]).Select(player => player.UserId).ToArray()).ToArray();
    }

    private Guid WhoKeptTheRecapOfBefore()
    {
        return Assert.Single(_saved, saved => saved.Value.At == December).Key;
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task EverybodyWithScoresIsWorkedOutAFewAtATimeAndNobodyElseKeepsARecap()
    {
        GivenTenMorePlayers();
        var (neverPassed, noScoresLeft) = (Guid.NewGuid(), Guid.NewGuid());
        _plays.Add(new PlayBuilder().By(neverPassed).On(_chart).At(Played).Broken());
        _saved[neverPassed] = _saved[noScoresLeft] =
            (December.AddDays(-3), new Recap(neverPassed, new RecapSummary(false), new RecapDeck(Array.Empty<PlainFacts>())));

        await WorkEverybodyOut();

        Assert.Equal(_tenMore.Append(PlayerOne).Append(PlayerTwo).ToHashSet(), _saved.Keys.ToHashSet());
        Assert.Equal(12, _shared!.Players);
        Assert.All(WhoWasSavedTogether(), few => Assert.InRange(few.Length, 0, 5));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task AfterARestartItGoesOnWithWhoeverIsLeft()
    {
        GivenTenMorePlayers();
        await WorkOutTheNextFew();
        var done = Assert.Single(WhoWasSavedTogether());

        TheSiteStarts();
        Assert.True(await WorkOutTheNextFew());

        Assert.Equal((5, 5), (done.Length, WhoWasSavedTogether()[1].Except(done).Count()));
        Assert.All(done, player => VerifyRead(player, Times.Once()));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task AStartWithEverybodyUpToDateAsksOneQuestionAndReadsNobodysScores()
    {
        await WorkEverybodyOut();
        _scores.Invocations.Clear();

        TheSiteStarts();

        Assert.False(await WorkOutTheNextFew());
        _scores.Verify(s => s.GetLastSaves(RecapEditions.Year2026.Mixes, It.IsAny<CancellationToken>()), Times.Once);
        _scores.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task AnImportTheSiteForgotIsFoundByItsTimeAndWorkedOutOnceEvenWhenThatTimeIsStillToCome()
    {
        (_lastSaves[PlayerOne], _lastSaves[PlayerTwo]) = (December, December);
        await WorkEverybodyOut();
        _scores.Invocations.Clear();
        _lastSaves[PlayerOne] = December.AddYears(1);

        TheSiteStarts();
        await WorkEverybodyOut();

        VerifyRead(PlayerOne, Times.Once());
        VerifyRead(PlayerTwo, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task NewSlidesHaveEverybodyWorkedOutAgainAndEachRecapStaysUntilItsOwnIsSaved()
    {
        GivenTenMorePlayers();
        await WorkEverybodyOut();
        ItIs(ThreeDaysLater);

        TheSiteStartsWithNewSlides();
        await WorkOutTheNextFew();
        Assert.Equal((5, 7), (_saved.Values.Count(saved => saved.At == ThreeDaysLater), _saved.Values.Count(saved => saved.At == December)));

        await WorkEverybodyOut();
        Assert.All(_saved.Values, saved => Assert.Equal(ThreeDaysLater, saved.At));
    }

    [Fact]
    [Trait("Verifies", "DECK-028")]
    public async Task WhoeverWasComparedWithWhatWasKeptBeforeTheReleaseIsWorkedOutOnceMore()
    {
        GivenTenMorePlayers();
        await WorkEverybodyOut();
        _scores.Invocations.Clear();

        TheSiteStartsWithNewSlides();
        await WorkEverybodyOut();

        var timesRead = _scores.Invocations.Where(call => call.Method.Name == nameof(IStoredScoreReader.GetRecords))
            .SelectMany(call => (IReadOnlyCollection<Guid>)call.Arguments[0]).CountBy(player => player).Select(player => player.Value);
        Assert.Equal([1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2], timesRead.Order());
    }

    [Theory]
    [Trait("Verifies", "DECK-028")]
    [InlineData(100, 3, false)]
    [InlineData(100, 2, true)]
    [InlineData(49, 1, false)]
    public async Task NobodyIsComparedWithHalfOfThePlayers(int players, int missing, bool isComparedWithTheRest)
    {
        var others = Enumerable.Range(0, players - 2).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var player in others) GivenAPass(player);
        await WorkEverybodyOut();
        foreach (var player in others.Take(missing)) _parts.Remove(player);
        TheSiteStarts();
        ItIs(ThreeDaysLater);

        await Open(PlayerOne);

        Assert.Equal(isComparedWithTheRest ? ThreeDaysLater : December, _saved[PlayerOne].At);
        Assert.Equal(ThreeDaysLater, _parts[PlayerOne].WorkedOutAt);
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-028")]
    public async Task WhenHardlyAnybodyCanBeWorkedOutEveryRecapStaysAndTheFillEnds()
    {
        await WorkEverybodyOut();
        _countries[PlayerOne] = default(Name);
        ItIs(ThreeDaysLater);

        TheSiteStartsWithNewSlides();
        await WorkEverybodyOut();

        Assert.All(_saved.Values, saved => Assert.Equal(December, saved.At));
        Assert.Null(_parts[PlayerOne].Part);
        Assert.NotNull(_parts[PlayerTwo].Part);
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public void NoJobWorksEverybodyOutAnyMore()
    {
        var host = SourceTree.ReadAllText("ScoreTracker/ScoreTracker/Program.cs");

        Assert.Contains("RecurringJob.RemoveIfExists(\"rebuild-recaps\");", host);
        Assert.Equal(host.IndexOf("rebuild-recaps", StringComparison.Ordinal), host.LastIndexOf("rebuild-recaps", StringComparison.Ordinal));
        Assert.Contains(".AddHostedService<RecapsUpToDatePublisher>()",
            SourceTree.ReadAllText("ScoreTracker/ScoreTracker/HostedServices/OneCopyOnly.cs"));
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task WhoeverImportsWaitsForTheFewAtHandAndComesBeforeWhoeverIsLeft()
    {
        GivenTenMorePlayers();
        var importer = _tenMore[9];
        _firstSeen[importer] = Played;
        var reading = ReadingTakesUntilItsTold();
        var step = WorkOutTheNextFew();
        _busyPlayers.StartWaiting(importer, December);
        var import = _saga.Consume(Message(new RecapSaga.WorkOutOnceQuietCommand(importer)));
        Assert.Empty(WhoWasSavedTogether());

        reading.SetResult();
        Assert.True(await step);
        await import;

        Assert.Equal((5, importer), (WhoWasSavedTogether()[0].Length, Assert.Single(WhoWasSavedTogether()[1])));
    }

    [Fact]
    [Trait("Verifies", "DECK-020")]
    [Trait("Verifies", "DECK-027")]
    public async Task ARecapIsAsOldAsTheScoresItWasWorkedOutFrom()
    {
        _scores.Setup(s => s.GetRecords(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            ItIs(December.AddSeconds(40));
            return Streamed(_records);
        });

        await WorkEverybodyOut();

        Assert.Equal((December, December), (_saved[PlayerOne].At, _parts[PlayerOne].WorkedOutAt));
    }

    [Theory]
    [Trait("Verifies", "DECK-007")]
    [InlineData("a play on a chart without a song")]
    [InlineData("a country without a name")]
    [InlineData("a score above the highest")]
    public async Task ARecapThatCantBeWorkedOutStaysAndEverybodyElsesGoesOn(string odd)
    {
        for (var i = 0; i < 60; i++) GivenAPass(Guid.NewGuid());
        await WorkEverybodyOut();
        ItIs(ThreeDaysLater);
        if (odd == "a country without a name")
        {
            _countries[PlayerOne] = default(Name);
        }
        else if (odd == "a score above the highest")
        {
            _records.Add(new KeptRecord(PlayerOne, MixEnum.Phoenix2, _chart.Id, 1_000_001, null, false, Played));
        }
        else
        {
            var broken = new ChartBuilder().Build() with { Song = null! };
            _charts.Setup(c => c.GetCharts(MixEnum.Phoenix, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { _chart, broken });
            _plays.Add(new PlayBuilder().By(PlayerOne).Playing(MixEnum.Phoenix).On(broken).At(Played));
        }

        TheSiteStartsWithNewSlides();
        await WorkEverybodyOut();

        Assert.Equal((PlayerOne, 62), (WhoKeptTheRecapOfBefore(), _saved.Count));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-027")]
    public async Task AFewThatFailTogetherAreTriedOneByOneAndTheOneThatFailsIsLeftUntilTheNextStart()
    {
        for (var i = 0; i < 60; i++) GivenAPass(Guid.NewGuid());
        await WorkEverybodyOut();
        _scores.Setup(s => s.GetRecords(It.Is<IReadOnlyCollection<Guid>>(players => players.Contains(PlayerOne)), It.IsAny<CancellationToken>()))
            .Throws<TimeoutException>();
        ItIs(ThreeDaysLater);
        TheSiteStartsWithNewSlides();
        _scores.Invocations.Clear();

        await WorkEverybodyOut();
        Assert.Equal(PlayerOne, WhoKeptTheRecapOfBefore());
        VerifyRead(PlayerOne, Times.Exactly(2));

        TheSiteStarts();
        await WorkEverybodyOut();
        VerifyRead(PlayerOne, Times.Exactly(3));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-028")]
    public async Task NobodyIsComparedWithWhatCouldntBeSaved()
    {
        _recaps.Setup(r => r.Save("2026", It.IsAny<DateTimeOffset>(), It.IsAny<IReadOnlyCollection<WorkedOut>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException());

        await WorkEverybodyOut();

        Assert.Empty((await _kept.Of(RecapEditions.Year2026, CancellationToken.None)).All);
        Assert.Null(_shared);
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task WhenTheDatabaseDoesntAnswerItGoesOnFiveMinutesLater()
    {
        _scores.Setup(s => s.GetLastSaves(RecapEditions.Year2026.Mixes, It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());

        Assert.False(await WorkOutTheNextFew());

        _scheduler.Verify(s => s.SchedulePublish(December.AddMinutes(5).UtcDateTime, It.IsAny<BringRecapsUpToDateCommand>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task EachStepSaysHowManyItWorkedOutInWhatTime()
    {
        var log = new Mock<ILogger<RecapSaga>>();
        TheSiteStarts(log.Object);
        _scores.Setup(s => s.GetRecords(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            ItIs(December.AddSeconds(12));
            return Streamed(_records);
        });

        await WorkOutTheNextFew();

        var said = Assert.Single(log.Invocations, call => call.Method.Name == nameof(ILogger.Log));
        Assert.Equal((LogLevel.Information, "Worked out 2 recaps of 2026 for 2 players in 00:00:12"),
            ((LogLevel)said.Arguments[0], said.Arguments[2].ToString()));
    }

    [Theory]
    [Trait("Verifies", "DECK-029")]
    [InlineData(23, false)]
    [InlineData(25, true)]
    public async Task ARecapThatsOpenedIsWorkedOutAgainWhenItsMoreThanADayOld(int hours, bool isWorkedOutAgain)
    {
        await WorkEverybodyOut();
        _chart = _chart with { Level = 22 };
        ItIs(December.AddHours(hours));

        await Open(PlayerOne);

        Assert.Equal(isWorkedOutAgain ? 22 : 21, Assert.Single(_saved[PlayerOne].Recap.Deck.Facts).HardestPass!.Level);
        Assert.Equal(December, _saved[PlayerTwo].At);
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "DECK-029")]
    public async Task WhoeverIsOpenedAfterAReleaseComesFirstAndOnlyOnceHoweverManyLook()
    {
        await WorkEverybodyOut();
        ItIs(December.AddMinutes(10));
        TheSiteStartsWithNewSlides();
        _scores.Invocations.Clear();

        for (var look = 0; look < 40; look++) await Open(PlayerTwo);

        Assert.Equal((December, _now), (_saved[PlayerOne].At, _saved[PlayerTwo].At));
        VerifyRead(PlayerTwo, Times.Once());
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task FromNoonOnTheFirstOfFebruaryEverybodyIsWorkedOutOneLastTimeAndNobodyAfterThat()
    {
        GivenTenMorePlayers();
        await WorkEverybodyOut();
        ItIs(Closed);
        await WorkOutTheNextFew();
        TheSiteStarts();
        await WorkEverybodyOut();

        Assert.All(_saved.Values, saved => Assert.Equal(Closed, saved.At));
        Assert.Equal((12, 0), (_saved.Count, _parts.Count));
        _scores.Invocations.Clear();

        ItIs(Closed.AddDays(40));
        GivenAPass(Guid.NewGuid());
        await Open(PlayerOne);
        await WorkEverybodyOut();
        TheSiteStarts();
        await WorkEverybodyOut();

        Assert.All(_saved.Values, saved => Assert.Equal(Closed, saved.At));
        Assert.Equal(12, _saved.Count);
        VerifyRead(PlayerOne, Times.Never());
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
        ItIs(Closed.AddDays(40));

        await Delete(bestScores, playHistory, mix);

        VerifyDeleted(Times.Once());
    }

    [Theory]
    [Trait("Verifies", "DECK-009")]
    [InlineData(false, MixEnum.Phoenix2)]
    [InlineData(true, MixEnum.XX)]
    public async Task ADeletionOfSomethingElseOrOnAnotherMixLeavesAFinalRecapAlone(bool bestScores, MixEnum mix)
    {
        ItIs(Closed);

        await Delete(bestScores, false, mix);

        VerifyDeleted(Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task BeforeItsFinalADeletionTakesNothingByItself()
    {
        await WorkEverybodyOut();

        await Delete();

        VerifyDeleted(Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-027")]
    [Trait("Verifies", "DECK-028")]
    public async Task WhenMemoryRunsShortNobodyIsLeftOutForItAndTheFillGoesOnFiveMinutesLater()
    {
        GivenTenMorePlayers();
        await WorkEverybodyOut();
        var memory = MemoryRunsShortWith(_tenMore[9]);
        TheSiteStartsWithNewSlides();
        _recaps.Invocations.Clear();

        Assert.False(await WorkOutTheNextFew());

        Assert.Empty(WhoWasSavedTogether());
        _scheduler.Verify(s => s.SchedulePublish(December.AddMinutes(5).UtcDateTime, It.IsAny<BringRecapsUpToDateCommand>(),
            It.IsAny<CancellationToken>()), Times.Once);

        memory.Setup(all => all[It.IsAny<Badge2026>()]).Returns(new Share(0, 0));
        await WorkEverybodyOut();
        Assert.All(_parts.Values, kept => Assert.Equal((true, RulesOf2026.MadeBy, true), (kept.Part != null, kept.MadeBy, kept.IsCompared)));
    }

    private async Task<IReadOnlyList<Guid>> WhoTheNextStartFinds()
    {
        TheSiteStarts();
        return (await _kept.Of(RecapEditions.Year2026, CancellationToken.None)).WhoIsBehind();
    }

    [Theory]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-027")]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public async Task ADeletionOfScoresOrPlaysIsWrittenDownWhileOthersStandInFrontOfItSoTheNextStartFindsIt(bool bestScores,
        bool playHistory, bool isFound)
    {
        await WorkEverybodyOut();
        var turn = await _gate.Enter(CancellationToken.None);

        var deleting = Delete(bestScores, playHistory);
        Assert.Equal(isFound ? [PlayerOne] : [], await WhoTheNextStartFinds());

        turn.Dispose();
        await deleting;
    }

    [Fact]
    [Trait("Verifies", "DECK-027")]
    public async Task AnUndoneImportIsWrittenDownWhileOthersStandInFrontOfItSoTheNextStartFindsIt()
    {
        await WorkEverybodyOut();
        using var turn = await _gate.Enter(CancellationToken.None);

        await _events.Consume(Message(new ScoreSessionUndoneEvent(PlayerOne, Guid.NewGuid(), MixEnum.Phoenix2)));

        Assert.Equal([PlayerOne], await WhoTheNextStartFinds());
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    public async Task APurgeWaitsForItsTurnSoNobodysTurnCanBringTheRecapBack()
    {
        var turn = await _gate.Enter(CancellationToken.None);

        var purging = Purge(PlayerOne);
        _purge.Verify(p => p.DeleteAllForUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Never);

        turn.Dispose();
        await purging;
        _purge.Verify(p => p.DeleteAllForUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-028")]
    [Trait("Verifies", "PURGE-010")]
    public async Task APurgedAccountIsComparedWithNobodyAndGetsNoNewRecapWhileItsScoresAreStillBeingDeleted()
    {
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(990_000).At(Played.AddDays(8)));
        await WorkEverybodyOut();
        Assert.Equal((1, 2), (Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf!.People, _shared!.Players));

        await Purge(PlayerOne);
        (_, _) = (_saved.Remove(PlayerOne), _parts.Remove(PlayerOne));
        ItIs(ThreeDaysLater);
        await Open(PlayerOne);
        await Open(PlayerTwo);
        TheSiteStarts();
        await WorkEverybodyOut();

        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
        Assert.Null(Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf);
        Assert.Equal(1, _shared!.Players);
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
        Assert.Equal((1, 2), (Assert.Single(_saved[PlayerTwo].Recap.Deck.Facts).AheadOf!.People, _shared!.Players));
    }
}
