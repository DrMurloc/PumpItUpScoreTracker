using System;
using System.Linq;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class HardmodeCutTests
{
    [Theory]
    [InlineData(170, 0, 25)]
    [InlineData(107, 0, 25)]
    [InlineData(66, 0, 16)]
    [InlineData(27, 0, 6)]
    [InlineData(13, 0, 3)]
    [Trait("Verifies", "HMLIST-005")]
    public void TheCutIsTwentyFiveOrAQuarterWhicheverIsFewer(int folderSize, int unheld, int expected)
    {
        Assert.Equal(expected, HardmodeCut.CutSize(folderSize, unheld));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(1)]
    [Trait("Verifies", "HMLIST-005")]
    public void AFolderOfFourOrFewerGivesUpAtLeastOne(int folderSize)
    {
        Assert.Equal(1, HardmodeCut.CutSize(folderSize, 0));
    }

    [Theory]
    [InlineData(4, 4, 4)]
    [InlineData(4, 2, 2)]
    [InlineData(4, 0, 1)]
    [InlineData(2, 2, 2)]
    [InlineData(1, 1, 1)]
    [Trait("Verifies", "HMLIST-005")]
    public void ATinyFolderNobodyHoldsIsNotCappedAtOne(int folderSize, int unheld, int expected)
    {
        Assert.Equal(expected, HardmodeCut.CutSize(folderSize, unheld));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-005")]
    public void EveryUnheldChartQualifiesEvenWhenThereAreMoreThanTheCut()
    {
        Assert.Equal(83, HardmodeCut.CutSize(118, 83));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-005")]
    public void TheCutNeverExceedsTheFolder()
    {
        Assert.Equal(30, HardmodeCut.CutSize(30, 40));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-005")]
    public void AnEmptyFolderGivesUpNothing()
    {
        Assert.Equal(0, HardmodeCut.CutSize(0, 0));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-003")]
    public void SlotOneIsWorthFiftyAndSlotFiftyIsWorthOne()
    {
        Assert.Equal(50, HardmodeCut.SlotWeight(1));
        Assert.Equal(1, HardmodeCut.SlotWeight(50));
        Assert.Equal(26, HardmodeCut.SlotWeight(25));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-004")]
    public void TheRarestChartComesFirst()
    {
        var ordered = HardmodeCut.InCutOrder(new[]
        {
            Candidate("Popular", points: 900, holders: 40),
            Candidate("Nobody", points: 0, holders: 0),
            Candidate("Middling", points: 300, holders: 12)
        });

        Assert.Equal(new[] { "Nobody", "Middling", "Popular" }, ordered.Select(c => c.Name));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-004")]
    public void TiedChartsBreakOnScoringLevelDescendingThenName()
    {
        var ordered = HardmodeCut.InCutOrder(new[]
        {
            Candidate("Paradoxx", points: 0, holders: 0, scoringLevel: 25.8),
            Candidate("1948", points: 0, holders: 0, scoringLevel: 26.6),
            Candidate("Another", points: 0, holders: 0, scoringLevel: 26.6)
        });

        Assert.Equal(new[] { "1948", "Another", "Paradoxx" }, ordered.Select(c => c.Name));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-004")]
    public void AMissingScoringLevelFallsBackToTheChartLevelRatherThanSortingLast()
    {
        var ordered = HardmodeCut.InCutOrder(new[]
        {
            Candidate("Rated low", points: 0, holders: 0, scoringLevel: 20.1, level: 26),
            Candidate("Unrated", points: 0, holders: 0, scoringLevel: null, level: 26)
        });

        Assert.Equal(new[] { "Unrated", "Rated low" }, ordered.Select(c => c.Name));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-005")]
    public void QualifyingTakesTheCutFromTheOrderedFolder()
    {
        var folder = Enumerable.Range(0, 8)
            .Select(i => Candidate($"Chart {i:00}", points: i * 100, holders: i))
            .ToArray();

        var qualifying = HardmodeCut.Qualifying(folder);

        Assert.Equal(new[] { "Chart 00", "Chart 01" }, qualifying.Select(c => c.Name));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-005")]
    public void QualifyingOpensTheCutWhenMostOfTheFolderIsUnheld()
    {
        var folder = Enumerable.Range(0, 8)
            .Select(i => Candidate($"Chart {i:00}", points: i < 5 ? 0 : i * 100, holders: i < 5 ? 0 : i))
            .ToArray();

        var qualifying = HardmodeCut.Qualifying(folder);

        Assert.Equal(5, qualifying.Count);
        Assert.All(qualifying, c => Assert.Equal(0, c.Holders));
    }

    [Theory]
    [InlineData(13, false)]
    [InlineData(10, false)]
    [InlineData(14, true)]
    [InlineData(26, true)]
    [Trait("Verifies", "HMLIST-004")]
    public void TheCensusOffersFoldersFromLevelFourteenUp(int level, bool offered)
    {
        Assert.Equal(offered, HardmodeCut.IsOffered(level));
    }

    [Theory]
    [InlineData(170, 25)]
    [InlineData(66, 16)]
    [InlineData(13, 3)]
    [InlineData(4, 1)]
    [InlineData(2, 0)]
    [InlineData(0, 0)]
    [Trait("Verifies", "HMLIST-006")]
    public void TheMostHeldEndIsTwentyFiveOrAQuarterWhicheverIsFewer(int folderSize, int expected)
    {
        Assert.Equal(expected, HardmodeCut.MostHeldSize(folderSize));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-006")]
    public void TheMostHeldEndTakesTheMostHeldChartsFirst()
    {
        var folder = Enumerable.Range(0, 8)
            .Select(i => Candidate($"Chart {i:00}", points: (i + 1) * 100, holders: i + 1))
            .ToArray();

        var mostHeld = HardmodeCut.MostHeld(folder);

        Assert.Equal(new[] { "Chart 07", "Chart 06" }, mostHeld.Select(c => c.Name));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-006")]
    public void TheMostHeldEndNeverTakesAChartTheHardmodeCutTook()
    {
        var folder = Enumerable.Range(0, 8)
            .Select(i => Candidate($"Chart {i:00}", points: i < 5 ? 0 : i * 100, holders: i < 5 ? 0 : i))
            .ToArray();

        var hard = HardmodeCut.Qualifying(folder).Select(c => c.Name).ToHashSet();
        var mostHeld = HardmodeCut.MostHeld(folder);

        Assert.Equal(new[] { "Chart 07", "Chart 06" }, mostHeld.Select(c => c.Name));
        Assert.DoesNotContain(mostHeld, c => hard.Contains(c.Name));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-006")]
    public void TheMostHeldEndNeverTakesAChartNobodyHolds()
    {
        var folder = Enumerable.Range(0, 8)
            .Select(i => Candidate($"Chart {i:00}", points: i < 7 ? 0 : 500, holders: i < 7 ? 0 : 9))
            .ToArray();

        var mostHeld = HardmodeCut.MostHeld(folder);

        Assert.Equal("Chart 07", Assert.Single(mostHeld).Name);
    }

    [Fact]
    [Trait("Verifies", "HMLIST-006")]
    public void TiedMostHeldChartsBreakOnScoringLevelAscendingThenName()
    {
        var folder = new[]
        {
            Candidate("Rare 1", points: 1, holders: 1), Candidate("Rare 2", points: 2, holders: 1),
            Candidate("Rare 3", points: 3, holders: 1), Candidate("Rare 4", points: 4, holders: 1),
            Candidate("Rare 5", points: 5, holders: 1), Candidate("Rare 6", points: 6, holders: 1),
            Candidate("Hard staple", points: 900, holders: 30, scoringLevel: 21.8),
            Candidate("B staple", points: 900, holders: 30, scoringLevel: 20.2),
            Candidate("A staple", points: 900, holders: 30, scoringLevel: 20.2)
        };

        Assert.Equal(new[] { "A staple", "B staple" }, HardmodeCut.MostHeld(folder).Select(c => c.Name));
    }

    private static HardmodeCandidate Candidate(string name, double points, int holders,
        double? scoringLevel = 21.0, int level = 21)
    {
        return new HardmodeCandidate(Guid.NewGuid(), name, ChartType.Single, level, scoringLevel, points,
            holders);
    }
}
