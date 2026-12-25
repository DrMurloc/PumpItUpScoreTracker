using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("A play that stopped before the chart did.")]
public sealed record StageEnd(
    [property: Says("How far in it was, in percent. Null when nobody knows.")]
    int? PercentIn,
    [property: Says("What ended it: the life bar, walking off, or the Pass command that was set.")]
    StageBreakCause Cause = default)
{
    [Says("Something other than the life bar ended it and nobody knows what, on a cabinet with a second pad.")]
    public bool MaybeTheOtherPad { get; init; }
}
