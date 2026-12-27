using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.Recaps.Infrastructure;
using ScoreTracker.Recaps.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RecapAfterScoresChangeTests : RecapSagaTestBase
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 14, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset LastYear = new(2025, 3, 1, 18, 0, 0, TimeSpan.Zero);
    private static readonly Guid Newcomer = Guid.NewGuid();

    private readonly ScoresChangedConsumer _events;
    private readonly List<(DateTimeOffset At, RecapSaga.WorkOutOnceQuietCommand Message)> _wakeUps = new();
    private DateTimeOffset _now = December;

    public RecapAfterScoresChangeTests()
    {
        _clock.SetupGet(c => c.Now).Returns(() => _now);
        _events = new ScoresChangedConsumer(_busyPlayers, _scheduler.Object, _clock.Object);
        _firstSeen[PlayerOne] = _firstSeen[PlayerTwo] = LastYear;
        _scheduler.Setup(s => s.SchedulePublish(It.IsAny<DateTime>(), It.IsAny<RecapSaga.WorkOutOnceQuietCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback((DateTime at, RecapSaga.WorkOutOnceQuietCommand message, CancellationToken _) => _wakeUps.Add((at, message)));
        _recaps.Setup(r => r.Delete("2026", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback((string _, Guid player, CancellationToken _) => _saved.Remove(player)).Returns(Task.CompletedTask);
    }

    private void ItIs(DateTimeOffset now)
    {
        _now = now;
    }

    private Task Save(double second, Guid? player = null, MixEnum mix = MixEnum.Phoenix2)
    {
        ItIs(Evening.AddSeconds(second));
        return _events.Consume(Message(new StoredScoresChangedEvent(player ?? PlayerOne, mix)));
    }

    private Task SaveTheRatings(double second, Guid? player = null)
    {
        ItIs(Evening.AddSeconds(second));
        return _events.Consume(Message(ScoreHighlightsCapturedEvent.Create(Evening, player ?? PlayerOne, MixEnum.Phoenix2,
            null, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>())));
    }

    private async Task LetTheTimePass()
    {
        while (_wakeUps.Count > 0)
        {
            var next = _wakeUps.MinBy(wakeUp => wakeUp.At);
            _wakeUps.Remove(next);
            ItIs(next.At);
            await _saga.Consume(Message(next.Message));
        }
    }

    private async Task Import(Guid player, params PlayBuilder[] plays)
    {
        _plays.AddRange(plays.Select(play => play.By(player).Build()));
        await Save(0, player);
        await SaveTheRatings(8, player);
        await LetTheTimePass();
    }

    private PlainFacts FactsOf(Guid player)
    {
        return Assert.Single(_saved[player].Recap.Deck.Facts);
    }

    private string TextOf(Guid player)
    {
        return RecapJson.Write(_saved[player].Recap.Summary) + RecapJson.Write(_saved[player].Recap.Deck);
    }

    private void VerifyReadAlone(Guid player, Times times)
    {
        _scores.Verify(s => s.GetRecords(player, It.IsAny<CancellationToken>()), times);
    }

    private void VerifyEverybodyRead(Times times)
    {
        _scores.Verify(s => s.GetRecords(null, It.IsAny<CancellationToken>()), times);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task AnImportIsWorkedOutOnceThirtySecondsAfterItsRatingsHoweverManyScoresItSaves()
    {
        await WorkEverybodyOut();

        for (var save = 0; save < 3_651; save++) await Save(save * .1);
        await SaveTheRatings(372);
        await LetTheTimePass();

        VerifyReadAlone(PlayerOne, Times.Once());
        Assert.Equal(Evening.AddSeconds(402), _saved[PlayerOne].At);
        Assert.Equal(December, _saved[PlayerTwo].At);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task ScoresOnTwoGamesAreWaitedForTogetherAndTwoPlayersApart()
    {
        await WorkEverybodyOut();

        await Save(0);
        await Save(20, mix: MixEnum.Rise);
        await Save(25, PlayerTwo);
        await LetTheTimePass();

        Assert.Equal((Evening.AddSeconds(50), Evening.AddSeconds(55)), (_saved[PlayerOne].At, _saved[PlayerTwo].At));
        VerifyReadAlone(PlayerOne, Times.Once());
        VerifyReadAlone(PlayerTwo, Times.Once());
        VerifyEverybodyRead(Times.Once());
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task AnImportThatRaisedNothingCountsItsFails()
    {
        await WorkEverybodyOut();
        for (var fail = 0; fail < 9; fail++)
            _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).At(Played.AddDays(9).AddMinutes(4 * fail)).Broken());

        await Save(0);
        await LetTheTimePass();

        Assert.Equal((10, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).ChartsPassed));
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task AFirstImportIsComparedWithEverybodyAsTheMorningFoundThem()
    {
        await WorkEverybodyOut();
        var morning = TextOf(PlayerTwo);
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(999_000).At(Played.AddDays(8)));
        _firstSeen[Newcomer] = Evening;

        await Import(Newcomer, new PlayBuilder().On(_chart).Scoring(990_000).At(Played.AddDays(9)));

        Assert.Equal(2, FactsOf(Newcomer).AheadOf!.People);
        Assert.Equal(morning, TextOf(PlayerTwo));
        Assert.Equal(2, _shared!.Players);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "Y26-023")]
    public async Task TheYearInNumbersFollowsAnImportAgainstTheStepsOthersHadThatMorning()
    {
        _chart = _chart with { NoteCount = 1_000 };
        await WorkEverybodyOut();
        Assert.Equal((1_000, null), (_saved[PlayerOne].Recap.Deck.Numbers!.Steps(), _saved[PlayerOne].Recap.Deck.Numbers!.PercentOfPlayersWithFewerSteps));
        for (var i = 0; i < 9; i++) GivenAPass(PlayerTwo);

        await Import(PlayerOne, new PlayBuilder().On(_chart).Judged().At(Played.AddDays(9)));

        Assert.Equal((1_950, 50), (_saved[PlayerOne].Recap.Deck.Numbers!.Steps(), _saved[PlayerOne].Recap.Deck.Numbers!.PercentOfPlayersWithFewerSteps));
    }

    [Fact]
    [Trait("Verifies", "DECK-012")]
    [Trait("Verifies", "DECK-021")]
    public async Task NobodyIsAheadOfTheirOwnOldScore()
    {
        await WorkEverybodyOut();

        await Import(PlayerOne, new PlayBuilder().On(_chart).Scoring(990_000).At(Played.AddDays(9)));

        Assert.Equal(1, FactsOf(PlayerOne).AheadOf!.People);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task TheSameScoresGiveTheSameRecapHoweverOftenAndWhoeverIsWorkedOutBeside()
    {
        for (var i = 0; i < 60; i++)
            _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).Judged().At(Played.AddDays(i / 12).AddMinutes(4 * i)));
        await WorkEverybodyOut();
        var together = TextOf(PlayerOne);

        await Import(PlayerOne);
        Assert.Equal((together, Evening.AddSeconds(38)), (TextOf(PlayerOne), _saved[PlayerOne].At));

        await _saga.Consume(Message(new RecapSaga.WorkOutOnceQuietCommand(PlayerOne)));
        Assert.Equal(together, TextOf(PlayerOne));
        VerifyReadAlone(PlayerOne, Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "Y26TYPE-008")]
    public async Task ATypeThatStillHoldsStaysAfterAnImportToo()
    {
        for (var i = 0; i < 50; i++)
            _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).At(Played.AddDays(7).AddMinutes(4 * i)));
        await WorkEverybodyOut();
        var (at, recap) = _saved[PlayerOne];
        Assert.Equal(PlayerType2026.Specialist, recap.Summary.Type);
        _saved[PlayerOne] = (at, recap with { Summary = recap.Summary with { Type = PlayerType2026.Collector } });

        await Import(PlayerOne, new PlayBuilder().On(_chart).At(Played.AddDays(9)));

        Assert.Equal(PlayerType2026.Collector, _saved[PlayerOne].Recap.Summary.Type);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-021")]
    public async Task AnUndoOrADeletionLeavesWhatIsLeftAndTheRecapGoesWhenThatIsNothing()
    {
        var second = new ChartBuilder().WithLevel(22).Build();
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
            It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { _chart, second });
        GivenAPass(PlayerOne, second.Id);
        await WorkEverybodyOut();
        Assert.Equal(2, FactsOf(PlayerOne).ChartsPassed);

        _plays.RemoveAll(play => play.UserId == PlayerOne && play.ChartId == second.Id);
        await Save(0);
        await LetTheTimePass();
        Assert.Equal(1, FactsOf(PlayerOne).ChartsPassed);

        _plays.RemoveAll(play => play.UserId == PlayerOne);
        await Save(90);
        await Delete();
        await LetTheTimePass();
        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "DECK-021")]
    public async Task WhoeverDeletesTheirRatingHistoryTooGetsARecapOfWhatIsLeft()
    {
        _records.Add(new KeptRecord(PlayerOne, MixEnum.Phoenix2, _chart.Id, 950_000, null, false, Played));
        for (var i = 0; i < 20; i++)
            _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).At(Played.AddDays(7).AddMinutes(4 * i)));
        await WorkEverybodyOut();
        Assert.Equal((21, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).ChartsPassed));

        _plays.RemoveAll(play => play.UserId == PlayerOne);
        _firstSeen.Remove(PlayerOne);
        await Save(0);
        await Delete(bestScores: false, playHistory: true);
        await LetTheTimePass();

        Assert.Equal((0, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).ChartsPassed));
    }

    [Theory]
    [Trait("Verifies", "DECK-021")]
    [InlineData(20_000, true)]
    [InlineData(20_001, false)]
    public async Task AnAccountWithFarMorePlaysThanAnyPlayerMakesIsLeftToTheDailyRun(int plays, bool isWorkedOutAlone)
    {
        _scores.Setup(s => s.CountPlays(PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(plays);
        await WorkEverybodyOut();

        await Import(PlayerOne, new PlayBuilder().On(_chart).At(Played.AddDays(9)));

        Assert.Equal(isWorkedOutAlone ? 2 : 1, FactsOf(PlayerOne).Plays);
        VerifyReadAlone(PlayerOne, isWorkedOutAlone ? Times.Once() : Times.Never());

        await WorkEverybodyOut();
        Assert.Equal(2, FactsOf(PlayerOne).Plays);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task AnOlderMorningReadBackWhileARunKeepsItsOwnReplacesNothing()
    {
        var kept = new List<Morning>();
        _recaps.Setup(r => r.SaveMorning(It.IsAny<Morning>(), It.IsAny<CancellationToken>()))
            .Callback((Morning morning, CancellationToken _) => kept.Add(morning)).Returns(Task.CompletedTask);
        await WorkEverybodyOut();
        await WorkEverybodyOut();
        var readBack = new TaskCompletionSource<Morning?>();
        _recaps.Setup(r => r.GetMorning("2026", It.IsAny<CancellationToken>())).Returns(readBack.Task);
        var mornings = new KeptMornings(_recaps.Object);

        var first = mornings.Of(RecapEditions.Year2026, CancellationToken.None);
        mornings.Keep(kept[1]);
        readBack.SetResult(kept[0]);

        Assert.Same(kept[1], await first);
        Assert.Same(kept[1], await mornings.Of(RecapEditions.Year2026, CancellationToken.None));
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task AfterAStartTheFirstInLineReadsTheMorningBackAndNobodyWaitsForARun()
    {
        var onRecord = Array.Empty<byte>();
        _recaps.Setup(r => r.SaveMorning(It.IsAny<Morning>(), It.IsAny<CancellationToken>()))
            .Callback((Morning morning, CancellationToken _) => onRecord = MorningOnRecord.Write(morning)).Returns(Task.CompletedTask);
        _recaps.Setup(r => r.GetMorning("2026", It.IsAny<CancellationToken>())).ReturnsAsync(() => MorningOnRecord.Read(onRecord));
        await WorkEverybodyOut();
        _saga = AfterAStart();

        await Import(PlayerOne, new PlayBuilder().On(_chart).Scoring(990_000).At(Played.AddDays(9)));
        await Import(PlayerTwo);

        Assert.Equal((2, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).AheadOf!.People));
        Assert.Equal(Evening.AddSeconds(38), _saved[PlayerTwo].At);
        Assert.Equal(0, _runsAskedFor);
        VerifyEverybodyRead(Times.Once());
        _recaps.Verify(r => r.GetMorning("2026", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-021")]
    public async Task AMorningThatCantBeSavedCostsNobodyTheirRecap()
    {
        _recaps.Setup(r => r.SaveMorning(It.IsAny<Morning>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());

        await WorkEverybodyOut();
        Assert.Equal((2, 2), (_saved.Count, _shared!.Players));

        await Import(PlayerOne, new PlayBuilder().On(_chart).At(Played.AddDays(9)));
        Assert.Equal((2, 0), (FactsOf(PlayerOne).Plays, _runsAskedFor));
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    [Trait("Verifies", "DECK-021")]
    public async Task WithoutAMorningOneRunIsAskedForAndWhoeverComesWhileItReadsGetsTheirsRightAfterIt()
    {
        for (var i = 0; i < 5; i++) await Save(i, Guid.NewGuid());
        await LetTheTimePass();
        Assert.Equal((1, 0), (_runsAskedFor, _saved.Count));

        var reading = TheNextRunReadsUntilItsTold();
        var run = WorkEverybodyOut();
        _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).At(Played.AddDays(9)));
        await Save(4_000);
        await LetTheTimePass();
        Assert.Equal((1, 0), (_runsAskedFor, _saved.Count));

        reading.SetResult();
        await run;
        Assert.Equal((2, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerTwo).Plays));
        VerifyEverybodyRead(Times.Once());
        VerifyReadAlone(PlayerOne, Times.Once());
        VerifyReadAlone(PlayerTwo, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-021")]
    public async Task ARunThatFailedIsAskedForByNoImportWithinTheHourAfter()
    {
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>())).Throws<TimeoutException>();
        await Save(0);
        await LetTheTimePass();
        ItIs(Evening.AddMinutes(20));
        await WorkEverybodyOut();

        await Save(20 * 60 + 3_500);
        await LetTheTimePass();
        Assert.Equal(1, _runsAskedFor);

        await Save(20 * 60 + 3_600);
        await LetTheTimePass();
        Assert.Equal(2, _runsAskedFor);
    }

    [Fact]
    public void WhoeverStandsInLineHoldsUpNoOtherFeaturesMessages()
    {
        using var site = new ServiceCollection().AddMassTransit(bus =>
        {
            bus.AddRecapsConsumers();
            bus.UsingInMemory((context, endpoints) => endpoints.ConfigureEndpoints(context));
        }).BuildServiceProvider();

        var names = DefaultEndpointNameFormatter.Instance;
        Assert.NotEqual(names.Consumer<ScoreTracker.PlayerProgress.Application.RecapSaga>(),
            site.GetRequiredService<IEndpointDefinition<RecapSaga>>().GetEndpointName(names));
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    [Trait("Verifies", "DECK-021")]
    public async Task WhoImportsAgainWhileTheyStandInLineIsWorkedOutOnceAfterwards()
    {
        await WorkEverybodyOut();
        await Save(0);
        var inLine = Assert.Single(_wakeUps).Message;
        _wakeUps.Clear();
        var before = await _gate.Enter(CancellationToken.None);
        ItIs(Evening.AddSeconds(30));
        var turn = _saga.Consume(Message(inLine));

        await Save(45);
        before.Dispose();
        await turn;
        VerifyReadAlone(PlayerOne, Times.Never());

        await LetTheTimePass();
        VerifyReadAlone(PlayerOne, Times.Once());
        Assert.Equal(Evening.AddSeconds(75), _saved[PlayerOne].At);
    }

    [Theory]
    [Trait("Verifies", "DECK-006")]
    [Trait("Verifies", "DECK-021")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AnImportWhileTheDailyRunReadsOrComparesShowsAtOnceAndIsComparedWithThatRunWhenItsDone(bool isStillReading)
    {
        await WorkEverybodyOut();
        GivenAPass(Newcomer);
        var reading = isStillReading ? TheNextRunReadsUntilItsTold() : TheNextRunComparesUntilItsTold();
        ItIs(Evening);
        var run = WorkEverybodyOut();

        _plays.Add(new PlayBuilder().By(PlayerOne).On(_chart).Scoring(990_000).At(Played.AddDays(9)));
        await Save(10);
        await LetTheTimePass();
        Assert.Equal((2, 1, Evening.AddSeconds(40)),
            (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).AheadOf!.People, _saved[PlayerOne].At));

        ItIs(Evening.AddMinutes(15));
        reading.SetResult();
        await run;
        Assert.Equal((2, 2, Evening.AddMinutes(15)),
            (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).AheadOf!.People, _saved[PlayerOne].At));
        Assert.Equal(Evening, _saved[PlayerTwo].At);
    }

    [Fact]
    [Trait("Verifies", "DECK-006")]
    [Trait("Verifies", "DECK-009")]
    public async Task WhatIsDeletedWhileTheDailyRunReadsDoesNotComeBackWithIt()
    {
        await WorkEverybodyOut();
        var reading = TheNextRunReadsUntilItsTold();
        ItIs(Evening);
        var run = WorkEverybodyOut();

        _plays.RemoveAll(play => play.UserId == PlayerOne);
        await Save(10);
        await LetTheTimePass();
        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));

        reading.SetResult();
        await run;
        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    [Trait("Verifies", "DECK-009")]
    public async Task TheLastRunEndsAfterNoonOnTheFirstOfFebruaryAndBringsNothingBackThatWasDeletedSince()
    {
        ItIs(Closed.AddMinutes(-15));
        var reading = TheNextRunReadsUntilItsTold();
        var run = WorkEverybodyOut();

        ItIs(Closed.AddMinutes(2));
        await Delete();
        reading.SetResult();
        await run;

        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
        VerifyReadAlone(PlayerOne, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-021")]
    public async Task ARecapThatCantBeWorkedOutStaysAndWhoeverStandsBehindItGetsTheirs()
    {
        await WorkEverybodyOut();
        var morning = TextOf(PlayerOne);
        _scores.Setup(s => s.GetPassesBefore(MixEnum.Phoenix, RecapEditions.Year2026.From, PlayerOne, It.IsAny<CancellationToken>()))
            .Throws<TimeoutException>();

        await Save(0);
        await Save(0, PlayerTwo);
        await LetTheTimePass();

        Assert.Equal((morning, December), (TextOf(PlayerOne), _saved[PlayerOne].At));
        Assert.Equal(Evening.AddSeconds(30), _saved[PlayerTwo].At);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task SomebodyNewHasNoRecapUntilTheirRatingsAreSaved()
    {
        await WorkEverybodyOut();
        GivenAPass(Newcomer);

        await Save(0, Newcomer);
        await LetTheTimePass();
        Assert.DoesNotContain(Newcomer, _saved.Keys);

        _firstSeen[Newcomer] = Evening.AddSeconds(40);
        await SaveTheRatings(41, Newcomer);
        await LetTheTimePass();
        Assert.Equal(Evening.AddSeconds(71), _saved[Newcomer].At);
    }

    [Fact]
    [Trait("Verifies", "DECK-010")]
    [Trait("Verifies", "DECK-021")]
    public async Task ANewAccountOnAnOldCardIsTheSamePlayersFromItsFirstImportOn()
    {
        PlayBuilder[] TheCard() => Enumerable.Range(0, 60)
            .Select(i => new PlayBuilder().On(_chart).Scoring(960_000 + i).Judged().At(Played.AddDays(7).AddMinutes(4 * i))).ToArray();
        _plays.AddRange(TheCard().Select(play => play.By(PlayerOne).Build()));
        await WorkEverybodyOut();
        _firstSeen[Newcomer] = Evening;

        await Import(Newcomer, [.. TheCard(), new PlayBuilder().On(_chart).Scoring(970_000).At(Played.AddDays(9))]);

        var summary = _saved[Newcomer].Recap.Summary;
        Assert.True(summary.IsSecondAccount);
        Assert.DoesNotContain(Badge2026.JoinedAtTheBar, summary.Badges);
        Assert.Equal(1, FactsOf(Newcomer).AheadOf!.People);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task ASongThatCameSinceTheMorningCounts()
    {
        await WorkEverybodyOut();
        var newSong = new ChartBuilder().WithSongName("Napalm").WithArtist("Somebody New").WithStepArtist("NEWSTEP").WithLevel(23)
            .WithOriginalMix(MixEnum.Phoenix2).Build();
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
            It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { _chart, newSong });

        await Import(PlayerOne, Enumerable.Range(0, 60)
            .Select(i => new PlayBuilder().On(newSong).At(Played.AddDays(7 + i / 12).AddMinutes(4 * i))).ToArray());

        Assert.Equal((61, 23), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).HardestPass!.Level));
        Assert.Contains(Badge2026.NewSongSmell, _saved[PlayerOne].Recap.Summary.Badges);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    public async Task ACommunityJoinedSinceTheMorningIsTheirsWithTheMembersTheMorningFound()
    {
        var crew = new PlayerMadeCommunity(Guid.NewGuid(), new[] { PlayerTwo });
        _communities.Add(crew);
        await WorkEverybodyOut();
        Assert.Null(_saved[PlayerOne].Recap.Deck.Community);
        _communities[0] = crew with { Members = new[] { PlayerTwo, PlayerOne } };

        await Import(PlayerOne, new PlayBuilder().On(_chart).At(Played.AddDays(9)));

        var slide = _saved[PlayerOne].Recap.Deck.Community!;
        Assert.Equal((crew.Id, PlayerTwo, 2), (slide.CommunityId, Assert.Single(slide.Others).Id, slide.Players));
    }

    [Fact]
    [Trait("Verifies", "DECK-011")]
    [Trait("Verifies", "DECK-021")]
    public async Task APlaceInTheWorldIsTheMorningsAndIsReadForSomebodyWhoHadNoneYet()
    {
        void GivenPlaces(params Guid[] players) => _boards.Setup(b => b.GetAccountPlacements(MixEnum.Phoenix2,
                RecapEditions.Year2026.From, RecapEditions.Year2026.Until, 100, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(players.Select(player => new AccountPlacement(player, _chart.Id, 3, 300, 1)).ToArray());
        GivenPlaces(PlayerOne);
        await WorkEverybodyOut();
        GivenPlaces(PlayerTwo);

        await Import(PlayerOne);
        await Import(PlayerTwo);

        Assert.Equal((3, 3), (FactsOf(PlayerOne).WorldPlace!.Place, FactsOf(PlayerTwo).WorldPlace!.Place));
        _boards.Verify(b => b.GetAccountPlacements(MixEnum.Phoenix2, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>(), 100,
            PlayerOne, It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DECK-009")]
    [Trait("Verifies", "PURGE-010")]
    public async Task WhoeverIsPurgedWhileTheyWaitGetsNoRecap()
    {
        await WorkEverybodyOut();
        await Save(0);
        await Purge(PlayerOne);
        _saved.Remove(PlayerOne);

        await LetTheTimePass();

        Assert.Equal(PlayerTwo, Assert.Single(_saved.Keys));
    }

    [Fact]
    [Trait("Verifies", "DECK-008")]
    public async Task FromNoonOnTheFirstOfFebruaryNoImportChangesARecap()
    {
        await WorkEverybodyOut();
        ItIs(Closed.AddSeconds(-10));
        await _events.Consume(Message(new StoredScoresChangedEvent(PlayerOne, MixEnum.Phoenix2)));
        await LetTheTimePass();

        ItIs(Closed);
        await _events.Consume(Message(new StoredScoresChangedEvent(PlayerTwo, MixEnum.Phoenix2)));
        Assert.Empty(_wakeUps);

        Assert.Equal((December, December), (_saved[PlayerOne].At, _saved[PlayerTwo].At));
        VerifyReadAlone(PlayerOne, Times.Never());
    }
}
