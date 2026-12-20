using System.Collections.Generic;
using System.Linq;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class BoardPoolCheckTests
{
    private static IEnumerable<(int Level, int Score)> Fifty(int level, int score)
    {
        return Enumerable.Range(0, 50).Select(_ => (level, score));
    }

    [Fact]
    public void TheToleranceIsTheWholePlateBonusOfAPoolOfPerfectGamedTwentyFives()
    {
        var pg = BoardPoolCheck.Rebuild(ChartType.Double, Fifty(25, 1_000_000));
        var noPlate = 50 * 260 * 1.50;

        Assert.Equal(260d, pg - noPlate, 6);
        Assert.Equal(BoardPoolCheck.Tolerance, 50 * 270 * 0.020, 6);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public void APoolShortByLessThanThePlateBandIsBelieved()
    {
        var rebuilt = BoardPoolCheck.Rebuild(ChartType.Double, Fifty(25, 1_000_000));

        Assert.True(BoardPoolCheck.Confirms(rebuilt, rebuilt + BoardPoolCheck.Tolerance));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public void APoolShortByMoreThanThePlateBandIsNot()
    {
        var rebuilt = BoardPoolCheck.Rebuild(ChartType.Double, Fifty(25, 1_000_000));

        Assert.False(BoardPoolCheck.Confirms(rebuilt, rebuilt + BoardPoolCheck.Tolerance + 0.01));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public void ARebuildThatOvershootsIsBelieved()
    {
        Assert.True(BoardPoolCheck.Confirms(19_000, 18_000));
    }

    [Fact]
    public void FewerThanFiftyChartsCannotReachAFullPool()
    {
        var six = BoardPoolCheck.Rebuild(ChartType.Double, Fifty(25, 1_000_000).Take(6));

        Assert.False(BoardPoolCheck.Confirms(six, 19_000));
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public void OnlyTheBestFiftyCount()
    {
        var fifty = BoardPoolCheck.Rebuild(ChartType.Single, Fifty(25, 1_000_000));
        var fiftyPlusChaff = BoardPoolCheck.Rebuild(ChartType.Single,
            Fifty(25, 1_000_000).Concat(Fifty(12, 900_000)));

        Assert.Equal(fifty, fiftyPlusChaff, 6);
    }

    [Fact]
    [Trait("Verifies", "RANKINGS-020")]
    public void AChartWorthNothingNeverOccupiesASlot()
    {
        Assert.Equal(0d, BoardPoolCheck.Rebuild(ChartType.Single, Fifty(9, 1_000_000)), 6);
    }
}
