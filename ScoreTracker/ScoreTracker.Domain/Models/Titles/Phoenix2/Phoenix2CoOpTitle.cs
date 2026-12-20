using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public sealed class Phoenix2CoOpTitle : PhoenixTitle
{
    private static readonly ScoringConfiguration Scoring =
        ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, true);

    public Phoenix2CoOpTitle(Name name, string description, int ratingRequired, int rung)
        : base(name, description, "CO-OP", ratingRequired)
    {
        RequiredRating = ratingRequired;
        OnRail("CO-OP", rung);
    }

    public int RequiredRating { get; }

    public override double CompletionProgress(Chart chart, RecordedPhoenixScore attempt)
    {
        if (chart.Type != ChartType.CoOp || attempt.IsBroken || attempt.Score == null) return 0;
        return Scoring.GetScore(chart.Type, chart.Level, attempt.Score.Value,
            attempt.Plate ?? PhoenixPlate.RoughGame, attempt.IsBroken);
    }

    public static (double Best, double Least) ContributionRange()
    {
        return (Scoring.GetScore(ChartType.CoOp, DifficultyLevel.From(2), PhoenixScore.From(1_000_000),
                PhoenixPlate.PerfectGame),
            Scoring.GetScore(ChartType.CoOp, DifficultyLevel.From(2),
                PhoenixLetterGrade.AA.GetMinimumScoreFor(MixEnum.Phoenix2), PhoenixPlate.RoughGame));
    }
}
