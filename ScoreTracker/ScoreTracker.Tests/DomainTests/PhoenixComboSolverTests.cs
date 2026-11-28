using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PhoenixComboSolverTests
{
    private static int? SolveRoundTrip(int perfects, int greats, int goods, int bads, int misses, int maxCombo)
    {
        var screen = new ScoreScreen(perfects, greats, goods, bads, misses, maxCombo);
        var counts = new JudgementCounts(perfects, greats, goods, bads, misses);
        return PhoenixComboSolver.MaxComboFor(counts, screen.CalculatePhoenixScore, counts.NoteCount, false);
    }

    [Theory]
    [InlineData(900, 40, 5, 2, 3, 947)]
    [InlineData(1200, 0, 0, 0, 0, 1200)]
    [InlineData(742, 118, 30, 12, 44, 800)]
    [InlineData(2400, 60, 20, 10, 10, 2100)]
    [InlineData(300, 20, 10, 5, 40, 120)]
    [Trait("Verifies", "HISTORY-006")]
    public void TheSolvedComboIsTheComboThatProducedTheScore(int perfects, int greats, int goods, int bads,
        int misses, int maxCombo)
    {
        Assert.Equal(maxCombo, SolveRoundTrip(perfects, greats, goods, bads, misses, maxCombo));
    }

    [Fact]
    public void AFullComboSolvesToTheNoteCount()
    {
        Assert.Equal(1000, SolveRoundTrip(950, 50, 0, 0, 0, 1000));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "HISTORY-006")]
    public void JudgementsThatDoNotCoverTheChartAnswerNothing(bool isBroken)
    {
        var counts = new JudgementCounts(400, 10, 2, 1, 5);
        var screen = new ScoreScreen(400, 10, 2, 1, 5, 410);

        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, screen.CalculatePhoenixScore, 1000, isBroken));
    }

    [Fact]
    public void MissingInputsAnswerNothing()
    {
        var counts = new JudgementCounts(900, 40, 5, 2, 3);

        Assert.Null(PhoenixComboSolver.MaxComboFor(null, 985000, 950, false));
        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, null, 950, false));
    }

    [Theory]
    [InlineData(900, 40, 5, 2, 3, 947)]
    [InlineData(1028, 30, 12, 6, 2, 410)]
    [InlineData(446, 0, 0, 0, 0, 446)]
    [Trait("Verifies", "HISTORY-006")]
    public void APassOnAChartWithNoCountSolvesAgainstItsOwnTotal(int perfects, int greats, int goods, int bads,
        int misses, int maxCombo)
    {
        var screen = new ScoreScreen(perfects, greats, goods, bads, misses, maxCombo);
        var counts = new JudgementCounts(perfects, greats, goods, bads, misses);

        Assert.Equal(maxCombo, PhoenixComboSolver.MaxComboFor(counts, screen.CalculatePhoenixScore, null, false));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public void ABreakOnAChartWithNoCountAnswersNothing()
    {
        var counts = new JudgementCounts(900, 40, 5, 2, 3);
        var screen = new ScoreScreen(900, 40, 5, 2, 3, 947);

        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, screen.CalculatePhoenixScore, null, true));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public void AComboTheNoteCountCannotSupportAnswersNothing()
    {
        var counts = new JudgementCounts(900, 40, 5, 2, 3);

        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, 1000000, counts.NoteCount, false));
        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, 1000000, null, false));
    }

    [Fact]
    public void TheCarriedComboRidesTheCountsWithoutChangingThem()
    {
        var screen = new ScoreScreen(900, 40, 5, 2, 3, 947);
        var counts = new JudgementCounts(900, 40, 5, 2, 3);

        var carried = PhoenixComboSolver.WithMaxCombo(counts, screen.CalculatePhoenixScore, counts.NoteCount, false);

        Assert.NotNull(carried);
        Assert.Equal(947, carried!.MaxCombo);
        Assert.Equal(950, carried.NoteCount);
        Assert.Equal(counts with { MaxCombo = 947 }, carried);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-006")]
    public void ReSolvingReplacesAStaleCarriedCombo()
    {
        var counts = new JudgementCounts(400, 10, 2, 1, 5, 410);
        var screen = new ScoreScreen(400, 10, 2, 1, 5, 410);

        var carried = PhoenixComboSolver.WithMaxCombo(counts, screen.CalculatePhoenixScore, 1000, false);

        Assert.NotNull(carried);
        Assert.Null(carried!.MaxCombo);
        Assert.Null(PhoenixComboSolver.WithMaxCombo(null, 985000, 950, false));
    }
}
