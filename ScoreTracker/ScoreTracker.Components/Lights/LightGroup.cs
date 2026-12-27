namespace ScoreTracker.Components;

[Says("What a place and a community on a `LightMap` have in common: players, one light for each.")]
public abstract record LightGroup(
    [property: Says("What the page knows it by, and what it hears back. No place and no community of one map have the same.")] string Key,
    [property: Says("Its name, on the map and read aloud.")] string Name)
{
    [Says("Its members in the page’s words: “90 members”. Read after the name.")]
    public required string About { get; init; }

    [Says("How many players: a light for each.")]
    public int Lights { get; init; }

    [Says("How many of the lights are bright: they played today, or that day.")]
    public int Bright { get; init; }

    [Says("How many of the others are lit: they played in the last 7 days, or in the week before that day.")]
    public int Lit { get; init; }

    [Says("The number beside its name: `18`, or `+57` with a stat on. Without one the name steps back.")]
    public string? Figure { get; init; }

    [Says("The same in the page’s words, read aloud: “18 played in the last 7 days”, or “nobody played in the last 7 days”.")]
    public required string Said { get; init; }

    [Says("Only when it’s the reader’s own, and read last: “your country”, “you’re in it”.")]
    public string? Yours { get; init; }
}
