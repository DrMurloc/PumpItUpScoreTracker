using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class FirstPlaces(IEnumerable<PlayersNumbers> people)
{
    private readonly ILookup<(Guid ChartId, DateTimeOffset Week), Guid> _first = people
        .SelectMany(person => person.WeeksInFirst.Select(first => (first, Person: person.Year.Year.Person)))
        .ToLookup(first => first.first, first => first.Person);

    public static IReadOnlyList<(Guid ChartId, DateTimeOffset Week)> WeeksOf(RecapPlayer player)
    {
        return On(player).SelectMany(place => place.WeeksInFirst.Select(week => (place.ChartId, week))).ToArray();
    }

    public IReadOnlyList<Guid> SharedBy(PlayersYear year, Guid chartId)
    {
        return On(year.Player).FirstOrDefault(place => place.ChartId == chartId)?.WeeksInFirst is [.., var lastWeek]
            ? _first[(chartId, lastWeek)].Where(person => person != year.Person).ToArray()
            : Array.Empty<Guid>();
    }

    private static IReadOnlyList<AccountPlacement> On(RecapPlayer player)
    {
        return player.WorldPlaces.GetValueOrDefault(MixEnum.Phoenix2) ?? Array.Empty<AccountPlacement>();
    }
}
