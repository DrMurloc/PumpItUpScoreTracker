namespace ScoreTracker.Components;

public sealed record NumberSpan([property: Says("The lower value. Without it there’s one handle.")] double? From, [property: Says("The upper value, or the only one.")] double To)
{
    public NumberSpan(double To) : this(null, To)
    {
    }
}
