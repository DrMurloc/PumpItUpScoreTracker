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
        return Counted(mix, counted) with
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

    public static PlayerFigures NumbersAlone(MixEnum mix, IEnumerable<PlayerNumber> numbers)
    {
        return Counted(mix, numbers.ToDictionary(n => n.Kind));
    }

    public static PlayerFigures LegacyScores(LegacyScoreTotals totals)
    {
        return new PlayerFigures { ChartsPassed = totals.Passed, Legacy = totals };
    }

    private static PlayerFigures Counted(MixEnum mix, IReadOnlyDictionary<PlayerNumberKind, PlayerNumber> counted)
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
            DailyStepAverage = days > 0 ? ValueOf(PlayerNumberKind.DailyStep) / days : 0,
            Numbers = Numbers(mix, counted)
        };
    }

    private static NumberFigures Numbers(MixEnum mix, IReadOnlyDictionary<PlayerNumberKind, PlayerNumber> counted)
    {
        double ValueOf(PlayerNumberKind kind) => counted.GetValueOrDefault(kind)?.Value ?? 0;
        ChartFact? ChartOf(PlayerNumberKind kind) =>
            counted.GetValueOrDefault(kind) is { ChartId: { } chart } fact ? new ChartFact(chart, (int)fact.Value) : null;

        var arrows = ValueOf(PlayerNumberKind.ArrowsPressed);
        var judged = counted.GetValueOrDefault(PlayerNumberKind.ArrowsPressed)?.Count ?? 0;
        var seconds = ValueOf(PlayerNumberKind.TimePlayed);
        var plays = ValueOf(PlayerNumberKind.Plays);
        var days = ValueOf(PlayerNumberKind.DaysPlayed);
        var withJudgments = ValueOf(PlayerNumberKind.JudgedPlays);
        return new NumberFigures
        {
            ArrowsPressed = arrows,
            Steps = ValueOf(PlayerNumberKind.Steps),
            Perfects = ValueOf(PlayerNumberKind.Perfects),
            PerfectsShare = PercentOf(arrows, ValueOf(PlayerNumberKind.Perfects)),
            Bads = ValueOf(PlayerNumberKind.Bads),
            BadsPerPlay = PerEach(judged, ValueOf(PlayerNumberKind.Bads)),
            Misses = ValueOf(PlayerNumberKind.Misses),
            MissesPerPlay = PerEach(judged, ValueOf(PlayerNumberKind.Misses)),
            TimePlayed = TimeSpan.FromSeconds(seconds),
            TimePerDay = TimeSpan.FromSeconds(PerEach(days, seconds)),
            Plays = (int)plays,
            PlaysPerDay = PerEach(days, plays),
            PlaysWithJudgments = (int)withJudgments,
            PlaysWithoutJudgments = (int)(plays - withJudgments),
            ArrowsWithoutJudgments = PerEach(judged, arrows) * (plays - withJudgments),
            FullImports = (int)ValueOf(PlayerNumberKind.FullImports),
            DaysPlayed = (int)days,
            StageBreaks = (int)ValueOf(PlayerNumberKind.StageBreaks),
            StageBreaksShare = PercentOf(plays, ValueOf(PlayerNumberKind.StageBreaks)),
            RoughGames = (int)ValueOf(PlayerNumberKind.RoughGames),
            RoughGamesShare = PercentOf(plays, ValueOf(PlayerNumberKind.RoughGames)),
            MostTries = (int)ValueOf(PlayerNumberKind.MostTries),
            MostTriesChartId = counted.GetValueOrDefault(PlayerNumberKind.MostTries)?.ChartId,
            LongestStreak = (int)ValueOf(PlayerNumberKind.LongestStreak),
            StreakLowestLevel = (int)ValueOf(PlayerNumberKind.StreakLowestLevel),
            StreakHighestLevel = (int)ValueOf(PlayerNumberKind.StreakHighestLevel),
            PerfectGames = (int)ValueOf(PlayerNumberKind.PerfectGames),
            FullCombos = (int)ValueOf(PlayerNumberKind.FullCombos),
            MostPlayedChart = ChartOf(PlayerNumberKind.MostPlayedChart),
            RarestPass = ChartOf(PlayerNumberKind.RarestPass),
            BestChartPlacement = counted.GetValueOrDefault(PlayerNumberKind.BestChartPlacement) is
                { ChartId: { } placedOn, Count: { } players } best
                ? new PlacementFact(placedOn, (int)best.Value, players)
                : null,
            PadAndKeyboard = ChartOf(PlayerNumberKind.PadAndKeyboard),
            ClosestCall = ChartOf(PlayerNumberKind.ClosestCall) is { } record ? ShortOfTheNextGrade(mix, record) : null,
            BiggestJump = ChartOf(PlayerNumberKind.BiggestJump),
            BiggestDay = counted.GetValueOrDefault(PlayerNumberKind.BiggestDay) is { Count: { } onThatDay } day
                ? new DayFact(DateOnly.FromDayNumber((int)day.Value), onThatDay)
                : null
        };
    }

    private static GradeFact? ShortOfTheNextGrade(MixEnum mix, ChartFact record)
    {
        var progress = GradeProgress.Of(record.Figure, mix);
        return progress.NextGrade is { } next ? new GradeFact(record.ChartId, progress.PointsToNext, next) : null;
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

    private static double PerEach(double count, double value)
    {
        return count > 0 ? value / count : 0;
    }
}
