using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.ChartComments.Domain;

internal sealed class Comment
{
    private Comment(CommentState state)
    {
        Id = state.Id;
        ChartId = state.ChartId;
        UserId = state.UserId;
        Audience = state.Audience;
        ParentCommentId = state.ParentCommentId;
        Text = state.Text;
        CreatedAt = state.CreatedAt;
        EditedAt = state.EditedAt;
        DeletedAt = state.DeletedAt;
        DeletedByUserId = state.DeletedByUserId;
        SourceLanguage = state.SourceLanguage;
        TranslationQueuedAt = state.TranslationQueuedAt;
        AnchorAt = state.AnchorAt;
    }

    public Guid Id { get; }
    public Guid ChartId { get; }

    public Guid UserId { get; private set; }

    public CommentAudience Audience { get; }

    public Guid? ParentCommentId { get; }

    public string Text { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? EditedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedByUserId { get; private set; }

    public string? SourceLanguage { get; private set; }

    public DateTimeOffset? TranslationQueuedAt { get; private set; }

    public decimal? AnchorAt { get; }

    public bool IsRoot => ParentCommentId == null;
    public bool IsDeleted => DeletedAt != null;

    public const decimal MaxAnchorSeconds = 3600m;

    public bool IsTombstoned => IsDeleted && UserId == Guid.Empty;

    public static Comment Post(Guid chartId, Guid userId, CommentAudience audience, string? text,
        DateTimeOffset now, decimal? anchorAt = null)
    {
        return new Comment(new CommentState(Guid.NewGuid(), chartId, RequireUser(userId), audience,
            null, RequireText(text), now, AnchorAt: RequireAnchor(anchorAt)));
    }

    public static Comment Reply(Comment root, Guid userId, string? text, DateTimeOffset now)
    {
        if (root.Audience.IsPrivate)
            throw new CommentNotAllowedException("A personal note is not a conversation.");
        if (!root.IsRoot)
            throw new CommentNotAllowedException("Replies go on the comment that started the thread.");
        if (root.IsDeleted)
            throw new CommentNotAllowedException("That comment is no longer there.");

        return new Comment(new CommentState(Guid.NewGuid(), root.ChartId, RequireUser(userId),
            root.Audience, root.Id, RequireText(text), now));
    }

    public static Comment FromStorage(CommentState state)
    {
        return new Comment(state);
    }

    public string Edit(Guid actorId, string? text, DateTimeOffset now)
    {
        if (actorId != UserId || actorId == Guid.Empty)
            throw new CommentNotAllowedException("You can only edit your own comments.");
        if (IsDeleted)
            throw new CommentNotAllowedException("That comment is no longer there.");

        var previous = Text;
        Text = RequireText(text);
        EditedAt = now;
        SourceLanguage = null;

        return previous;
    }

    public void StampTranslationQueued(DateTimeOffset now)
    {
        TranslationQueuedAt = now;
    }

    public void DeleteByAuthor(Guid actorId, DateTimeOffset now)
    {
        if (actorId != UserId || actorId == Guid.Empty)
            throw new CommentNotAllowedException("You can only delete your own comments.");
        if (IsDeleted) return;

        DeletedAt = now;
        DeletedByUserId = actorId;
    }

    public void RemoveByModerator(Guid moderatorId, DateTimeOffset now)
    {
        if (Audience.IsPrivate)
            throw new CommentNotAllowedException("Personal notes are not moderated.");
        if (moderatorId == Guid.Empty)
            throw new CommentNotAllowedException("A removal needs a moderator.");
        if (IsDeleted) return;

        DeletedAt = now;
        DeletedByUserId = moderatorId;
    }

    public void TombstoneForPurge(DateTimeOffset now)
    {
        UserId = Guid.Empty;
        Text = string.Empty;
        DeletedByUserId = null;
        DeletedAt ??= now;
    }

    public void EnsureCanBeVotedOnBy(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new CommentNotAllowedException("Sign in to vote.");
        if (Audience.IsPrivate)
            throw new CommentNotAllowedException("Personal notes are not voted on.");
        if (IsDeleted)
            throw new CommentNotAllowedException("That comment is no longer there.");
        if (userId == UserId)
            throw new CommentNotAllowedException("You cannot vote on your own comment.");
    }

    public bool LeavesStub(bool hasReplies)
    {
        return IsDeleted && IsRoot && hasReplies;
    }

    private static decimal? RequireAnchor(decimal? anchorAt)
    {
        if (anchorAt == null) return null;
        if (anchorAt < 0 || anchorAt > MaxAnchorSeconds)
            throw new CommentNotAllowedException("That spot isn't on the chart.");

        return anchorAt;
    }

    private static string RequireText(string? text)
    {
        var normalized = CommentText.StripTrackingParameters(CommentText.Normalize(text));
        if (normalized.Length == 0)
            throw new CommentNotAllowedException("Write something first.");
        if (normalized.Length > CommentText.MaxLength)
            throw new CommentNotAllowedException(
                $"Comments are up to {CommentText.MaxLength} characters.");

        return normalized;
    }

    private static Guid RequireUser(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new CommentNotAllowedException("Sign in to comment.");

        return userId;
    }
}
