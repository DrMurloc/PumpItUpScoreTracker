using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Domain.Year2026;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.DomainTests.Year2026;

public sealed class WhoTheyPlayWithTests
{
    private static readonly DateTimeOffset Evening = AMadeUpYear.AMondayEvening;
    private static readonly Chart[] Charts = AMadeUpYear.Charts(60, 17);

    private static RecapPlayerBuilder Playing(int plays)
    {
        return new RecapPlayerBuilder().Played(AMadeUpYear.Plays(plays, i => Charts[i % 60]).InSessionsOf(1000));
    }

    private static RecapPlayer Beside(int from, int songs, int secondsLater = 1)
    {
        return new RecapPlayerBuilder().Played(Enumerable.Range(from, songs).Select(i => new RecapPlayBuilder()
            .On(Charts[i % 60]).At(Evening.AddMinutes(4 * i).AddSeconds(secondsLater)).Build()));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-022")]
    [InlineData(5, true)]
    [InlineData(4, false)]
    public void EverybodysPlayerTwoHasFivePartnersOfThreeSongsEach(int partners, bool isEarned)
    {
        var others = Enumerable.Range(0, partners).Select(i => Beside(3 * i, 3, i % 3 - 1)).Append(Beside(20, 2))
            .ToArray();

        Assert.Equal(new MeasuredBadge(partners, isEarned),
            Badge2026.EverybodysPlayerTwo.Measured(Playing(50), others));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-022")]
    [InlineData(50, 10, .2, true)]
    [InlineData(50, 9, .18, false)]
    [InlineData(406, 81, .2, true)]
    [InlineData(406, 80, .197, false)]
    [InlineData(50, 2, 0, false)]
    public void JoinedAtTheBarIsAFifthOfThePlaysWithOnePersonToATenthOfAPercent(int plays, int together, double share,
        bool isEarned)
    {
        Assert.Equal(new MeasuredBadge(share, isEarned),
            Badge2026.JoinedAtTheBar.Measured(Playing(plays), Beside(0, together), Beside(0, 1)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-022")]
    [InlineData("Do the Dance", "Do the Dance", 0, 1)]
    [InlineData("Do the Dance", "Do the Dance", 1, 1)]
    [InlineData("Do the Dance", "Do the Dance", -1, 1)]
    [InlineData("Do the Dance", "Do the Dance", 2, 0)]
    [InlineData("Do the Dance", "Do the Dance - SHORT CUT -", 0, 0)]
    public void TogetherIsTheSameSongAtMostOneSecondApartOnAnyOfItsCharts(string song, string other, int secondsLater,
        int times)
    {
        var chart = new ChartBuilder().WithSongName(song).WithLevel(8).Build();
        var partner = new RecapPlayerBuilder().Played(new ChartBuilder().WithSongName(other).WithType(ChartType.Double).WithLevel(18).Build(),
            Evening.AddSeconds(secondsLater)).Build();
        var together = new EverybodyBuilder().WithCharts(chart).With(partner).Build().Crowd.Together;

        Assert.Equal(times, together.SongsWithEachOther(Guid.NewGuid(), [new RecapPlayBuilder().On(chart).At(Evening).Build()])[partner.Id].Count());
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-022")]
    [Trait("Verifies", "DECK-010")]
    public void NobodyPlaysTogetherWithThemselfNorWithTheirSecondAccount()
    {
        var first = Playing(60).Build();
        var second = new RecapPlayerBuilder().AsSecondAccountOf(first.Id)
            .Played(first.Scores.Mixes[MixEnum.Phoenix2].Plays.Take(55)).Build();

        foreach (var badge in new[] { Badge2026.JoinedAtTheBar, Badge2026.EverybodysPlayerTwo })
        {
            Assert.Equal(new MeasuredBadge(0, false), badge.Measured(first, second));
            Assert.Equal(new MeasuredBadge(0, false), badge.Measured(second, first));
        }
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-022")]
    [Trait("Verifies", "Y26FEAT-010")]
    public void OnlyPlaysFromOfficialImportsAreTogetherOnEitherSide()
    {
        var play = new RecapPlayBuilder().On(Charts[0]).At(Evening).Build();
        var sent = play with { IsFromAnImport = false };
        var (importing, sending) = (new RecapPlayerBuilder().Played([play]).Build(), new RecapPlayerBuilder().Played([sent]).Build());
        var together = new EverybodyBuilder().WithCharts(Charts).With(importing, sending).Build().Crowd.Together;

        Assert.Equal([importing.Id], together.OthersAtTheSameMoment(Guid.NewGuid(), play).Select(other => other.Person));
        Assert.Empty(together.OthersAtTheSameMoment(sending.Id, sent));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-022")]
    public void ItTakesFiftyDatedPlays()
    {
        var typed = AMadeUpYear.Plays(20, i => Charts[i]).Select(play => play.WithoutADate()).InSessionsOf(100);

        Assert.Null(Badge2026.JoinedAtTheBar.Measured(Playing(49).Played(typed), Beside(0, 40)));
        Assert.Null(Badge2026.EverybodysPlayerTwo.Measured(Playing(49).Played(typed), Beside(0, 40)));
    }

    [Theory]
    [Trait("Verifies", "Y26BADGE-023")]
    [InlineData(3, 2, 0, 1, true, false)]
    [InlineData(2, 3, 0, -1, false, true)]
    [InlineData(4, 4, 1, 0, false, false)]
    public void TheSideThatWinsMoreChartsPassedBothWaysHasTheBadge(int feet, int hands, int ties, int feetWinBy,
        bool isFeet, bool isHands)
    {
        var player = BothWays(feet, hands, ties);

        Assert.Equal(new MeasuredBadge(feetWinBy, isFeet), Badge2026.FeetFirst.Measured(player));
        Assert.Equal(new MeasuredBadge(-feetWinBy, isHands), Badge2026.LookNoFeet.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-023")]
    public void FeetAndHandsTakeFiveChartsPassedBothWays()
    {
        Assert.Null(Badge2026.FeetFirst.Measured(BothWays(4, 0, 0)));
        Assert.Null(Badge2026.LookNoFeet.Measured(BothWays(0, 4, 0)));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-023")]
    public void TheBetterOfTheTwoPadScoresMeetsTheBetterOfTheTwoKeyboardOnes()
    {
        var player = Charts.Take(5).Aggregate(new RecapPlayerBuilder(), (builder, chart) => builder
            .Passed(chart, 900_000, MixEnum.Phoenix).Passed(chart, 970_000)
            .Passed(chart, 980_000, MixEnum.Rise).Passed(chart, 910_000, MixEnum.RiseArcade));

        Assert.Equal(new MeasuredBadge(5, true), Badge2026.LookNoFeet.Measured(player));
    }

    [Fact]
    [Trait("Verifies", "Y26BADGE-023")]
    [Trait("Verifies", "Y26BADGE-001")]
    public void NoOtherBadgeCountsWhatWasPlayedOnRise()
    {
        var player = new RecapPlayerBuilder().Played(AMadeUpYear.Plays(80, i => Charts[i % 60]).InSessionsOf(20),
            MixEnum.Rise).Build();

        var year = new PlayersYear(player, new EverybodyBuilder().With(player).Build().Crowd);
        Assert.All(Badges.All.Keys, badge => Assert.Null(year.Measured(badge)));
    }

    private static RecapPlayer BothWays(int feet, int hands, int ties)
    {
        return Charts.Take(feet + hands + ties).Select((chart, i) => (chart, i)).Aggregate(new RecapPlayerBuilder(),
            (builder, passed) => builder.Passed(passed.chart, passed.i < feet ? 980_000 : 950_000)
                .Passed(passed.chart, passed.i >= feet && passed.i < feet + hands ? 960_000 : 950_000, MixEnum.Rise));
    }
}
