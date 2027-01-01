namespace ScoreTracker.Components;

[Says("One thing on the wall. It’s always a link.")]
public sealed record WallRow(
    [property: Says("Its name. On a phone it has two lines.")] string Name,
    [property: Says("Where a press leads: its runs.")] string Href,
    [property: Says("Its days, the oldest first and today last. With fewer than thirty, those before the first are `Unknown`.")] IReadOnlyList<WallDay> Days)
{
    [Says("When it last ran, short: “5:45 AM”, “Sun”, “30 Nov”. Nothing, when it never has.")]
    public string? Last { get; init; }

    [Says("That run crashed.")]
    public bool LastBroke { get; init; }
}
