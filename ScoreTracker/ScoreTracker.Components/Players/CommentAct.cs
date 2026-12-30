namespace ScoreTracker.Components;

[Says("What the reader did, for the page to send on.")]
public sealed record CommentAct([property: Says("`Post`, `Answer`, `Edit`, `Delete`, `Like`, `TakeLikeBack`, `Report`, `Remove` or `Agree`.")] CommentDeed Deed)
{
    [Says("The comment it was done to: for an answer, the one that’s answered. None for a new one and for what was agreed to.")]
    public CommentItem? To { get; init; }

    [Says("The words, for a new one, an answer or an edit.")]
    public string Text { get; init; } = "";

    [Says("Why it’s reported: the value of one of the `Reasons`.")]
    public string? Reason { get; init; }

    [Says("It was reported by somebody who was reading the original, not its translation.")]
    public bool ReadTheOriginal { get; init; }

    [Says("What was agreed to: all there was to agree to.")]
    public CommentNeeds Needs { get; init; }
}
