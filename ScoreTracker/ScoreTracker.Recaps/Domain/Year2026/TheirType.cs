using ScoreTracker.Domain.Services;
using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheirType
{
    public static TypeSlide Slide(TheirYear year, ChosenType type, PeopleTheyKnow people, Everybody everybody)
    {
        return new TypeSlide(type.Type, type.Behind == null ? [] : HabitsOf(year.Year, type),
            everybody.PlayersOfEachType(year.Year, type.Type),
            people.Known.Where(person => everybody.TypeOf(person) == type.Type).ToArray())
        {
            WithoutAHabit = type.Behind == null ? WhatTheyPlayed(year) : null
        };
    }

    private static IReadOnlyList<Habit> HabitsOf(PlayersYear year, ChosenType type)
    {
        return Types.All[type.Type].CarriedBy.Where(year.Holds)
            .Select(badge => (Badge: badge, Rank: year.Crowd.Ranks.Of(year, badge)))
            .OrderByDescending(badge => badge.Badge == type.Behind).ThenByDescending(badge => badge.Rank.Worth)
            .Select(badge => (Proof: year.ProofOf(badge.Badge, year.Crowd.MostPeople), badge.Rank))
            .Where(badge => badge.Proof != null).Select(badge => new Habit(badge.Proof!, badge.Rank.AheadOf)).ToArray();
    }

    private static WhatTheyPlayed? WhatTheyPlayed(TheirYear year)
    {
        var passed = year.Phoenix2.PassedCharts.Values.Select(chart => chart.Chart).ToArray();
        var levels = passed.Where(chart => chart.IsASingleOrDouble()).Select(chart => (int)chart.Level).ToArray();
        return levels.Length == 0
            ? null
            : new WhatTheyPlayed(passed.Select(chart => chart.Song.WithoutItsCut()).Distinct().Count(),
                passed.Select(chart => chart.Song.Artist).Where(artist => artist != Artists.NoCredit).Distinct().Count(),
                levels.Min(), levels.Max());
    }
}
