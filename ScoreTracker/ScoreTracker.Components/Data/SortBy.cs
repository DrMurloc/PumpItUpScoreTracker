namespace ScoreTracker.Components;

[Says("What a list is in order of.")]
public sealed record SortBy(
    [property: Says("The title of a column, or `Chart`, `Score` or `PUMBILITY`.")] string Name,
    [property: Says("From the highest, the longest or the last letter down.")] bool Down);
