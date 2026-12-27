using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.Services;

public static class WeeklyChartSuggestionPolicy
{
    private const int CalibratedFrom = 10;

    public static IEnumerable<(int, WeeklyTournamentEntry)> ProcessIntoPlaces(
        IEnumerable<WeeklyTournamentEntry> entries)
    {
        var place = 1;
        foreach (var scoreGroup in entries.GroupBy(e => e.Score).OrderByDescending(g => g.Key))
        {
            foreach (var score in scoreGroup) yield return (place, score);
            place += scoreGroup.Count();
        }
    }

    public static IEnumerable<(int, WeeklyTournamentEntry)> ProcessIntoPlacesAscending(
        IEnumerable<WeeklyTournamentEntry> entries)
    {
        var place = 1;
        foreach (var scoreGroup in entries.Where(e => !e.IsBroken).GroupBy(e => e.Score).OrderBy(g => g.Key))
        {
            foreach (var score in scoreGroup) yield return (place, score);
            place += scoreGroup.Count();
        }
    }

    public static IEnumerable<Chart> GetSuggestedCharts(IEnumerable<Chart> chart, double doublesCompetitive,
        double singlesCompetitive)
    {
        return chart.Where(c => IsWithinRange(c,
            c.Type == ChartType.Single ? singlesCompetitive : doublesCompetitive));
    }

    public static bool Suits(Chart chart, double doublesCompetitive, double singlesCompetitive)
    {
        return doublesCompetitive < CalibratedFrom || singlesCompetitive < CalibratedFrom
            || IsWithinRange(chart, chart.Type == ChartType.Single ? singlesCompetitive : doublesCompetitive);
    }

    public static bool IsWithinRange(Chart chart, double competitiveLevel)
    {
        if (chart.Type == ChartType.CoOp) return true;
        var floor = (int)Math.Floor(competitiveLevel);
        return floor >= chart.Level - 1 && floor <= chart.Level + 2;
    }
}
