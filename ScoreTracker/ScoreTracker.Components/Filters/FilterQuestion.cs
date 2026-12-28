namespace ScoreTracker.Components;

[Says("What the field asks, 30 ms after the last letter and at once after a press.")]
public sealed record FilterQuestion([property: Says("What stands there: at most 4,000 letters of it.")] string Text,
    [property: Says("The place of the caret. None when nobody is in the field: then all of it is judged, also a number at its end.")] int? Caret)
{
    [Says("The text as the last answer left it, when somebody has typed or pasted since. None after a press or a step back, and in the middle of a word a phone is still putting together: then nothing is written by itself.")]
    public string? Before { get; init; }

    [Says("The word a press hit, or a bare place for the word there.")]
    public FilterPlace? Pressed { get; init; }

    [Says("`Fits` at the caret, `Next` as if a space stood behind the last word, `List` for a list in any case, or `Run`: then all of it is judged, and when it doesn’t run the list fits where it goes on.")]
    public FilterWish Wish { get; init; }

    [Says("Somebody presses with a finger: no row is lit, and what can come next is a list of its own.")]
    public bool Finger { get; init; }

    [Says("The `Id`s of the rows that are in sight. They keep their places while the list is about the same.")]
    public IReadOnlyList<string> Open { get; init; } = [];

    [Says("The last three filters that ran here, the newest first.")]
    public IReadOnlyList<string> Recent { get; init; } = [];

    [Says("What’s looked for in the list of all fields, while that’s open. Then `Facts` are asked for.")]
    public string? Search { get; init; }

    [Says("The `Name` of the field that’s open in it.")]
    public string? Opened { get; init; }
}
