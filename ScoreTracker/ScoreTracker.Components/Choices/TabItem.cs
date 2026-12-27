namespace ScoreTracker.Components;

[Says("One name in the row.")]
public sealed record TabItem([property: Says("One or two words.")] string Words, [property: Says("Where it goes, or what it opens. A row has one kind or the other.")] string AddressOrKey)
{
    [Says("How many are in it. 0 shows nothing.")]
    public int? Count { get; init; }

    [Says("How many are in it for a group, by the group’s `Id`. See `Groups`.")]
    public IReadOnlyDictionary<string, int>? CountIn { get; init; }

    [Says("The count is on its way, and its place is kept.")]
    public bool Counting { get; init; }

    [Says("Leaves the row, but never while you’re on it.")]
    public bool Hidden { get; init; }
}
