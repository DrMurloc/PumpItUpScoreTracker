namespace ScoreTracker.Components;

[Says("One comment as this reader may see it. The page fills it, and says what the reader may do: no part works that out.")]
public sealed record CommentItem(
    [property: Says("Its id, the same each time it’s read.")] Guid Id,
    [property: Says("When it was written.")] DateTimeOffset At)
{
    [Says("Who wrote it. A note has nobody here, and one that’s gone neither.")]
    public PlayerCard? By { get; init; }

    [Says("`You` on the reader’s own.")]
    public PlayerMark Mark { get; init; }

    [Says("A note: the reader’s own, gold, with a lock for a face.")]
    public bool IsNote { get; init; }

    [Says("What it says, in the reader’s language when there’s a translation.")]
    public IReadOnlyList<CommentPart> Words { get; init; } = [];

    [Says("What was written, when `Words` is a translation of it. Then it says so, and the original is one press away.")]
    public CommentOriginal? Original { get; init; }

    [Says("Its translation is on the way: “Queued for translation”.")]
    public bool IsQueued { get; init; }

    [Says("It was changed after it was posted.")]
    public bool IsEdited { get; init; }

    [Says("The second of the steps it’s about: 48.5 reads 0:48.")]
    public decimal? Second { get; init; }

    [Says("How many found it helpful.")]
    public int Likes { get; init; }

    [Says("The reader is one of them.")]
    public bool IsLiked { get; init; }

    [Says("What the reader may do: `Like`, `Answer`, `Edit`, `Delete`, `Report` and `Remove`, joined with `|`.")]
    public CommentRights May { get; init; }

    [Says("`Deleted` by its author, `Removed` by a moderator, or gone `WithItsAccount`. It says that and nothing else, and keeps its answers.")]
    public CommentGone Gone { get; init; }

    [Says("The answers to it, the oldest first. An answer has none of its own.")]
    public IReadOnlyList<CommentItem> Answers { get; init; } = [];
}
