using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

/// <summary>
///     The solver is the inverse of <see cref="ScoreScreen.CalculatePhoenixScore" />, so the
///     tests that matter score a known combo forward and read it back. Anything else would be
///     checking the solver against a second copy of the same arithmetic.
/// </summary>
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

    /// <summary>A full combo is the one case whose answer is known without inverting anything.</summary>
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

        // 418 judged notes against a 1,000-note chart: the play stopped early, or the catalog
        // count is stale. Either way the denominator is unknown.
        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, screen.CalculatePhoenixScore, 1000, isBroken));
    }

    [Fact]
    public void MissingInputsAnswerNothing()
    {
        var counts = new JudgementCounts(900, 40, 5, 2, 3);

        Assert.Null(PhoenixComboSolver.MaxComboFor(null, 985000, 950, false));
        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, null, 950, false));
    }

    /// <summary>
    ///     A pass judges every note, so a chart the catalog has no count for yet is solved against
    ///     the pass's own total — the denominator the game scored it against.
    /// </summary>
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

    /// <summary>A break may have stopped short of the chart's end, so its total proves nothing.</summary>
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

        // A perfect score on a chart these judgements could never produce one on: the implied
        // combo lands above the note count, which is a contradiction rather than a reading.
        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, 1000000, counts.NoteCount, false));
        Assert.Null(PhoenixComboSolver.MaxComboFor(counts, 1000000, null, false));
    }

    /// <summary>
    ///     The stored shape: the counts carry their own combo, and the count itself is untouched
    ///     by the carry — NoteCount is still the five, never six.
    /// </summary>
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

    /// <summary>
    ///     A stale carried value must not survive a re-solve: the combo is a function of the other
    ///     inputs, so when they cannot support one the carry goes back to null rather than keeping
    ///     whatever it arrived with.
    /// </summary>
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
