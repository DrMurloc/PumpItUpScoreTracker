namespace ScoreTracker.Components;

[Says("Somebody in a `FaceField`. A page derives its own from it, with what it needs to know them by when they’re picked.")]
public record FieldPlayer([property: Says("Their name and their picture.")] PlayerCard Player)
{
    [Says("When they last played. Whoever was last stands in the middle, or first in the list. Players without it come last, in the order they’re given.")]
    public DateTimeOffset? Last { get; init; }

    [Says("How long ago that was, in the page’s words: “5h ago”. It’s read after the name.")]
    public string? Ago { get; init; }

    [Says("`Bright` played today, `Lit` in the last 7 days, `Dim` before that. It says how big they stand there, and only a `Dim` one is a small light without a face.")]
    public Light Played { get; init; }

    [Says("What shines now, once a day or a stat is picked. Everybody stays where they are. Without it, it’s the same as `Played`.")]
    public Light? Shines { get; init; }

    [Says("Their page would show them now: a ring around the face.")]
    public bool Picked { get; init; }

    [Says("The reader’s own, in blue.")]
    public bool IsYou { get; init; }

    [Says("Eight players or fewer: the days that are lit. 0 is today, 27 is four weeks ago.")]
    public IReadOnlyCollection<int> Days { get; init; } = [];

    [Says("Eight players or fewer: at the end of their line, in front of how long ago. “#2”, or “No scores in this mix yet”.")]
    public string? Note { get; init; }
}
