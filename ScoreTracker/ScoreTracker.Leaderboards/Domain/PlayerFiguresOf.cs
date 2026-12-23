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
        var counted = numbers.ToDictionary(n => n.Kind);
        var coOpPasses = CoOpPasses(mix, counted);
        var completion = ratings.TotalRating - ratings.CoOpRating;
        var singlesAndDoubles = ratings.ClearCount - coOpPasses;
        return Counted(counted) with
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
            CoOpCompletion = PercentOf(perfectGameOnEachCoOp, ratings.CoOpRating)
        };
    }

    public static PlayerFigures NumbersAlone(IEnumerable<PlayerNumber> numbers)
    {
        return Counted(numbers.ToDictionary(n => n.Kind));
    }

    public static PlayerFigures LegacyScores(LegacyScoreTotals totals)
    {
        return new PlayerFigures { ChartsPassed = totals.Passed, Legacy = totals };
    }

    private static PlayerFigures Counted(IReadOnlyDictionary<PlayerNumberKind, PlayerNumber> counted)
    {
        double ValueOf(PlayerNumberKind kind) => counted.GetValueOrDefault(kind)?.Value ?? 0;
        int CountOf(PlayerNumberKind kind) => counted.GetValueOrDefault(kind)?.Count ?? 0;

        var days = CountOf(PlayerNumberKind.DailyStep);
        return new PlayerFigures
        {
            ChartFirsts = (int)ValueOf(PlayerNumberKind.ChartFirsts),
            ChartsPlayed = (int)ValueOf(PlayerNumberKind.ChartsPlayed),
            ChartFirstsShare = PercentOf(ValueOf(PlayerNumberKind.ChartsThatCount), ValueOf(PlayerNumberKind.ChartFirsts)),
            WeeklyCharts = ValueOf(PlayerNumberKind.WeeklyCharts),
            WeeksCounted = CountOf(PlayerNumberKind.WeeklyCharts),
            BestWeek = ValueOf(PlayerNumberKind.BestWeek),
            DailyStep = ValueOf(PlayerNumberKind.DailyStep),
            DaysCounted = days,
            DailyStepAverage = days > 0 ? ValueOf(PlayerNumberKind.DailyStep) / days : 0
        };
    }

    private static int? CoOpPasses(MixEnum mix, IReadOnlyDictionary<PlayerNumberKind, PlayerNumber> counted)
    {
        if (!PlayerNumberKind.CoOpPasses.IsOn(mix)) return 0;

        return counted.TryGetValue(PlayerNumberKind.CoOpPasses, out var passes) ? (int)passes.Value : null;
    }

    private static double PercentOf(double whole, double part)
    {
        return whole > 0 ? 100 * part / whole : 0;
    }
}
