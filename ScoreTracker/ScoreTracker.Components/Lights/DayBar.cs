namespace ScoreTracker.Components;

[Says("One day of `DayBars`.")]
public sealed record DayBar(
    [property: Says("How many. It’s the bar’s height, against the highest of them.")] double Count,
    [property: Says("The same in words: “17 players”, “+57 titles”, “no titles”.")] string Words);
