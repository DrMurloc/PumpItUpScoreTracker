using System;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class WeeklyChartSuggestionPolicyTests
{
    private static WeeklyTournamentEntry Entry(int score, bool isBroken = false)
    {
        return new WeeklyTournamentEntry(Guid.NewGuid(), Guid.NewGuid(), score, PhoenixPlate.SuperbGame,
            isBroken, null, 20.0);
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public void ProcessIntoPlacesAscendingRanksLowestPassingFirst()
    {
        var low = Entry(720_000);
        var mid = Entry(850_000);
        var high = Entry(990_000);

        var places = WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(new[] { high, low, mid })
            .ToDictionary(p => p.Item2, p => p.Item1);

        Assert.Equal(1, places[low]);
        Assert.Equal(2, places[mid]);
        Assert.Equal(3, places[high]);
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public void ProcessIntoPlacesAscendingExcludesBrokenRuns()
    {
        var brokenLower = Entry(600_000, isBroken: true);
        var passing = Entry(910_000);

        var result = WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(new[] { brokenLower, passing })
            .ToArray();

        Assert.Single(result);
        Assert.Equal((1, passing), result[0]);
    }

    [Fact]
    [Trait("Verifies", "DAILY-005")]
    public void ProcessIntoPlacesAscendingSharesPlaceOnTiesThenJumps()
    {
        var tieA = Entry(800_000);
        var tieB = Entry(800_000);
        var higher = Entry(900_000);

        var places = WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(new[] { higher, tieA, tieB })
            .ToArray();

        Assert.Equal(1, places.Single(p => p.Item2 == tieA).Item1);
        Assert.Equal(1, places.Single(p => p.Item2 == tieB).Item1);
        Assert.Equal(3, places.Single(p => p.Item2 == higher).Item1);
    }

    [Fact]
    public void ProcessIntoPlacesAscendingReturnsEmptyWhenAllBroken()
    {
        var result = WeeklyChartSuggestionPolicy.ProcessIntoPlacesAscending(
            new[] { Entry(500_000, isBroken: true), Entry(700_000, isBroken: true) });

        Assert.Empty(result);
    }

    [Theory]
    [InlineData(19.0, true)]
    [InlineData(18.99, false)]
    [InlineData(22.9, true)]
    [InlineData(23.0, false)]
    [InlineData(20.0, true)]
    [Trait("Verifies", "WEEKLY-027")]
    public void WithinRangeBandIsFloorOfLevelMinusOneToPlusTwo(double competitiveLevel, bool expected)
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();

        Assert.Equal(expected, WeeklyChartSuggestionPolicy.IsWithinRange(chart, competitiveLevel));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-027")]
    public void CoOpChartsAreAlwaysWithinRange()
    {
        var coOp = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();

        Assert.True(WeeklyChartSuggestionPolicy.IsWithinRange(coOp, 5.0));
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-027")]
    public void SuggestedChartsUseTheSameBandPerChartType()
    {
        var single18 = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build();
        var double18 = new ChartBuilder().WithType(ChartType.Double).WithLevel(18).Build();
        var single24 = new ChartBuilder().WithType(ChartType.Single).WithLevel(24).Build();

        var suggested = WeeklyChartSuggestionPolicy.GetSuggestedCharts(
            new[] { single18, double18, single24 }, doublesCompetitive: 16.0, singlesCompetitive: 19.0).ToArray();

        Assert.Contains(single18, suggested);
        Assert.DoesNotContain(double18, suggested);
        Assert.DoesNotContain(single24, suggested);
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-027")]
    [InlineData(ChartType.Single, 19.0, 12.0, true)]
    [InlineData(ChartType.Single, 18.9, 20.0, false)]
    [InlineData(ChartType.Double, 12.0, 22.9, true)]
    [InlineData(ChartType.HalfDouble, 20.0, 23.0, false)]
    [InlineData(ChartType.CoOp, 10.0, 10.0, true)]
    [InlineData(ChartType.Single, 14.0, 8.0, true)]
    [InlineData(ChartType.Single, 9.9, 25.0, true)]
    public void AChartSuitsWhoeverHasBothLevelsAndTheRightOneInItsBandAndAnybodyElse(ChartType type, double singles, double doubles, bool suits)
    {
        var chart = new ChartBuilder().WithType(type).WithLevel(20).Build();

        Assert.Equal(suits, WeeklyChartSuggestionPolicy.Suits(chart, doubles, singles));
    }
}
