using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One thing that happened to a chart.")]
public sealed record LifeEvent(
    [property: Says("On which mix.")] MixEnum Mix,
    [property: Says("`Debuted`, `Rerated`, `Removed` or `Revived`.")] LifeEventKind Kind)
{
    [Says("The day its patch came out, where that’s known.")]
    public DateOnly? Day { get; init; }

    [Says("The patch: “v1.00.0”.")]
    public string? Patch { get; init; }

    [Says("Its level from then on. Without one, no bubble.")]
    public int? Level { get; init; }

    [Says("How many levels harder it became, or easier below zero.")]
    public int Harder { get; init; }
}

public enum LifeEventKind
{
    Debuted,
    Rerated,
    Removed,
    Revived
}
