namespace ScoreTracker.Components;

[Says("The list of all fields, as the search leaves it.")]
public sealed record FilterFacts([property: Says("How many it holds now. With none it says so.")] int Count, [property: Says("Its heading: “27 fields on Phoenix 2”.")] string On,
    [property: Says("The fields in their groups. What a search found is one group without a title.")] IReadOnlyList<FactGroup> Groups)
{
    [Says("What signing in would add, at the foot.")]
    public string? Rest { get; init; }
}
