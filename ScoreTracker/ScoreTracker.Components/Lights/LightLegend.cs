namespace ScoreTracker.Components;

[Says("Three words of the line that says what each light means.")]
public sealed record LightLegend(
    [property: Says("The bright ones: “today”.")] string Today,
    [property: Says("The lit ones: “last 7 days”.")] string LastDays,
    [property: Says("The dim ones: “before”.")] string Before);
