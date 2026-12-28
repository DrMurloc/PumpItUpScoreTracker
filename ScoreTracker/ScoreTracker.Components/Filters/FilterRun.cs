namespace ScoreTracker.Components;

[Says("A filter that counts now.")]
public sealed record FilterRun([property: Says("The filter, the way it’s kept.")] string Text, [property: Says("How many charts it finds.")] int Count,
    [property: Says("`Enter` for the key and for the field’s button, `Left` when somebody has left: then it’s what was finished.")] RunBy By);
