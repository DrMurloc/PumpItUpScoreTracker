using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.Services;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Leaderboards.Domain;

internal static class CountedBoards
{
    public static IReadOnlyList<CountedWeek> Weeks(MixEnum mix, IEnumerable<WeekEntry> entries,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        var pricing = new ChallengeEntryPricing(mix);
        return entries.Where(e => charts.ContainsKey(e.ChartId))
            .GroupBy(e => e.Week)
            .Select(week => new CountedWeek(week.Key, week.Any(e => e.IsLive), week.Count(), week
                .Select(e => new CountedEntry(e.ChartId, e.Score, e.Plate, e.IsBroken,
                    pricing.ValueOf(charts[e.ChartId], e.Score, e.Plate, e.IsBroken)))
                .Where(e => e.Value > 0)
                .OrderByDescending(e => e.Value).ThenByDescending(e => (int)e.Score).ThenBy(e => e.ChartId)
                .Take(CountedWeek.CountedEachWeek)
                .ToArray()))
            .Where(week => week.Counted.Count > 0)
            .OrderByDescending(week => week.Week)
            .ToArray();
    }

    public static IReadOnlyList<CountedDay> Days(MixEnum mix, IEnumerable<DayEntry> entries,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        var pricing = new ChallengeEntryPricing(mix);
        return entries.Where(e => !e.IsLimbo && charts.ContainsKey(e.ChartId))
            .Select(e => new CountedDay(e.Day, e.IsLive, new CountedEntry(e.ChartId, e.Score, e.Plate, e.IsBroken,
                pricing.ValueOf(charts[e.ChartId], e.Score, e.Plate, e.IsBroken))))
            .OrderByDescending(day => day.Day)
            .ToArray();
    }

    public static BoardsSoFar SoFar(FirstBoards first, DateTimeOffset now)
    {
        var today = PlayDay.Of(now);
        var thisWeek = PlayWeek.Of(today);
        var firstDay = first.Day ?? today;
        return new BoardsSoFar(
            (thisWeek.DayNumber - (first.Week ?? thisWeek).DayNumber) / 7 + 1,
            Enumerable.Range(0, today.DayNumber - firstDay.DayNumber + 1)
                .Count(i => !DailyStepLimboPolicy.IsLimboDay(firstDay.AddDays(i))));
    }
}
