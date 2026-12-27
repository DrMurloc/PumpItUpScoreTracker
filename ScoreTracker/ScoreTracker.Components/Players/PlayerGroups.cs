namespace ScoreTracker.Components;

[Says("The groups that are in the page together, and the one that shows. A page without a connection shows another one with `PIU.narrow(page, id)`, which asks the server for nothing.")]
public sealed record PlayerGroups(
    [property: Says("Everybody first, then the groups.")] IReadOnlyList<PlayerGroup> All,
    [property: Says("The `Id` of the one that’s picked.")] string Picked)
{
    internal const string Whose = "data-whose";
    internal const string Hidden = "hidden";

    internal PlayerGroup Everybody => All[0];

    [Says("What an element carries that only some of the groups have, by their `Id`: `@attributes=\"groups.Only(ids)\"`.")]
    public IReadOnlyDictionary<string, object> Only(IEnumerable<string> ids)
    {
        var whose = ids.ToArray();
        var marks = new Dictionary<string, object> { [Whose] = string.Join(' ', whose) };
        if (!whose.Contains(Picked)) marks[Hidden] = true;
        return marks;
    }
}
