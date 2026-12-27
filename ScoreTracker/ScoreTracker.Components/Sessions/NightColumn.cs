using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

[Says("One column of `NightSky`.")]
public sealed record NightColumn(
    [property: Says("Its color.")] ChartType Type,
    [property: Says("The session’s new passes there, over the line.")] int New,
    [property: Says("Its better scores, under it.")] int Better);
