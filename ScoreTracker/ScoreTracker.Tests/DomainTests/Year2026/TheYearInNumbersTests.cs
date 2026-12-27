using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.Tests.TestHelpers.AMadeUpYear;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class TheYearInNumbersTests
{
    private static readonly DateTimeOffset Evening = AMondayEvening;
    private static readonly Chart Slam = A("Slam");

    private static ChartBuilder A(string song, int? steps = 1_000, int level = 18, ChartType type = ChartType.Single)
    {
        return new ChartBuilder().WithSongName(song).WithNoteCount(steps).WithLevel(level).WithType(type);
    }

    private static RecapPlayBuilder On(Chart chart)
    {
        return new RecapPlayBuilder().On(chart);
    }

    private static NumbersSlide NumbersOf(RecapPlayerBuilder player, params RecapPlayer[] others)
    {
        return DeckOf(player, others).Numbers!;
    }

    private static RecapPlayer SomebodyWith(int steps)
    {
        return new RecapPlayerBuilder().Played([On(A("Extravaganza", steps))]);
    }

    private static IEnumerable<(T, int)> HighestFirst<T>(IReadOnlyDictionary<T, int> counts)
    {
        return counts.OrderByDescending(one => one.Key).Select(one => (one.Key, one.Value));
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    public void AJudgedPlayCountsItsJudgmentsAFinishedOneWithoutThemItsChartsStepsPassedOrNotAndOneThatBrokeOffWithoutThemNothing()
    {
        var numbers = NumbersOf(new RecapPlayerBuilder().Played([
            On(A("Slam", 1_050)), On(A("Conflict", 1_200)).Judged(1_100, 50, 30, 10, 10), On(A("Vook", 700)).Scoring(412_000).Failed(),
            On(A("Napalm", 900)).Judged(380, 10, 0, 0, 10).CutShort(), On(A("Vector", 800)).CutShort()
        ]));

        Assert.Equal((5, 3_350), (numbers.Plays(), numbers.Steps()));
    }

    [Theory]
    [Trait("Verifies", "Y26-023")]
    [InlineData(300, 900, "broke off", 40)]
    [InlineData(900, 900, "broke off", 120)]
    [InlineData(null, 900, "broke off", 120)]
    [InlineData(300, null, "broke off", 120)]
    [InlineData(300, 900, "finished, not passed", 120)]
    [InlineData(300, 900, "passed", 120)]
    public void ASongThatBrokeOffLastsAsFarAsItsJudgmentsGot(int? judged, int? steps, string how, int seconds)
    {
        var play = On(A("Slam", steps));
        if (judged is { } hit) play.Judged(hit, 0, 0, 0, 0);
        if (how == "broke off") play.CutShort();
        if (how == "finished, not passed") play.Failed();

        Assert.Equal(TimeSpan.FromSeconds(seconds), play.Build().TimeWithTheSongOn);
    }

    private static RecapPlayerBuilder WithACollectionOf(int older)
    {
        RecapPlay Saved(int i, int month, int day) => On(A($"Song {i}")).At(new DateTimeOffset(2026, month, day, 12, 0, 0, TimeSpan.Zero)).WithoutADate();
        return new RecapPlayerBuilder().Played([.. Enumerable.Range(0, older).Select(i => Saved(i, 7, 20)), Saved(older, 8, 14), On(Slam)], MixEnum.Phoenix);
    }

    [Theory]
    [Trait("Verifies", "Y26-023")]
    [InlineData("nothing", 2)]
    [InlineData("2025-09-30", 2)]
    [InlineData("2025-10-01", 9)]
    public void AnOldCollectionThatCameInOnOneDayIsNotThisYearsUnlessTheAutumnBeforeTellsThemApart(string lastRating, int plays)
    {
        var player = WithACollectionOf(7);
        if (lastRating != "nothing") player.RatedOnPhoenixBefore(DateOnly.Parse(lastRating), 17);

        var numbers = NumbersOf(player, SomebodyWith(1_500));

        Assert.Equal((plays, plays, plays * 1_000, plays), (numbers.Plays(), numbers.Songs, numbers.Steps(), numbers.Grades.Values.Sum()));
        Assert.Equal(50, numbers.PercentOfPlayersWithFewerSteps);
        Assert.Null(DeckOf(new RecapPlayerBuilder().Played([On(Slam).WithoutADate()], MixEnum.Phoenix)).Numbers);
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    public void SomebodyNewKeepsTheirOldCollectionAndIsHeldAgainstOthersWithoutIt()
    {
        var august = new DateTimeOffset(2026, 8, 14, 12, 0, 0, TimeSpan.Zero);
        RecapPlayer Newcomer(RecapPlayerBuilder player, int stepsOnPhoenix2) => player.FirstSeen(august).Importing(august)
            .Played([On(A("Napalm", stepsOnPhoenix2)).WithoutADate()]);
        var (collector, alsoOnPhoenix2, onPhoenix2) = (Newcomer(WithACollectionOf(7), 10), Newcomer(WithACollectionOf(1), 4_000),
            Newcomer(new RecapPlayerBuilder(), 3_000));

        var recaps = new EverybodyBuilder().With(collector, alsoOnPhoenix2, onPhoenix2).WorkedOut().Recaps;

        (int, int, int?) Told(RecapPlayer player) => recaps[player.Id].Deck.Numbers! is var numbers
            ? (numbers.Plays(), numbers.Steps(), numbers.PercentOfPlayersWithFewerSteps) : default;
        Assert.Equal((10, 9_010, null), Told(collector));
        Assert.Equal((4, 7_000, 66), Told(alsoOnPhoenix2));
        Assert.Equal((1, 3_000, null), Told(onPhoenix2));
    }

    [Fact]
    [Trait("Verifies", "DECK-007")]
    public void MoreStepsThanAnybodyMakesStopNobodysRecap()
    {
        RecapPlay TwoBillion() => On(Slam).Judged(2_000_000_000, 0, 0, 0, 0);
        var flooded = new RecapPlayerBuilder().Played([TwoBillion(), TwoBillion()]).Played([TwoBillion()], MixEnum.Phoenix).Build();
        var other = SomebodyWith(1_000);

        var recaps = new EverybodyBuilder().With(flooded, other).WorkedOut().Recaps;

        Assert.Equal((200_000_000, 100_000_000), (recaps[flooded.Id].Deck.Numbers!.Steps(), recaps[flooded.Id].Deck.Numbers!.Judged!.Perfects));
        Assert.Equal(1_000, recaps[other.Id].Deck.Numbers!.Steps());
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    [Trait("Verifies", "Y26-025")]
    public void TheMixPlayedMostComesFirstAndOlderMixesCountTooWithoutStepsNobodyKnows()
    {
        var old = A("Moonlight", null).Lasting(100).Build();

        var mixes = NumbersOf(new RecapPlayerBuilder().Played([On(Slam)], MixEnum.Phoenix).Played([On(Slam), On(Slam)])
            .PlayedThisYearOn(MixEnum.XX, On(old), On(old), On(old).Failed())).Mixes;

        Assert.Equal([
            new MixInNumbers(MixEnum.XX, 3, 0, 5), new MixInNumbers(MixEnum.Phoenix2, 2, 2_000, 4), new MixInNumbers(MixEnum.Phoenix, 1, 1_000, 2)
        ], mixes);
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void TheMinutesOfTheMixesAddUpAndTheFirstTakesTheSpareOne()
    {
        var short80 = A("Slam").Lasting(80).Build();

        var numbers = NumbersOf(new RecapPlayerBuilder().Played([On(short80)]).Played([On(short80)], MixEnum.Rise));

        Assert.Equal((3, 2, 1), (numbers.Minutes(), numbers.Mixes[0].Minutes, numbers.Mixes[1].Minutes));
        Assert.Equal(MixEnum.Phoenix2, numbers.Mixes[0].Mix);
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    public void ASongAChartOrAnArtistCountsOnceHoweverManyMixesItWasPlayedOn()
    {
        var (single, asDouble) = (A("Slam").WithArtist("Novasonic").WithStepArtist("SUNNY").Build(),
            A("Slam", type: ChartType.Double).WithArtist("Novasonic").WithStepArtist("NIMGO").Build());
        var nobodysSong = A("Conflict").WithArtist("Unknown").Build();
        var onRise = A("Slam").WithArtist("Novasonic").WithStepArtist("SUNNY").Build();

        var numbers = NumbersOf(new RecapPlayerBuilder().Played([On(single), On(single), On(asDouble), On(nobodysSong)])
            .Played([On(single)], MixEnum.Phoenix).Played([On(onRise)], MixEnum.Rise));

        Assert.Equal((2, 4, 1, 2), (numbers.Songs, numbers.Charts, numbers.Artists, numbers.StepArtists));
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    [Trait("Verifies", "Y26-024")]
    public void EveryPassWithAScoreHasTheGradeOfItsOwnMix()
    {
        var numbers = NumbersOf(new RecapPlayerBuilder().Played([On(Slam).Scoring(900_000), On(Slam).Scoring(998_000), On(Slam).Scoring(960_000).Failed(), On(Slam).WithNoScore()])
            .Played([On(Slam).Scoring(900_000)], MixEnum.Phoenix).Played([On(Slam).Scoring(998_000)], MixEnum.Rise)
            .PlayedThisYearOn(MixEnum.XX, On(Slam).WithNoScore()));

        Assert.Equal([
            (PhoenixLetterGrade.SSSPlus, 1), (PhoenixLetterGrade.SSS, 1), (PhoenixLetterGrade.AA, 1), (PhoenixLetterGrade.APlus, 1)
        ], HighestFirst(numbers.Grades));
        Assert.Equal((6, 1), (numbers.Passes, numbers.Fails()));
        Assert.Equal((3_796_000, 949_000), (numbers.Points, numbers.AverageScore()));
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    [Trait("Verifies", "Y26-024")]
    public void PlatesAreThoseOfThePadAndRisesThreeMarksAreForWhoOnlyPlayedRise()
    {
        RecapPlay With(PhoenixPlate plate) => On(Slam).WithPlate(plate);
        RecapPlayerBuilder APlayerOnRise() => new RecapPlayerBuilder().Passed(Slam, mix: MixEnum.Rise)
            .Played([With(PhoenixPlate.PerfectGame), With(PhoenixPlate.UltimateGame), With(PhoenixPlate.UltimateGame), With(PhoenixPlate.SuperbGame)], MixEnum.Rise)
            .Played([With(PhoenixPlate.MarvelousGame)], MixEnum.RiseArcade);

        var both = NumbersOf(APlayerOnRise().Played([With(PhoenixPlate.SuperbGame), With(PhoenixPlate.RoughGame), On(Slam)]).Passed(Slam));
        var alone = NumbersOf(APlayerOnRise());
        var onTheArcadeModeAlone = NumbersOf(new RecapPlayerBuilder().Passed(Slam, mix: MixEnum.RiseArcade).Played([With(PhoenixPlate.FairGame)], MixEnum.RiseArcade));

        Assert.Equal([(PhoenixPlate.SuperbGame, 1), (PhoenixPlate.MarvelousGame, 1), (PhoenixPlate.RoughGame, 1)], HighestFirst(both.Plates));
        Assert.Equal([(PhoenixPlate.PerfectGame, 1), (PhoenixPlate.UltimateGame, 2), (PhoenixPlate.SuperbGame, 1)], HighestFirst(alone.Plates));
        Assert.Equal((MixEnum.Phoenix2, MixEnum.Rise, MixEnum.Phoenix2), (both.PlatesOf, alone.PlatesOf, onTheArcadeModeAlone.PlatesOf));
        Assert.Equal([PhoenixPlate.FairGame], onTheArcadeModeAlone.Plates.Keys);
        Assert.Equal((false, true), (both.IsOnKeyboard, alone.IsOnKeyboard));
    }

    [Theory]
    [Trait("Verifies", "Y26-023")]
    [InlineData(0, 1, 2, null)]
    [InlineData(2, 1, 2, null)]
    [InlineData(3, 1, 1, 50)]
    [InlineData(4, 1, 0, 66)]
    [InlineData(200, 0, 0, 99)]
    public void MoreThanSoManyPlayersIsSaidFromHalfOnAndNeverRoundedUp(int withFewer, int withAsMany, int withMore, int? percent)
    {
        var others = Enumerable.Repeat(999, withFewer).Concat(Enumerable.Repeat(1_000, withAsMany)).Concat(Enumerable.Repeat(1_001, withMore));

        var numbers = NumbersOf(new RecapPlayerBuilder().Played([On(Slam)]), others.Select(SomebodyWith).ToArray());

        Assert.Equal(percent, numbers.PercentOfPlayersWithFewerSteps);
    }

    [Fact]
    [Trait("Verifies", "Y26-024")]
    public void JudgmentsAddUpOverThePlaysThatCameWithThemAndTheLongestComboSaysWhere()
    {
        var (conflict, napalm) = (A("Conflict").Build(), A("Napalm").Build());

        var numbers = NumbersOf(new RecapPlayerBuilder().Played([
            On(Slam).Judged(900, 60, 20, 10, 10, maxCombo: 500), On(conflict).Judged(90, 5, 3, 2, 0, maxCombo: 700).Failed(), On(napalm)
        ]).Played([On(napalm).Judged(1_000, 0, 0, 0, 0, maxCombo: 700)], MixEnum.Phoenix));
        var without = NumbersOf(new RecapPlayerBuilder().Played([On(napalm)]));

        Assert.Equal((new JudgedPlays(3, 1_990, 65, 23, 12, 10), 2_100), (numbers.Judged, numbers.Judged!.Steps()));
        Assert.Equal(new LongestCombo(700, MixEnum.Phoenix2, conflict.Id), numbers.LongestCombo);
        Assert.Equal((null, null), (without.Judged, without.LongestCombo));
        Assert.Equal(1, numbers.WithoutABadOrAMiss);
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void TimeComesFromPlaysWithADateAndTheHoursAtTheArcadeLeaveRiseOut()
    {
        RecapPlay At(double hours, int steps = 1_000) => On(A($"Song of {steps}", steps)).At(Evening.AddHours(hours));

        var time = NumbersOf(new RecapPlayerBuilder().Played([At(0), At(1), At(24), At(24.25), At(24.5), At(72, 5_000), On(Slam).At(Evening.AddDays(9)).WithoutADate()])
            .Played([At(1.52)], MixEnum.Phoenix).Played([At(2), At(4.01)], MixEnum.Rise)).Time!;

        Assert.Equal((9, 3, 3), (time.Plays, time.Days, time.Sessions));
        Assert.Equal(129, time.MinutesAtTheArcade);
        Assert.Equal(new SessionInNumbers(243, 5, 5_000), time.LongestSession);
        Assert.Equal(5_000, time.DayWithTheMostSteps!.Steps);
        Assert.Empty(time.Months);
    }

    [Fact]
    [Trait("Verifies", "DECK-003")]
    [Trait("Verifies", "Y26-025")]
    public void ADayIsThePlayersOwnAndSoIsTheMonthItIsIn()
    {
        RecapPlay At(int month, int day, int hour) => On(Slam).At(new DateTimeOffset(2026, month, day, hour, 30, 0, TimeSpan.Zero));

        var time = NumbersOf(new RecapPlayerBuilder().From("Peru").Played([At(10, 5, 23), At(10, 6, 0), At(10, 6, 23), At(11, 1, 1), At(11, 2, 0)])).Time!;

        Assert.Equal((4, 4), (time.Days, time.Sessions));
        Assert.Equal(new DayInNumbers(new DateOnly(2026, 10, 5), 2_000), time.DayWithTheMostSteps);
        Assert.Equal([new MonthInNumbers(10, 4), new MonthInNumbers(11, 1)], time.Months);
    }

    [Fact]
    [Trait("Verifies", "Y26-004")]
    [Trait("Verifies", "Y26-025")]
    public void TheMarathonAndThePageTellTheSameDays()
    {
        var sixEvenings = Enumerable.Range(0, 60).Select(i => On(Slam).At(new DateTimeOffset(2026, 10, 1 + i / 10, 0, 0, 0, TimeSpan.Zero)
            .AddHours(i % 10 < 5 ? 23 : 25).AddMinutes(4 * (i % 5))).Build());

        var deck = DeckOf(new RecapPlayerBuilder().Played(sixEvenings).Passed(Slam));

        Assert.Equal(6, Assert.IsType<WhatHappened.TheMarathon>(deck.Year!.What).Days.Count);
        Assert.Equal((6, 6), (deck.Numbers!.Time!.Sessions, deck.Numbers.Time.Days));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void WithoutADateThereIsNoTimeAndAfterOneEveningNoLongestSession()
    {
        var undated = NumbersOf(new RecapPlayerBuilder().Played([On(Slam).WithoutADate()]));
        var oneEvening = NumbersOf(new RecapPlayerBuilder().Played([On(Slam)], MixEnum.Rise).Passed(Slam, mix: MixEnum.Rise)).Time!;

        Assert.Null(undated.Time);
        Assert.Equal(new TimeInNumbers(1, 1, 1) { Months = oneEvening.Months }, oneEvening);
        Assert.Empty(oneEvening.Months);
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void LevelsStandByTypeAndCoOpsInOneNumber()
    {
        var (half, coOp) = (A("Bamboo", level: 20, type: ChartType.HalfDouble), A("Slam", level: 3, type: ChartType.CoOp));

        var numbers = NumbersOf(new RecapPlayerBuilder().Played([On(A("Slam", level: 21)), On(A("Slam", level: 21)).Failed(), On(A("Slam", level: 9)), On(coOp), On(coOp)])
            .Played([On(half)], MixEnum.Rise).PlayedThisYearOn(MixEnum.Prime2, On(A("Slam", null, 7, ChartType.SinglePerformance)), On(A("Slam", null, 8, ChartType.DoublePerformance))));

        Assert.Equal([ChartType.Single, ChartType.Double, ChartType.HalfDouble], numbers.Levels.Keys.Order());
        Assert.Equal([(21, 2), (9, 1), (7, 1)], HighestFirst(numbers.Levels[ChartType.Single]));
        Assert.Equal((2, 14.333), (numbers.CoOps, Math.Round(numbers.AverageLevel()!.Value, 3)));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void AllScoresAddedUpGoPastWhatAnIntHolds()
    {
        var numbers = NumbersOf(new RecapPlayerBuilder().Played(Plays(2_200, _ => Slam).Select(play => play.Scoring(RecapPlay.PerfectScore)).InSessionsOf(50)));

        Assert.Equal((2_200_000_000L, 1_000_000, 2_200), (numbers.Points, numbers.AverageScore(), numbers.PerfectGames));
    }

    [Fact]
    [Trait("Verifies", "Y26-025")]
    public void NothingIsAveragedWhereNothingWasPassedAndOnlyCoOpsHaveNoLevel()
    {
        var numbers = NumbersOf(new RecapPlayerBuilder().Passed(Slam, mix: MixEnum.Phoenix)
            .Played([On(A("Slam", level: 2, type: ChartType.CoOp)).Failed()]));

        Assert.Equal((0, 1), (numbers.Passes, numbers.Fails()));
        Assert.Null(numbers.AverageScore());
        Assert.Null(numbers.AverageLevel());
    }

    [Fact]
    [Trait("Verifies", "Y26-001")]
    public void WhoKeptTheirScoresAndDeletedTheirPlaysHasNothingToCount()
    {
        Assert.Null(DeckOf(new RecapPlayerBuilder().Passed(Slam)).Numbers);
    }

    [Fact]
    [Trait("Verifies", "DECK-021")]
    [Trait("Verifies", "Y26-023")]
    public void WhoeverHasPlayedSinceTheMorningIsHeldAgainstTheStepsOthersHadThen()
    {
        var player = new RecapPlayerBuilder().Played([On(A("Napalm", 3_000))]).Build();
        var everybody = new EverybodyBuilder().With(SomebodyWith(2_000), SomebodyWith(2_500), SomebodyWith(4_000))
            .With(new RecapPlayerBuilder().WithId(player.Id).Played([On(A("Napalm", 100))]));

        Assert.Equal(50, player.DeckAfterTheMorningOf(everybody).Numbers!.PercentOfPlayersWithFewerSteps);
    }

    [Fact]
    [Trait("Verifies", "Y26-023")]
    [Trait("Verifies", "DECK-010")]
    public void ASecondAccountStandsInItsOwnPlaceAndCountsForNobody()
    {
        var first = SomebodyWith(1_200);
        var second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id).Played([On(Slam)]).Build();

        var recaps = new EverybodyBuilder().With(first, second, SomebodyWith(900)).WorkedOut().Recaps;

        Assert.Equal((50, 50), (recaps[first.Id].Deck.Numbers!.PercentOfPlayersWithFewerSteps, recaps[second.Id].Deck.Numbers!.PercentOfPlayersWithFewerSteps));
    }
}
