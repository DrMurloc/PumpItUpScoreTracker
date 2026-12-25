using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class TheirType
{
    public static TypeSlide Slide(TheirYear year, ChosenType type, PeopleTheyKnow people, Morning morning)
    {
        return new TypeSlide(type.Type, type.Behind == null ? [] : HabitsOf(year.Year, type, morning.Compared),
            morning.PlayersOfEachType(year.Year, type.Type),
            people.ClosestFirst.Where(person => morning.TypeOf(person) == type.Type).ToArray())
        {
            WithoutAHabit = type.Behind == null ? WhatTheyPlayed(year) : null
        };
    }

    private static IReadOnlyList<Habit> HabitsOf(PlayersYear year, ChosenType type, Compared compared)
    {
        return Types.All[type.Type].CarriedBy.Where(year.Holds)
            .Select(badge => (Badge: badge, Rank: compared.Ranks.Of(year, badge)))
            .OrderByDescending(badge => badge.Badge == type.Behind).ThenByDescending(badge => badge.Rank.Worth)
            .Select(badge => (Proof: year.ProofOf(badge.Badge, compared.MostPeople), badge.Rank))
            .Where(badge => badge.Proof != null).Select(badge => new Habit(badge.Proof!, badge.Rank.AheadOf)).ToArray();
    }

    private static WhatTheyPlayed? WhatTheyPlayed(TheirYear year)
    {
        var passed = year.Phoenix2.PassedCharts.Values.Select(chart => chart.Chart).ToArray();
        var levels = passed.Where(chart => chart.IsASingleOrDouble()).Select(chart => (int)chart.Level).ToArray();
        var plays = year.Phoenix2.DatedPlays.Count > 0 ? year.Phoenix2.DatedPlays : year.Phoenix2.Plays;
        return levels.Length == 0
            ? null
            : new WhatTheyPlayed(passed.Select(chart => chart.Song.WithoutItsCut()).Distinct().Count(),
                plays.Select(play => play.Chart.Song.Artist).Where(artist => artist != Artists.NoCredit).Distinct().Count(), levels.Min(), levels.Max());
    }
}
