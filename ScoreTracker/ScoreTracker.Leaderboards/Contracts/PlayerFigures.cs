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

    public LegacyScoreTotals? Legacy { get; init; }
}
