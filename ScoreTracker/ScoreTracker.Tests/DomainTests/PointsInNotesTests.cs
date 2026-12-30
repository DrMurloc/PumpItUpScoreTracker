using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PointsInNotesTests
{
    [Theory]
    [InlineData(955)]
    [InlineData(904)]
    [InlineData(1173)]
    [InlineData(67)]
    [Trait("Verifies", "PSCALC-001")]
    public void ARunWithNothingButGreatsScoresWhatTheGameGivesIt(int notes)
    {
        foreach (var greats in Enumerable.Range(0, notes + 1))
            Assert.InRange(new PointsInNotes(notes).ScoreWith(greats)
                           - (int)new ScoreScreen(notes - greats, greats, 0, 0, 0, notes).CalculatePhoenixScore, 0, 1);
    }

    [Theory]
    [InlineData(Judgment.Great, 1, 0, 0, 0, 0)]
    [InlineData(Judgment.Good, 0, 1, 0, 0, 1)]
    [InlineData(Judgment.Bad, 0, 0, 1, 0, 1)]
    [InlineData(Judgment.Miss, 0, 0, 0, 1, 1)]
    [Trait("Verifies", "PSCALC-001")]
    public void OneNoteCostsWhatTheGameTakesForItsCombo(Judgment judgment, int greats, int goods, int bads, int misses,
        int offTheCombo)
    {
        var score = (int)new ScoreScreen(999, greats, goods, bads, misses, 1000 - offTheCombo).CalculatePhoenixScore;

        Assert.InRange(1_000_000 - score - new PointsInNotes(1000).CostOf(judgment), 0, 1);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-001")]
    public void ThirteenGreatsAreThirteenGreatsFromAPerfectGameAndNotFourteen()
    {
        var chart = new PointsInNotes(955);

        Assert.Equal(994_582, (int)chart.ScoreWith(13));
        Assert.Equal(13, chart.FewestToGain(1_000_000 - 994_582));
    }

    [Theory]
    [InlineData(955)]
    [InlineData(398)]
    [InlineData(1173)]
    [Trait("Verifies", "PSCALC-001")]
    public void EveryNumberOfGreatsIsThatManyFromAPerfectGame(int notes)
    {
        var chart = new PointsInNotes(notes);

        foreach (var greats in Enumerable.Range(0, notes + 1))
            Assert.Equal(greats, chart.FewestToGain(1_000_000 - chart.ScoreWith(greats)));
    }

    [Theory]
    [InlineData(904, 1_357, 4)]
    [InlineData(1173, 844, 3)]
    [InlineData(398, 1_000, 1)]
    [InlineData(398, 1_001, 2)]
    public void ItTakesTheFewestThatCouldDoItWhateverTheGameRoundedOff(int notes, int points, int greats)
    {
        Assert.Equal(greats, new PointsInNotes(notes).FewestToGain(points));
    }

    [Theory]
    [InlineData(1117, 30_000, 84)]
    [InlineData(1117, 20_000, 56)]
    [InlineData(398, 5_000, 5)]
    public void ARunMayHaveAsManyGreatsAsFitIntoThePoints(int notes, int points, int greats)
    {
        var chart = new PointsInNotes(notes);

        Assert.Equal(greats, chart.GreatsWithin(points));
        Assert.True(chart.ScoreWith(greats) >= 1_000_000 - points);
        Assert.True(chart.ScoreWith(greats + 1) < 1_000_000 - points);
    }
}
