using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Leaderboards.Domain;

internal static class PlayerFiguresOf
{
    public static PlayerFigures Ratings(MixEnum mix, PlayerStatsRecord ratings, IEnumerable<PlayerNumber> numbers)
    {
        var completion = ratings.TotalRating - ratings.CoOpRating;
        var singlesAndDoubles = ratings.ClearCount - CoOpPasses(mix, numbers);
        return new PlayerFigures
        {
            Pumbility = ratings.SkillRating,
            SinglesPumbility = ratings.SinglesRating,
            DoublesPumbility = ratings.DoublesRating,
            CompetitiveLevel = ratings.CompetitiveLevel,
            SinglesCompetitiveLevel = ratings.SinglesCompetitiveLevel,
            DoublesCompetitiveLevel = ratings.DoublesCompetitiveLevel,
            Playstyle = ratings.ClearCount >= RecapPlayerTypeCalculator.MinimumScores && ratings.SkillRating >= 1
                ? RecapPlayerTypeCalculator.FromAverage(ratings.SkillScore, mix)
                : null,
            ChartsPassed = ratings.ClearCount,
            SinglesAndDoublesPassed = singlesAndDoubles,
            Completion = completion,
            CompletionPerChart = singlesAndDoubles > 0 ? completion / singlesAndDoubles : null
        };
    }

    public static PlayerFigures LegacyScores(LegacyScoreTotals totals)
    {
        return new PlayerFigures { ChartsPassed = totals.Passed, Legacy = totals };
    }

    private static int? CoOpPasses(MixEnum mix, IEnumerable<PlayerNumber> numbers)
    {
        return PlayerNumberKind.CoOpPasses.IsOn(mix)
            ? (int?)numbers.FirstOrDefault(n => n.Kind == PlayerNumberKind.CoOpPasses)?.Value
            : 0;
    }
}
