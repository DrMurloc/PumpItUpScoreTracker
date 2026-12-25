using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal static class WorldPlaces
{
    public static WorldPlace? BestOf(IReadOnlyList<AccountPlacement> places, IReadOnlyDictionary<Guid, Chart> charts)
    {
        return InOrder(places, charts).FirstOrDefault();
    }

    public static IEnumerable<WorldPlace> InOrder(IReadOnlyList<AccountPlacement> places,
        IReadOnlyDictionary<Guid, Chart> charts)
    {
        return places.Where(p => charts.ContainsKey(p.ChartId))
            .OrderBy(p => p.Place)
            .ThenBy(p => p.Place == 1 ? p.NamesInFirst : 0)
            .ThenByDescending(p => p.Names)
            .ThenBy(p => charts[p.ChartId].FullName(), StringComparer.Ordinal)
            .Select(p => new WorldPlace(p.ChartId, p.Place, p.Names, p.NamesInFirst));
    }
}
