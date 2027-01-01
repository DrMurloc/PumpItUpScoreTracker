namespace ScoreTracker.Components;

[Says("A server that isn’t yours.")]
public sealed record MapServer(
    [property: Says("What a `MapTie` calls it.")] string Id,
    [property: Says("Its name.")] string Name,
    [property: Says("How it answers, in a word or two: “Answers”, “1 in 5 fails”, “Not measured”.")] string Words,
    [property: Says("Where a press leads: the map, with what stops when it stops. While the map shows that, back to the whole map.")] string Href)
{
    [Says("Its sign and its color. `Plain` has none, for one that’s as it should be.")]
    public Condition Condition { get; init; }
}
