using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.ChartComments.Domain;

internal sealed class CommentRestriction
{
    public const int MaxReasonLength = 500;

    private CommentRestriction(CommentRestrictionState state)
    {
        Id = state.Id;
        UserId = state.UserId;
        CommunityId = state.CommunityId;
        RestrictedByUserId = state.RestrictedByUserId;
        Reason = state.Reason;
        CreatedAt = state.CreatedAt;
        LiftedAt = state.LiftedAt;
    }

    public Guid Id { get; }

    public Guid UserId { get; }

    public Guid CommunityId { get; }
    public Guid RestrictedByUserId { get; }
    public string? Reason { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? LiftedAt { get; private set; }

    public bool IsActive => LiftedAt == null;

    public static CommentRestriction Impose(Guid userId, Guid communityId, Guid restrictedByUserId,
        string? reason, DateTimeOffset now)
    {
        if (userId == Guid.Empty || restrictedByUserId == Guid.Empty)
            throw new CommentNotAllowedException("A mute needs a target and a moderator.");
        if (userId == restrictedByUserId)
            throw new CommentNotAllowedException("You cannot mute yourself.");

        var trimmed = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (trimmed?.Length > MaxReasonLength)
            throw new CommentNotAllowedException(
                $"Keep the reason under {MaxReasonLength} characters.");

        return new CommentRestriction(new CommentRestrictionState(Guid.NewGuid(), userId, communityId,
            restrictedByUserId, trimmed, now));
    }

    public static CommentRestriction FromStorage(CommentRestrictionState state)
    {
        return new CommentRestriction(state);
    }

    public void Lift(DateTimeOffset now)
    {
        LiftedAt ??= now;
    }
}
