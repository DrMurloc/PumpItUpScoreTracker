namespace ScoreTracker.Components;

[Says("A run that ended early. It’s a tick under the bars.")]
public sealed record RunEnd([property: Says("The second of the song it ended at.")] double At)
{
    [Says("It was the reader’s own: a larger tick, in the color of what’s theirs on the step chart.")]
    public bool Yours { get; init; }
}
