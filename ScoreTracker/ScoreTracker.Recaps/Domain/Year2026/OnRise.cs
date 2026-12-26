using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class OnRise
{
    private const int ChartsToTell = 5;
    private const int ListedAtMost = 24;
    private const int PeopleOfATopScore = 3;
    private const int GoodScore = 800_000;

    public static RiseSlide? Of(TheirYear year, WhatHappened what, IReadOnlyDictionary<MixEnum, BestPasses> everybodys)
    {
        if (year.ChartsOnRise < (year.IsOnRiseAlone ? 1 : ChartsToTell)) return null;

        var scores = year.OnAKeyboard
            .SelectMany(mix => mix.PassedCharts.Values.Where(passed => passed.BestScore != null)
                .Select(passed => (passed.Chart, Score: new ScoreOnRise(passed.Chart.Id, mix.Mix, passed.BestScore!.Value))))
            .OrderByDescending(passed => (int)passed.Chart.Level).ThenByDescending(passed => passed.Score.Score)
            .ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal).ToArray();
        if (scores.Length == 0) return null;

        var top = scores.Select(passed => (passed.Chart, Top: TopScoreOf(passed.Score, year, everybodys[passed.Score.Mode])))
            .Where(passed => passed.Top != null)
            .OrderByDescending(passed => (int)passed.Chart.Level).ThenBy(passed => passed.Top!.Others)
            .ThenBy(passed => passed.Chart.FullName(), StringComparer.Ordinal).DistinctBy(passed => passed.Chart.Id)
            .Select(passed => passed.Top!).ToArray();
        return new RiseSlide(year.ChartsOnRise, PerfectGamesOf(year), scores[0].Score)
        {
            TopScores = top.Length,
            HardestTopScores = top.Take(ListedAtMost).ToArray(),
            PlayedBothWays = BothWaysOf(WhoTheyPlayWith.ChartsPassedBothWays(year.Year.Player)),
            PassedChartsAreToldElsewhere = year.IsOnRiseAlone || what is WhatHappened.TheCrossover
        };
    }

    public static int PerfectGamesOf(TheirYear year)
    {
        return year.OnAKeyboard.SelectMany(mix => mix.PassedCharts.Values).Where(passed => passed.BestScore == RecapPlay.PerfectScore)
            .Select(passed => passed.Chart.Id).Distinct().Count();
    }

    private static TopScore? TopScoreOf(ScoreOnRise score, TheirYear year, BestPasses everybodys)
    {
        var others = everybodys.People(score.ChartId, year.Year.Person);
        return others + 1 >= PeopleOfATopScore && everybodys.HasNothingAbove(score.ChartId, score.Score, year.Year.Person)
            ? new TopScore(score, others)
            : null;
    }

    private static BothWays? BothWaysOf(IReadOnlyList<PassedBothWays> charts)
    {
        return charts.Count == 0
            ? null
            : new BothWays(charts.Count, charts.Count(chart => chart.Feet > chart.Hands),
                charts.Count(chart => chart.Hands > chart.Feet), Widest(charts.Where(chart => chart.Feet > chart.Hands)),
                Widest(charts.Where(chart => chart.Hands > chart.Feet)));
    }

    private static IReadOnlyList<FeetAndHands> Widest(IEnumerable<PassedBothWays> charts)
    {
        return charts.OrderByDescending(chart => Math.Min(chart.Feet, chart.Hands) >= GoodScore)
            .ThenByDescending(chart => Math.Abs(chart.Feet - chart.Hands)).ThenBy(chart => chart.ChartId)
            .Take(ListedAtMost).Select(chart => new FeetAndHands(chart.ChartId, chart.Feet, chart.Hands)).ToArray();
    }
}
