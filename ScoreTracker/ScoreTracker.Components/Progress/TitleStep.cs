using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

[Says("One title of a ladder.")]
public sealed record TitleStep(
    [property: Says("The whole title: “[BRACKET] LV.7”.")] string Name,
    [property: Says("`NotYet`, `Working`, `Earned`, or `OfficialOnly` for one only an official import can tell.")] StepState State)
{
    [Says("What’s on its square: “7”, “EXPERT”. Without it, the whole title.")]
    public string? Words { get; init; }

    [Says("How far you are, 0 to 1, while you’re working on it.")]
    public double Progress { get; init; }

    [Says("How rare it is. In a family of one it colors the name, once you have it.")]
    public RarityBand? Rarity { get; init; }

    [Says("The chart it asks for, if that’s one chart. Its picture is the square then.")]
    public Chart? Chart { get; init; }

    [Says("Not among what you look for: it steps back and keeps its place.")]
    public bool Off { get; init; }
}

public enum StepState
{
    NotYet,
    Working,
    Earned,
    OfficialOnly
}
