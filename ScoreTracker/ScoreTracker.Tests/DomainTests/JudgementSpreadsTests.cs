using System.Linq;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class JudgementSpreadsTests
{
    [Fact]
    [Trait("Verifies", "PSCALC-016")]
    public void SpreadsBandEachPlayByTheQueriedMixesOwnFloors()
    {
        var judged = new[] { new JudgedBest(905_000, 950, 30, 10, 5, 5, 400) };

        var phoenix = JudgementSpreads.Of(judged, MixEnum.Phoenix);
        var phoenix2 = JudgementSpreads.Of(judged, MixEnum.Phoenix2);

        Assert.Equal(PhoenixLetterGrade.AA, Assert.Single(phoenix).Grade);
        Assert.Equal(PhoenixLetterGrade.APlus, Assert.Single(phoenix2).Grade);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-016")]
    public void SpreadsScaleEveryPlayToItsOwnThousandNotes()
    {
        var spread = Assert.Single(JudgementSpreads.Of(new[]
        {
            new JudgedBest(985_000, 480, 10, 5, 3, 2, 250),
            new JudgedBest(985_000, 960, 20, 10, 6, 4, null)
        }, MixEnum.Phoenix2));

        Assert.Equal(PhoenixLetterGrade.SSPlus, spread.Grade);
        Assert.Equal(2, spread.Plays);
        Assert.Equal(20.0, spread.GreatsPer1000, 3);
        Assert.Equal(10.0, spread.GoodsPer1000, 3);
        Assert.Equal(500.0, spread.ComboPer1000, 3);
        Assert.Equal(1, spread.CombosMeasured);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-016")]
    public void SpreadsArriveBestGradeFirst()
    {
        var spreads = JudgementSpreads.Of(new[]
        {
            new JudgedBest(910_000, 900, 60, 20, 10, 10, 300),
            new JudgedBest(996_000, 995, 4, 1, 0, 0, 990)
        }, MixEnum.Phoenix);

        Assert.Equal(new[] { PhoenixLetterGrade.SSSPlus, PhoenixLetterGrade.AA },
            spreads.Select(s => s.Grade).ToArray());
    }
}
