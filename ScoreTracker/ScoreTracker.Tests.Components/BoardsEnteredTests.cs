using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class BoardsEnteredTests : BuiltOnTestBase
{
    private const ChartType S = ChartType.Single;
    private const ChartType D = ChartType.Double;

    private static readonly DateTimeOffset Monday = At(8, 10, 12);

    private static Play Again(Chart chart) => new(chart.Id, ScoreEventClassification.Played);

    private void SomebodyWhoPlaysBoth() => Nights.Night(At(8, 1), [.. Nights.New(S, 20, 5), .. Nights.New(D, 20, 5)]);

    private Chart[] Charts(int many) => Enumerable.Range(0, many).Select(at => Chart(D, 20 - at, $"Weekly {at}")).ToArray();

    private Guid Played(DateTimeOffset night, params Chart[] charts) => Nights.Night(night, charts.Select(Again).ToArray());

    private void Enter(DateTimeOffset night, params int[] places)
    {
        var charts = places.Select((_, at) => Chart(D, 20, $"{night:d} {at}")).ToArray();
        Played(night, charts);
        foreach (var (chart, place) in charts.Zip(places)) Nights.Placed(chart, night.AddHours(1), place);
    }

    [Theory]
    [Trait("Verifies", "BUILTON-018")]
    [Trait("Verifies", "BUILTON-011")]
    [InlineData("1st on a Weekly Chart | The first one entered so far", "1st on the weekly D20.", "1st on a Weekly Chart", 1)]
    [InlineData("8th on a Weekly Chart | The first one entered so far", "8th on the weekly D20.", "8th on a Weekly Chart", 8)]
    [InlineData("1st on 1 of 2 Weekly Charts | The first ones entered so far", "1st on a Weekly Chart.", "1st on a Weekly Chart", 4, 1)]
    [InlineData("1st on all 2 Weekly Charts | The first ones entered so far", "1st on all 2 Weekly Charts.", "1st on 2 Weekly Charts", 1, 1)]
    [InlineData("LARGE 1st on 2 of 3 Weekly Charts | The first ones entered so far", "1st on 2 Weekly Charts.", "1st on 2 Weekly Charts", 1, 2, 1)]
    [InlineData("2 Weekly Charts | Best was 5th", "Weekly 0 D20 once more.", "Weekly 0 D20 again", 9, 5)]
    public void ACardSaysThePlacesOfTheSession(string card, string sentence, string news, params int[] places)
    {
        SomebodyWhoPlaysBoth();
        var charts = Charts(places.Length);
        Played(Monday, charts);
        foreach (var (chart, place) in charts.Zip(places)) Nights.Placed(chart, Monday.AddHours(1), place);

        Assert.Equal([card], Cards());
        Assert.StartsWith(sentence, Sentence(), StringComparison.Ordinal);
        Assert.Equal(news, News());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-018")]
    public void TheWeeksInARowEndAtOneWithoutAChartAndAChartOfTwoSessionsCountsOnce()
    {
        SomebodyWhoPlaysBoth();
        Enter(Monday, 1, 2);
        Enter(Monday.AddDays(14), 3);
        var twice = Chart(D, 21, "Twice");
        Played(Monday.AddDays(21), twice);
        Nights.Placed(twice, Monday.AddDays(21).AddHours(1), 4);
        Assert.Equal("4th on a Weekly Chart | 4 so far, 1st on 1 | 2 weeks in a row", Cards()[0]);

        Played(Monday.AddDays(23), twice);
        Nights.Placed(twice, Monday.AddDays(23).AddHours(1), 1);

        Assert.Equal("1st on a Weekly Chart | 4 so far, 1st on 2 | 2 weeks in a row", Cards()[0]);
        Assert.Equal("4th on a Weekly Chart | 4 so far, 1st on 1 | 2 weeks in a row", Cards(3)[0]);
        Assert.Equal("1st on 1 of 2 Weekly Charts | The first ones entered so far", Cards(1)[0]);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-018")]
    public void EveryEntryUpToThatWeekCountsAlsoOneNoSessionHolds()
    {
        SomebodyWhoPlaysBoth();
        foreach (var (weeksBefore, place) in new[] { (3, 4), (1, 1), (0, 2), (-1, 1) }) Typed(Monday.AddDays(-7 * weeksBefore), place);
        Enter(Monday, 6);

        Assert.Equal("6th on a Weekly Chart | 4 so far, 1st on 1 | 2 weeks in a row", Cards()[0]);
        Assert.Equal([(1, 0), (0, 0), (1, 1), (2, 0)], Assert.IsType<BuiltWeekly>(Read().Cards[0]).Weeks.Select(week => (week.Charts, week.Firsts)));

        Enter(Monday.AddDays(1), 9);
        Assert.Equal("6th on a Weekly Chart | 4 so far, 1st on 1 | 2 weeks in a row", Cards(1)[0]);

        void Typed(DateTimeOffset at, int place) => Nights.OnTheBoard(Chart(D, 19, $"Typed {place} {at:d}"), at, place);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-018")]
    public void ThePlaceIsTheOneTheSessionGotAndNotTheOneItHasNow()
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 20, "Overtaken");
        Played(Monday, chart);
        Nights.Placed(chart, Monday.AddMinutes(30), 2);
        Nights.Placed(chart, Monday.AddMinutes(40), 1, now: 3);

        Assert.StartsWith("1st on a Weekly Chart", Assert.Single(Cards()), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-021")]
    public void AChartsScoreIsTheOneThatEnteredAndNotABetterOneFromAnotherWeek()
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 20, "Over two weeks");
        Nights.Night(Monday, Again(chart).Scoring(971_000).On(Monday, Monday.AddDays(-3)), Again(chart).Scoring(955_000).On(Monday, Monday), Again(chart).Scoring(960_000).On(Monday, Monday.AddMinutes(10)));
        Nights.Placed(chart, Monday.AddHours(1), 2, score: 960_000);

        Assert.Equal(960_000, Assert.Single(Assert.IsType<BuiltWeekly>(Assert.Single(Read().Cards)).BestFirst).Best.Play.Score);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-022")]
    [Trait("Verifies", "HILITE-018")]
    public void APlaceBelongsToTheNewestSessionThatHeldAPlayOfTheChartWhenItWasTaken()
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 20, "Weekly");
        foreach (var day in new[] { 0, 1, 2 }) Played(Monday.AddDays(day), chart);
        Nights.Placed(chart, Monday.AddDays(1).AddHours(2), 3);

        Assert.Equal([0, 0, 1, 0], Enumerable.Range(0, 4).Select(at => Cards(at).Count(card => card.Contains("Weekly Chart", StringComparison.Ordinal))));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-022")]
    public void AnImportThatReadsAnOlderPlayAgainGivesThePlaceToTheSessionOfThatPlay()
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 21, "Read again");
        Played(Monday.AddDays(-2), chart);
        Played(Monday, Nights.Charts[0]);
        Nights.Placed(chart, Monday.AddHours(1), 2);

        Assert.StartsWith("2nd on a Weekly Chart", Assert.Single(Cards(1)), StringComparison.Ordinal);
        Assert.Empty(Cards());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-022")]
    [InlineData(false)]
    [InlineData(true)]
    public void AScoreThatWasTypedOntoTheBoardBelongsToNoSession(bool wasPlayedOnce)
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 20, "Typed");
        Nights.Night(Monday, wasPlayedOnce ? Again(chart).Scoring(931_000) : Again(Nights.Charts[0]));
        Nights.Placed(chart, Monday.AddHours(1), 1, score: 981_000);

        Assert.Empty(Cards());
        Assert.Empty(Facts());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-019")]
    [InlineData(1, 3, false, "Daily Step | Earendel D21 | 1st of 3", "1st of 3 on the Daily Step, Earendel.")]
    [InlineData(1, 1, false, "Daily Step | Earendel D21 | 1st of 1", null)]
    [InlineData(2, 9, false, "Daily Step | Earendel D21 | 2nd of 9", null)]
    [InlineData(1, 3, true, "Daily Step | Earendel D21, where the lowest pass won | 1st of 3", "1st of 3 on the Daily Step, Earendel.")]
    public void ADailyStepHasACardWithItsChartAndPlace(int place, int players, bool isLimbo, string card, string? sentence)
    {
        SomebodyWhoPlaysBoth();
        var chart = Chart(D, 21, "Earendel");
        Played(Monday, chart);
        Nights.OnTheDay(chart, Monday, place, players, isLimbo);

        Assert.Equal([card], Cards());
        Assert.Equal(sentence ?? "Earendel D21 once more.", Sentence());
        Assert.Equal(sentence == null ? "Earendel D21 again" : "Daily Step", News());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-019")]
    [Trait("Verifies", "BUILTON-022")]
    public void ADailyStepBelongsToTheNewestSessionThatPlayedItsChartOnItsDay()
    {
        SomebodyWhoPlaysBoth();
        var (first, second) = (Chart(D, 21, "INVASION"), Chart(D, 20, "Overblow"));
        Played(Monday, first);
        Played(Monday.AddDays(1), second);
        Played(Monday.AddDays(2), second);
        Played(Monday.AddDays(2).AddHours(1), second);
        Played(Monday.AddDays(3), second);
        Nights.OnTheDay(first, Monday, 1, 1);
        Nights.OnTheDay(second, Monday.AddDays(2), 1, 2);
        Nights.OnTheDay(Chart(D, 19, "Typed by hand"), Monday.AddDays(3), 1, 4);

        Assert.Equal([1, 0, 0, 1, 0], Enumerable.Range(1, 5).Select(at => Cards(at).Length));
        Assert.Equal("Daily Step | Overblow D20. 2 so far | 1st of 2", Cards(4)[0]);

        Nights.OnTheDay(Chart(D, 19, "Typed earlier"), Monday.AddDays(-3), 2, 4);
        Assert.Equal("Daily Step | Overblow D20. 3 so far | 1st of 2", Cards(4)[0]);
        Assert.Equal(2, Assert.IsType<BuiltDaily>(Read(4).Cards[0]).SoFar.Count);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-019")]
    public void OfTwoDailyStepsInOneSessionTheBetterPlaceIsOnTheCard()
    {
        SomebodyWhoPlaysBoth();
        var (won, later) = (Chart(D, 21, "Won"), Chart(D, 20, "Later"));
        Nights.Night(Monday, Again(won).On(Monday, Monday), Again(later).On(Monday, Monday.AddDays(1)));
        Nights.OnTheDay(won, Monday, 1, 3);
        Nights.OnTheDay(later, Monday.AddDays(1), 2, 3);

        Assert.Equal(["Daily Step | Won D21. 2 so far | 1st of 3"], Cards());
        Assert.Equal(["Daily Step, 1st of 3"], Facts());
    }

    [Theory]
    [Trait("Verifies", "BUILTON-020")]
    [Trait("Verifies", "BUILTON-011")]
    [InlineData(14_300, 14_641, "[P.B] GOLD Hardmode | 14,641 rating, +341. 359 to go | 86% from 72%", null, "Hardmode +341")]
    [InlineData(9_216, 10_185.4, "[P.B] BRONZE Hardmode | 10,185 rating, +969. Next, SILVER: 7%, 2,315 to go | Passed", "[P.B] BRONZE is complete in Hardmode.", "Hardmode +969")]
    [InlineData(9_900, 12_510, "[P.B] SILVER Hardmode | 12,510 rating, +2,610. Next, GOLD: 2,490 to go | Passed", "[P.B] SILVER is complete in Hardmode.", "Hardmode +2,610")]
    [InlineData(19_990, 20_010, "ABYSS ABSOLUTE Hardmode | 20,010 rating, +20. | Passed", "ABYSS ABSOLUTE is complete in Hardmode.", "Hardmode +20")]
    [InlineData(14_300, 14_300.004, null, null, null)]
    public void HardmodeClimbsItsOwnLadder(double from, double to, string? card, string? sentence, string? news)
    {
        SomebodyWhoPlaysBoth();
        Nights.Moved(Played(Monday, Nights.Charts[0]), MilestoneKind.HardmodePumbilityGain, from, to);

        Assert.Equal(card == null ? null : $"LARGE {card}", Cards().SingleOrDefault());
        Assert.Equal(sentence ?? "A Song S20 once more.", Sentence());
        Assert.Equal(news ?? "A Song S20 again", News());
    }

    [Fact]
    [Trait("Verifies", "BUILTON-020")]
    public void APoolThatWasPricedLowerInBetweenClimbsOnFromThere()
    {
        SomebodyWhoPlaysBoth();
        Nights.Moved(Played(Monday, Nights.Charts[0]), MilestoneKind.HardmodePumbilityGain, 0, 10_100);
        Played(Monday.AddDays(1), Nights.Charts[0]);
        Nights.Moved(Played(Monday.AddDays(8), Nights.Charts[0]), MilestoneKind.HardmodePumbilityGain, 8_000, 8_600);

        Assert.Equal(["LARGE [P.B] BRONZE Hardmode | 8,600 rating, +600. 1,400 to go | 86% from 80%"], Cards());
        Assert.Equal([(0, 10_100), (10_100, 10_100), (8_000, 8_600)], Assert.IsType<BuiltHardmode>(Read().Cards[0]).Steps.Select(step => (step.Before, step.After)));
    }

    [Theory]
    [Trait("Verifies", "BUILTON-002")]
    [InlineData(17_620, "[D] ADVANCED LV.10", "3 Weekly Charts", "[P.B] BRONZE", "Daily Step", "SCROOGE Completed")]
    [InlineData(17_410.2, "3 Weekly Charts", "[P.B] BRONZE", "Daily Step", "SCROOGE Completed")]
    public void WhatItWasEnteredInLeadsOnlyWhereNothingElseHasAPast(double doubles, params string[] titles)
    {
        SomebodyWhoPlaysBoth();
        Doubles(Nights.Night(At(8, 5), Again(Nights.Charts[0])), 17_300, 17_410);
        var weekly = Charts(3);
        var night = Nights.Night(Monday, weekly.Select(Again).ToArray());
        foreach (var chart in weekly) Nights.Placed(chart, Monday.AddHours(1), 6);
        Nights.OnTheDay(weekly[0], Monday, 2, 3);
        Nights.Moved(night, MilestoneKind.HardmodePumbilityGain, 5_000, 5_300);
        Doubles(night, 17_410, doubles);
        Completed(night, "SCROOGE");

        Assert.Equal(titles.Select((title, at) => at == 0 ? $"LARGE {title}" : title), Cards().Select(card => card.Split(" | ")[0].Replace(" Hardmode", "")));
    }

    [Theory]
    [Trait("Verifies", "SESSION-026")]
    [InlineData("1 Weekly Chart, 1st", 1)]
    [InlineData("1 Weekly Chart", 2)]
    [InlineData("2 Weekly Charts", 2, 3)]
    [InlineData("2 Weekly Charts, 1st on all", 1, 1)]
    [InlineData("3 Weekly Charts, 1st on 2", 1, 1, 7)]
    public void TheHeadlineIsFollowedByHowManyWeeklyChartsAndHowManyFirsts(string says, params int[] places)
    {
        SomebodyWhoPlaysBoth();
        Assert.Empty(Facts());

        Enter(Monday, places);

        Assert.Equal([says], Facts());
    }

    private string[] Facts()
    {
        var (_, _, _, words, session) = Read();
        return words.WhatItWasEnteredIn(session).Select(fact => string.Format(fact.Words, fact.Many)).ToArray();
    }
}
