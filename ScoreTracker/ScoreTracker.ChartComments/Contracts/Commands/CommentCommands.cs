using MediatR;

namespace ScoreTracker.ChartComments.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record PostCommentCommand(Guid ChartId, CommentAudience Audience, string Text,
    decimal? AnchorAt = null)
    : IRequest<Guid>;

[ExcludeFromCodeCoverage]
public sealed record ReplyToCommentCommand(Guid ParentCommentId, string Text) : IRequest<Guid>;

[ExcludeFromCodeCoverage]
public sealed record EditCommentCommand(Guid CommentId, string Text) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record DeleteCommentCommand(Guid CommentId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RemoveCommentCommand(Guid CommentId) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record VoteOnCommentCommand(Guid CommentId, bool Voted) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record AcceptCommentTermsCommand(bool ConsentedToPublicIdentity) : IRequest;
