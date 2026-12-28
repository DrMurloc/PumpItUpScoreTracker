using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class DrawPlanTests
{
    private static readonly FilterLevel S20 = new(ChartTypeCategory.Single, 20);
    private static readonly FilterLevel S21 = new(ChartTypeCategory.Single, 21);
    private static readonly FilterLevel D20 = new(ChartTypeCategory.Double, 20);

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    [Trait("Verifies", "DRAWPLAN-001")]
    public void ABucketDealsOneToThirtyCards(int cards)
    {
        Assert.Throws<RandomizerException>(() => DrawBucket.From(1, cards, "level = S20"));
        Assert.Throws<RandomizerException>(() => DrawBucket.From(1, 3, "level = S20").WithCards(cards));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-001")]
    public void ABucketHasOneEachOrOddsNeverBothAndItsPartsGoFromOneToNinetyNine()
    {
        Assert.Throws<RandomizerException>(() => DrawBucket.From(1, 2, "level between S20-S21", true, Odds((S20, 1), (S21, 3))));
        Assert.Throws<RandomizerException>(() => DrawBucket.From(1, 2, "level between S20-S21", odds: Odds((S20, 0), (S21, 3))));
        Assert.Throws<RandomizerException>(() => DrawBucket.From(1, 2, "level between S20-S21", odds: Odds((S20, 1), (S21, 100))));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-001")]
    public void APlanHoldsOneToThirtyBucketsEachWithANumberOfItsOwn()
    {
        Assert.Throws<RandomizerException>(() => DrawPlan.From([]));
        Assert.Throws<RandomizerException>(() => DrawPlan.From(Enumerable.Range(1, 31).Select(i => DrawBucket.From(i, 1, ""))));
        Assert.Throws<RandomizerException>(() => DrawPlan.From([DrawBucket.From(1, 1, ""), DrawBucket.From(1, 2, "")]));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-001")]
    public void WhereNobodyHasSaidAPlanIsShuffledWithOneChartPerSong()
    {
        var plan = DrawPlan.From([DrawBucket.From(1, 3, "")]);

        Assert.Equal((DrawOrder.Shuffled, true, false), (plan.Order, plan.OneChartPerSong, plan.ChartsCanComeTwice));
        Assert.Equal((false, null), (plan.Buckets[0].OneEach, plan.Buckets[0].Odds));
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-001")]
    [Trait("Verifies", "DRAWPLAN-003")]
    public void WithOneEachTheNumberFollowsTheLevelsAndGoesOffWithFewerThanTwoOrMoreThanThirty()
    {
        var bucket = DrawBucket.From(1, 5, "level between S20-S21", true);

        Assert.Equal((3, true), Look(bucket.Asking("level in (S20-S21, D20)", [S20, S21, D20])));
        Assert.Equal((5, false), Look(bucket.Asking("level = S20", [S20])));
        Assert.Equal((5, false), Look(bucket.Asking("passed = false", [])));
        Assert.Equal((5, false), Look(bucket.Asking("level <= 16", Enumerable.Range(1, 16)
            .SelectMany(i => new[] { S20 with { Number = i }, D20 with { Number = i } }).ToArray())));
        return;

        static (int, bool) Look(DrawBucket one)
        {
            return (one.Cards, one.OneEach);
        }
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-004")]
    public void ALevelThatJoinsTheFilterLaterHasOnePart()
    {
        var bucket = DrawBucket.From(1, 2, "level between S20-S21", odds: Odds((S20, 4), (S21, 3)));

        Assert.Equal(Odds((S21, 3), (D20, 1)), bucket.Asking("level in (S21, D20)", [S21, D20]).Odds);
        Assert.Null(bucket.Asking("level = S21", [S21]).Odds);
    }

    [Fact]
    [Trait("Verifies", "DRAWPLAN-006")]
    public void ChartsThatCanComeTwiceAndOneChartPerSongTurnEachOtherOff()
    {
        var plan = DrawPlan.From([DrawBucket.From(1, 3, "")]);

        var twice = plan.WithChartsThatCanComeTwice(true);
        Assert.Equal((false, true), (twice.OneChartPerSong, twice.ChartsCanComeTwice));
        Assert.Equal(plan, twice.WithOneChartPerSong(true));
        Assert.Throws<RandomizerException>(() => DrawPlan.From(plan.Buckets, oneChartPerSong: true, chartsCanComeTwice: true));
    }

    private static Dictionary<FilterLevel, int> Odds(params (FilterLevel Level, int Parts)[] levels)
    {
        return levels.ToDictionary(level => level.Level, level => level.Parts);
    }
}
