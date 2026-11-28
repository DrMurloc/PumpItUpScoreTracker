namespace ScoreTracker.ChartComments.Contracts;

public enum CommentAudienceKind
{
    Public,

    Private,

    Community
}

[ExcludeFromCodeCoverage]
public readonly record struct CommentAudience
{
    private CommentAudience(CommentAudienceKind kind, Guid? communityId)
    {
        Kind = kind;
        CommunityId = communityId;
    }

    public CommentAudienceKind Kind { get; }

    public Guid? CommunityId { get; }

    public static CommentAudience Public { get; } = new(CommentAudienceKind.Public, null);

    public static CommentAudience Private { get; } = new(CommentAudienceKind.Private, null);

    public static CommentAudience Community(Guid communityId)
    {
        if (communityId == Guid.Empty)
            throw new ArgumentException("A community audience needs a community.", nameof(communityId));

        return new CommentAudience(CommentAudienceKind.Community, communityId);
    }

    public bool IsPrivate => Kind == CommentAudienceKind.Private;

    public bool IsPublic => Kind == CommentAudienceKind.Public;

    public override string ToString()
    {
        return Kind == CommentAudienceKind.Community ? $"{Kind}:{CommunityId}" : Kind.ToString();
    }
}
