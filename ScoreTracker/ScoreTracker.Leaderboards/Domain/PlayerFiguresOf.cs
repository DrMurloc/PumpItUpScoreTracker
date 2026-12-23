using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Domain;

internal static class PlayerFiguresOf
{
    public static double PerfectGameOnEach(MixEnum mix, IEnumerable<Chart> coOps)
    {
        var scoring = ScoringConfiguration.PumbilityScoring(mix, true);
        return coOps.Sum(c => scoring.GetScore(c.Type, c.Level, PhoenixScore.Max, PhoenixPlate.PerfectGame));
    }

    public static PlayerFigures Ratings(MixEnum mix, PlayerStatsRecord ratings, HardmodeTotals hardmode,
        IEnumerable<PlayerNumber> numbers, double perfectGameOnEachCoOp)
    {
        var counted = numbers.ToDictionary(n => n.Kind, n => n.Value);
        var coOpPasses = CoOpPasses(mix, counted);
        var completion = ratings.TotalRating - ratings.CoOpRating;
        var singlesAndDoubles = ratings.ClearCount - coOpPasses;
        var chartFirsts = counted.GetValueOrDefault(PlayerNumberKind.ChartFirsts);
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
            CompletionPerChart = singlesAndDoubles > 0 ? completion / singlesAndDoubles : null,
            Hardmode = hardmode.All,
            SinglesHardmode = hardmode.Singles,
            DoublesHardmode = hardmode.Doubles,
            HardmodeHeld = hardmode.AllHeld,
            SinglesHardmodeHeld = hardmode.SinglesHeld,
            DoublesHardmodeHeld = hardmode.DoublesHeld,
            CoOpsPassed = coOpPasses,
            CoOpCompletion = PercentOf(perfectGameOnEachCoOp, ratings.CoOpRating),
            ChartFirsts = (int)chartFirsts,
            ChartsPlayed = (int)counted.GetValueOrDefault(PlayerNumberKind.ChartsPlayed),
            ChartFirstsShare = PercentOf(counted.GetValueOrDefault(PlayerNumberKind.ChartsThatCount), chartFirsts)
        };
    }

    public static PlayerFigures LegacyScores(LegacyScoreTotals totals)
    {
        return new PlayerFigures { ChartsPassed = totals.Passed, Legacy = totals };
    }

    private static int? CoOpPasses(MixEnum mix, IReadOnlyDictionary<PlayerNumberKind, double> counted)
    {
        if (!PlayerNumberKind.CoOpPasses.IsOn(mix)) return 0;

        return counted.TryGetValue(PlayerNumberKind.CoOpPasses, out var passes) ? (int)passes : null;
    }

    private static double PercentOf(double whole, double part)
    {
        return whole > 0 ? 100 * part / whole : 0;
    }
}
