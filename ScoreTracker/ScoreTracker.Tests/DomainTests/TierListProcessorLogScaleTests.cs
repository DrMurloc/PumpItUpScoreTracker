using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class TierListProcessorLogScaleTests
{
    private static Dictionary<Guid, int> MeasuredFolder(out Guid mostPooled, out Guid leastPooled)
    {
        var counts = new Dictionary<Guid, int>();
        void Add(int howMany, int from, int to)
        {
            for (var i = 0; i < howMany; i++)
                counts[Guid.NewGuid()] = howMany == 1 ? from : from + (to - from) * i / (howMany - 1);
        }

        mostPooled = Guid.NewGuid();
        counts[mostPooled] = 175;
        Add(7, 163, 101);
        Add(13, 86, 53);
        Add(21, 50, 29);
        Add(41, 28, 8);
        Add(20, 7, 4);
        Add(13, 3, 2);
        Add(9, 1, 1);
        leastPooled = Guid.NewGuid();
        counts[leastPooled] = 1;
        Add(9, 0, 0);
        return counts;
    }

    [Fact]
    public void RawCountsStrandTheTwoHardestTiersAndTheLogScaleDoesNot()
    {
        var counts = MeasuredFolder(out _, out _);

        var raw = TierListProcessor.ProcessIntoTierList("Raw", counts).ToArray();
        var logged = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts).ToArray();

        Assert.DoesNotContain(raw, e => e.Category == TierListCategory.Underrated);
        Assert.Contains(logged, e => e.Category == TierListCategory.Underrated);
        Assert.Contains(logged, e => e.Category == TierListCategory.VeryHard);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-004")]
    public void EveryTierIsReachableOnTheLogScale()
    {
        var counts = MeasuredFolder(out _, out _);

        var byCategory = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts)
            .GroupBy(e => e.Category).ToDictionary(g => g.Key, g => g.Count());

        for (var category = TierListCategory.Overrated; category <= TierListCategory.Underrated; category++)
            Assert.True(byCategory.ContainsKey(category), $"{category} came out empty");
    }

    [Fact]
    public void TheLogScaleChangesNoOrdering()
    {
        var counts = MeasuredFolder(out _, out _);

        var byCount = counts.OrderBy(kv => kv.Value).Select(kv => kv.Key).ToArray();
        var logged = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts)
            .OrderBy(e => e.Order).Select(e => e.ChartId).ToArray();

        Assert.Equal(byCount, logged);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-004")]
    public void TheMostPooledChartOutranksTheLeastPooledOne()
    {
        var counts = MeasuredFolder(out var mostPooled, out var leastPooled);

        var logged = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts)
            .ToDictionary(e => e.ChartId, e => e.Category);

        Assert.True(logged[mostPooled] < logged[leastPooled],
            $"175 peers came out {logged[mostPooled]}, 1 peer came out {logged[leastPooled]}");
    }

    [Fact]
    [Trait("Verifies", "PMBTL-004")]
    public void ChartsNoPoolHoldsAreUnrecordedAndDoNotMoveTheOtherBands()
    {
        var counts = MeasuredFolder(out _, out _);
        var rated = counts.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value);

        var withZeros = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts)
            .ToDictionary(e => e.ChartId, e => e.Category);
        var withoutZeros = TierListProcessor.ProcessIntoLogScaledTierList("Logged", rated)
            .ToDictionary(e => e.ChartId, e => e.Category);

        Assert.Equal(9, withZeros.Count(kv => kv.Value == TierListCategory.Unrecorded));
        foreach (var chartId in rated.Keys)
            Assert.Equal(withoutZeros[chartId], withZeros[chartId]);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-004")]
    public void AFolderNobodyPoolsIsEntirelyUnrecorded()
    {
        var counts = new Dictionary<Guid, int>
            { [Guid.NewGuid()] = 0, [Guid.NewGuid()] = 0 };

        var logged = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts).ToArray();

        Assert.All(logged, e => Assert.Equal(TierListCategory.Unrecorded, e.Category));
    }

    [Fact]
    [Trait("Verifies", "PMBTL-004")]
    public void TwoChartsWithTheSameCountBothLandInTheTopTier()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var counts = new Dictionary<Guid, int> { [first] = 1, [second] = 1, [Guid.NewGuid()] = 0 };

        var logged = TierListProcessor.ProcessIntoLogScaledTierList("Logged", counts)
            .ToDictionary(e => e.ChartId, e => e.Category);

        Assert.Equal(TierListCategory.Overrated, logged[first]);
        Assert.Equal(TierListCategory.Overrated, logged[second]);
    }

    [Fact]
    [Trait("Verifies", "PMBTL-004")]
    public void AnEmptyFolderProducesNoEntries()
    {
        Assert.Empty(TierListProcessor.ProcessIntoLogScaledTierList("Logged", new Dictionary<Guid, int>()));
    }
}
