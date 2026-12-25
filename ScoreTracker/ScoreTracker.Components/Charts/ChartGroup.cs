namespace ScoreTracker.Components;

[Says("One tier of `Groups`. It’s drawn by `TierSection`.")]
public sealed record ChartGroup(
    [property: Says("“Strong”, “SSS+”, “Week of 10 Aug”.")] string Title,
    [property: Says("What’s in it, in the order you want.")] IReadOnlyList<ChartItem> Charts)
{
    [Says("The tier’s or the grade’s color.")]
    public TierColor Color { get; init; }

    [Says("At the right end: “12 of 18 passed”.")]
    public string? Note { get; init; }

    [Says("`false` for a plain heading.")]
    public bool Folds { get; init; } = true;

    [Says("How it starts for someone who hasn’t pressed it.")]
    public bool Open { get; init; } = true;

    [Says("A settings key. Folded or open, it’s kept under it.")]
    public string? RememberAs { get; init; }

    [Says("Its name waits at the top while you’re among its charts. Only on a page without a FolderPicker.")]
    public bool Sticks { get; init; }
}
