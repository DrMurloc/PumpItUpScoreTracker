namespace ScoreTracker.Components;

internal sealed class JustWritten
{
    private HashSet<Guid>? _before;

    public Guid? Id { get; private set; }

    public void Begin(IReadOnlyList<CommentItem> now) => (_before, Id) = (now.Select(comment => comment.Id).ToHashSet(), null);

    public void Look(IReadOnlyList<CommentItem> now)
    {
        if (_before != null) Id ??= now.FirstOrDefault(comment => !_before.Contains(comment.Id) && (comment.IsNote || comment.Mark == PlayerMark.You))?.Id;
    }

    public void End() => _before = null;

    public void Forget() => (_before, Id) = (null, null);
}
