using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class ScoresAndPlates
{
    private const int LowestSixDigitScore = 100_000;
    private const int PlaysOfAnyDayNow = 5;
    private const int BadsOfNoArrowLeftBehind = 10;

    public static Deed? PerfectGame(PlayersYear year)
    {
        return year.Passes.Where(pass => pass.IsAPerfectGame)
            .OrderBy(pass => pass.Chart.Type == ChartType.CoOp).ThenByDescending(pass => (int)pass.Chart.Level)
            .Select(play => Deed.With(year, play))
            .FirstOrDefault();
    }

    public static Deed? OneGreatAndTheRestPerfect(PlayersYear year)
    {
        return year.Passes
            .Where(pass => pass.HasJudgments && pass.Chart.IsASingleOrDouble()
                && pass.Judgements is { Greats: 1, Goods: 0, Bads: 0, Misses: 0 })
            .OrderByDescending(pass => (int)pass.Chart.Level)
            .Select(play => Deed.With(year, play))
            .FirstOrDefault();
    }

    public static Deed? AlmostPerfectAgainAndAgain(PlayersYear year)
    {
        return AlmostPerfectCharts(year).FirstOrDefault();
    }

    public static IEnumerable<Deed> AlmostPerfectCharts(PlayersYear year)
    {
        return year.Phoenix2.Plays.GroupBy(play => play.Chart.Id)
            .Where(plays => plays.Count() >= PlaysOfAnyDayNow)
            .Select(plays => (Plays: plays.Count(), Best: year.Phoenix2.PassedCharts.GetValueOrDefault(plays.Key)))
            .Where(chart => chart.Best.BestScore < RecapPlay.PerfectScore
                && GradeOf(chart.Best.BestScore.Value) == PhoenixLetterGrade.SSSPlus
                && chart.Best.Chart.IsASingleOrDouble())
            .OrderByDescending(chart => chart.Plays).ThenByDescending(chart => chart.Best.BestScore)
            .ThenByDescending(chart => (int)chart.Best.Chart.Level)
            .Select(chart => new Deed
            {
                Chart = chart.Best.Chart, Number = chart.Plays, Score = chart.Best.BestScore
            });
    }

    public static Deed? TheSameBackward(PlayersYear year)
    {
        return year.Passes
            .Where(pass => pass.Score is >= LowestSixDigitScore and < RecapPlay.PerfectScore
                && ReadsTheSameBackward(pass.Score.Value))
            .OrderByDescending(pass => pass.Score).ThenByDescending(pass => (int)pass.Chart.Level)
            .Select(pass => Deed.With(year, pass) with { Score = pass.Score })
            .FirstOrDefault();
    }

    public static Deed? LowestPass(PlayersYear year)
    {
        return year.Passes.Where(pass => pass.Score is { } score && GradeOf(score) == PhoenixLetterGrade.F)
            .OrderBy(pass => pass.Score).ThenByDescending(pass => (int)pass.Chart.Level)
            .Select(pass => Deed.With(year, pass) with { Score = pass.Score })
            .FirstOrDefault();
    }

    public static Deed? ManyBadsAndNoMiss(PlayersYear year)
    {
        return year.Passes
            .Where(pass => pass.HasJudgments && pass.Judgements is { Bads: >= BadsOfNoArrowLeftBehind, Misses: 0 })
            .OrderByDescending(pass => pass.Judgements!.Bads).ThenByDescending(pass => (int)pass.Chart.Level)
            .Select(pass => Deed.With(year, pass) with { Number = pass.Judgements!.Bads })
            .FirstOrDefault();
    }

    public static Deed? EveryPlate(PlayersYear year)
    {
        return year.Passes.Select(pass => pass.Plate).OfType<PhoenixPlate>().Distinct().Count()
               == Enum.GetValues<PhoenixPlate>().Length
            ? new Deed()
            : null;
    }

    public static Deed? EveryGrade(PlayersYear year)
    {
        return year.Passes.Select(pass => pass.Score).OfType<int>().Select(GradeOf).Distinct().Count()
               == PhoenixLetterGradeHelperMethods.LadderFor(MixEnum.Phoenix2).Count
            ? new Deed()
            : null;
    }

    private static PhoenixLetterGrade GradeOf(int score)
    {
        return PhoenixScore.From(score).LetterGradeFor(MixEnum.Phoenix2);
    }

    private static bool ReadsTheSameBackward(int score)
    {
        var digits = score.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return digits.SequenceEqual(digits.Reverse());
    }
}
