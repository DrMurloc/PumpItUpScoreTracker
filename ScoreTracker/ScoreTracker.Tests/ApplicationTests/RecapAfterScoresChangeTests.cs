using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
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

    public RecapAfterScoresChangeTests()
    {
        _events = new ScoresChangedConsumer(_busyPlayers, _scheduler.Object, _clock.Object);
        _firstSeen[PlayerOne] = _firstSeen[PlayerTwo] = LastYear;
        _scheduler.Setup(s => s.SchedulePublish(It.IsAny<DateTime>(), It.IsAny<RecapSaga.WorkOutOnceQuietCommand>(),
                It.IsAny<CancellationToken>()))
            .Callback((DateTime at, RecapSaga.WorkOutOnceQuietCommand message, CancellationToken _) => _wakeUps.Add((at, message)));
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

    private JsonArray WhatItSaysOf(Guid player)
    {
        return new JsonArray(JsonNode.Parse(RecapJson.Write(_saved[player].Recap.Summary)), JsonNode.Parse(RecapJson.Write(_saved[player].Recap.Deck)));
    }

    private void VerifyItSays(JsonArray recap, Guid player)
    {
        Assert.True(JsonNode.DeepEquals(recap, WhatItSaysOf(player)));
    }

    private void VerifyReadAlone(Guid player, Times times)
    {
        _scores.Verify(s => s.GetRecords(It.Is<IReadOnlyCollection<Guid>>(players => players.Count == 1 && players.Contains(player)),
            It.IsAny<CancellationToken>()), times);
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
    [Trait("Verifies", "DECK-028")]
    public async Task AFirstImportIsComparedWithWhatIsKeptOfTheOthersAndNobodyElseIsRead()
    {
        await WorkEverybodyOut();
        var before = WhatItSaysOf(PlayerTwo);
        _scores.Invocations.Clear();
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(999_000).At(Played.AddDays(8)));
        _firstSeen[Newcomer] = Evening;

        await Import(Newcomer, new PlayBuilder().On(_chart).Scoring(990_000).At(Played.AddDays(9)));

        Assert.Equal((2, 3), (FactsOf(Newcomer).AheadOf!.People, _shared!.Players));
        VerifyItSays(before, PlayerTwo);
        VerifyRead(PlayerTwo, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "DECK-028")]
    public async Task WhoeverComesAfterAnImportIsComparedWithWhatItBrought()
    {
        await WorkEverybodyOut();
        await Import(PlayerOne, new PlayBuilder().On(_chart).Scoring(970_000).At(Played.AddDays(9)));
        Assert.Equal(1, FactsOf(PlayerOne).AheadOf!.People);

        await Import(PlayerTwo, new PlayBuilder().On(_chart).Scoring(960_000).At(Played.AddDays(10)));
        Assert.Null(FactsOf(PlayerTwo).AheadOf);

        await Import(PlayerTwo, new PlayBuilder().On(_chart).Scoring(980_000).At(Played.AddDays(11)));
        await Import(PlayerOne);
        Assert.Equal(1, FactsOf(PlayerTwo).AheadOf!.People);
        Assert.Null(FactsOf(PlayerOne).AheadOf);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "Y26-023")]
    public async Task TheYearInNumbersFollowsAnImportAgainstTheStepsKeptOfTheOthers()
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
        var together = WhatItSaysOf(PlayerOne);

        await Import(PlayerOne);
        Assert.Equal(Evening.AddSeconds(38), _saved[PlayerOne].At);
        VerifyItSays(together, PlayerOne);

        await _saga.Consume(Message(new RecapSaga.WorkOutOnceQuietCommand(PlayerOne)));
        VerifyItSays(together, PlayerOne);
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
        TheSiteStarts();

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
    [Trait("Verifies", "DECK-004")]
    [InlineData(20_000, true)]
    [InlineData(20_001, false)]
    public async Task AnAccountWithMorePlaysThanAnybodyMakesHasNoRecapAndCountsForNobody(int plays, bool hasOne)
    {
        _plays.Add(new PlayBuilder().By(PlayerTwo).On(_chart).Scoring(990_000).At(Played.AddDays(8)));
        await WorkEverybodyOut();
        _playsOnRecord[PlayerOne] = plays;

        await Import(PlayerOne, new PlayBuilder().On(_chart).At(Played.AddDays(9)));
        await Import(PlayerTwo);

        Assert.Equal((hasOne, hasOne, hasOne ? 1 : (int?)null, hasOne ? 2 : 1),
            (_saved.ContainsKey(PlayerOne), _parts.ContainsKey(PlayerOne), FactsOf(PlayerTwo).AheadOf?.People, _shared!.Players));
        VerifyRead(PlayerOne, Times.Exactly(hasOne ? 2 : 1));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-028")]
    public async Task AnImportWhileMemoryRunsShortLeavesNobodyOutAndTheNextOneIsWorkedOut()
    {
        await WorkEverybodyOut();
        var memory = MemoryRunsShortWith(PlayerTwo);
        TheSiteStarts();

        await Assert.ThrowsAsync<OutOfMemoryException>(() => Import(PlayerOne, new PlayBuilder().On(_chart).At(Played.AddDays(9))));
        Assert.Equal(1, FactsOf(PlayerOne).Plays);
        Assert.All(_parts.Values, kept => Assert.NotNull(kept.Part));

        memory.Setup(all => all[It.IsAny<Badge2026>()]).Returns(new Share(0, 0));
        await Import(PlayerOne);
        Assert.Equal(2, FactsOf(PlayerOne).Plays);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "DECK-028")]
    public async Task RightAfterAStartAnImportIsComparedWithWhatWasSavedOfTheOthers()
    {
        await WorkEverybodyOut();
        _scores.Invocations.Clear();
        TheSiteStarts();

        await Import(PlayerOne, new PlayBuilder().On(_chart).Scoring(990_000).At(Played.AddDays(9)));
        await Import(PlayerTwo);

        Assert.Equal((2, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).AheadOf!.People));
        Assert.Equal(Evening.AddSeconds(38), _saved[PlayerTwo].At);
        VerifyReadAlone(PlayerOne, Times.Once());
        _recaps.Verify(r => r.GetPlayers("2026", It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "DECK-028")]
    public async Task AnImportWhileMostPlayersHaveNoPartYetShowsAsSoonAsTheyDo()
    {
        await Import(PlayerOne, new PlayBuilder().On(_chart).Scoring(990_000).At(Played.AddDays(9)));
        Assert.Equal((0, PlayerOne), (_saved.Count, Assert.Single(_parts.Keys)));

        await WorkEverybodyOut();

        Assert.Equal((2, 1), (FactsOf(PlayerOne).Plays, FactsOf(PlayerOne).AheadOf!.People));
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
    [Trait("Verifies", "DECK-009")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhatIsDeletedWhileTheyAreBeingWorkedOutDoesNotComeBack(bool isTheLastTime)
    {
        await WorkEverybodyOut();
        TheSiteStartsWithNewSlides();
        ItIs(isTheLastTime ? Closed : Evening);
        var reading = ReadingTakesUntilItsTold();
        var step = WorkOutTheNextFew();

        _plays.RemoveAll(play => play.UserId == PlayerOne);
        var deletion = Task.WhenAll(_events.Consume(Message(new StoredScoresChangedEvent(PlayerOne, MixEnum.Phoenix2))), Delete());
        var afterwards = LetTheTimePass();
        reading.SetResult();
        await Task.WhenAll(step, deletion, afterwards);

        Assert.Equal((PlayerTwo, PlayerTwo), (Assert.Single(_saved.Keys), Assert.Single(_parts.Keys)));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    [Trait("Verifies", "DECK-021")]
    public async Task ARecapThatCantBeWorkedOutStaysAndWhoeverStandsBehindItGetsTheirs()
    {
        await WorkEverybodyOut();
        var before = WhatItSaysOf(PlayerOne);
        _scores.Setup(s => s.GetPassesBefore(It.Is<IReadOnlyCollection<Guid>>(players => players.Contains(PlayerOne)), MixEnum.Phoenix,
            RecapEditions.Year2026.From, It.IsAny<CancellationToken>())).Throws<TimeoutException>();

        await Save(0);
        await Save(0, PlayerTwo);
        await LetTheTimePass();

        Assert.Equal(December, _saved[PlayerOne].At);
        VerifyItSays(before, PlayerOne);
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
        for (var i = 0; i < 5; i++) GivenAPass(PlayerOne);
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
    public async Task ASongThatCameOutSinceTheirLastRecapCounts()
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
    public async Task ACommunityJoinedSinceTheirLastRecapIsTheirs()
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
    public async Task APlaceInTheWorldIsTheOneTheyHaveByThen()
    {
        void GivenAPlace(Guid player, int place) => _boards.Setup(b => b.GetAccountPlacements(MixEnum.Phoenix2,
                RecapEditions.Year2026.From, RecapEditions.Year2026.Until, 100, player, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new AccountPlacement(player, _chart.Id, place, 300, 1) });
        GivenAPlace(PlayerOne, 3);
        await WorkEverybodyOut();
        GivenAPlace(PlayerOne, 2);
        GivenAPlace(PlayerTwo, 7);

        await Import(PlayerOne);

        Assert.Equal((2, null), (FactsOf(PlayerOne).WorldPlace!.Place, FactsOf(PlayerTwo).WorldPlace?.Place));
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
        _parts.Remove(PlayerOne);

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
