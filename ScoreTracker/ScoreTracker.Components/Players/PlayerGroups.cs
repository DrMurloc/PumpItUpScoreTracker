namespace ScoreTracker.Components;

[Says("The groups that are in the page together, and the one that shows. A page without a connection shows another one with `PIU.narrow(page, id)`, which asks the server for nothing.")]
public sealed record PlayerGroups(
    [property: Says("Everybody first, then the groups.")] IReadOnlyList<PlayerGroup> All,
    [property: Says("The `Id` of the one that’s picked.")] string Picked)
{
    internal const string Whose = "data-whose";
    internal const string Hidden = "hidden";

    private const string Else = "data-else";

    internal static readonly PlayerGroups OnlyEverybody = new([new PlayerGroup("", "")], "");

    internal PlayerGroup Everybody => All[0];

    internal bool Has(BoardEntry row, PlayerGroup group) => group == Everybody || row.In.Any(place => place.Group == group.Id);

    [Says("What an element carries that only some of the groups have, by their `Id`: `@attributes=\"groups.Only(ids)\"`.")]
    public IReadOnlyDictionary<string, object> Only(IEnumerable<string> ids)
    {
        var whose = ids.ToArray();
        var marks = new Dictionary<string, object> { [Whose] = string.Join(' ', whose) };
        if (!whose.Contains(Picked)) marks[Hidden] = true;
        return marks;
    }

    [Says("The same on a board that shows only its first rows, for what is there with those and with all rows: the button that brings the rest, or a `SignKey`. See `Top` on Board.")]
    public IReadOnlyDictionary<string, object> Only(IEnumerable<string> withTheFirst, IEnumerable<string> withAll)
    {
        return new Dictionary<string, object>(Only(withTheFirst)) { [Else] = string.Join(' ', withAll) };
    }
}
