using System;
using System.Linq;
using ScoreTracker.PlayerProgress.Domain;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class HotStreakPolicyTests
{
    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public void EmptyPoolMeansNoGate()
    {
        Assert.Equal(1, HotStreakPolicy.PushFloor(Array.Empty<int>()));
    }

    [Fact]
    public void SingleChartPoolFloorsAtThatChart()
    {
        Assert.Equal(22, HotStreakPolicy.PushFloor(new[] { 22 }));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public void QuarterRankIsNearestRankNotInterpolated()
    {
        Assert.Equal(20, HotStreakPolicy.PushFloor(new[] { 22, 20, 21, 20 }));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public void AQuarterOfLowOutliersDoesNotDragTheFloorBelowTheBulk()
    {
        var pool = Enumerable.Repeat(18, 12).Concat(Enumerable.Repeat(22, 38)).ToArray();

        Assert.Equal(22, HotStreakPolicy.PushFloor(pool));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public void UnsortedInputIsSortedBeforeRanking()
    {
        Assert.Equal(18, HotStreakPolicy.PushFloor(new[] { 22, 18, 20, 19 }));
    }
}
