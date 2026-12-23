using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerFigures
{
    public double Pumbility { get; init; }

    public double SinglesPumbility { get; init; }

    public double DoublesPumbility { get; init; }

    public double CompetitiveLevel { get; init; }

    public double SinglesCompetitiveLevel { get; init; }

    public double DoublesCompetitiveLevel { get; init; }

    public RecapPlayerType? Playstyle { get; init; }

    public int ChartsPassed { get; init; }

    public int? SinglesAndDoublesPassed { get; init; }

    public double Completion { get; init; }

    public double? CompletionPerChart { get; init; }

    public double Hardmode { get; init; }

    public double SinglesHardmode { get; init; }

    public double DoublesHardmode { get; init; }

    public int HardmodeHeld { get; init; }

    public int SinglesHardmodeHeld { get; init; }

    public int DoublesHardmodeHeld { get; init; }

    public int? CoOpsPassed { get; init; }

    public double CoOpCompletion { get; init; }

    public int ChartFirsts { get; init; }

    public int ChartsPlayed { get; init; }

    public double ChartFirstsShare { get; init; }

    public double WeeklyCharts { get; init; }

    public int WeeksCounted { get; init; }

    public double BestWeek { get; init; }

    public double DailyStep { get; init; }

    public int DaysCounted { get; init; }

    public double DailyStepAverage { get; init; }

    public LegacyScoreTotals? Legacy { get; init; }

    public NumberFigures? Numbers { get; init; }
}
