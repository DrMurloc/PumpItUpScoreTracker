using ScoreTracker.Catalog.Domain.Pql;

namespace ScoreTracker.Catalog.Domain.Search;

internal sealed class FilterOnItsWay(PqlContext from, string filter)
{
    private readonly IReadOnlyList<QuickFilter> _on =
        string.IsNullOrWhiteSpace(filter) ? [] : QuickFilter.LitIn(from, QuickFilter.OfferedFor(from), filter);

    public bool HasOthersOn(PqlContext there, string carried)
    {
        var on = QuickFilter.LitIn(there, QuickFilter.OfferedFor(there), carried);
        return !on.Select(each => each.Kind).ToHashSet().SetEquals(_on.Select(each => each.Kind));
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
