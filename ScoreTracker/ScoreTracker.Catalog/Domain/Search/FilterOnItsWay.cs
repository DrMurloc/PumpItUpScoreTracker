using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed class FilterOnItsWay(PqlContext from, string filter)
{
    private readonly IReadOnlyList<QuickFilter> _on =
        string.IsNullOrWhiteSpace(filter) ? [] : QuickFilter.LitIn(from, QuickFilter.OfferedFor(from), filter);

    public bool HasOn(IEnumerable<QuickFilterKind> kinds)
    {
        return _on.Select(on => on.Kind).ToHashSet().SetEquals(kinds);
    }

    public string To(PqlContext there)
    {
        return _on.Aggregate(filter, (left, on) => QuickFilter.Of(on.Kind, there) switch
        {
            null => on.TakenOutOf(from, left),
            var same when same.Filter == on.Filter => left,
            var same => PqlPhrases.Add(there, on.TakenOutOf(from, left), same.Filter)
        });
    }
}
