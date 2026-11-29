using MediatR;

namespace ScoreTracker.ChartComments.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ReportCommentCommand(
    Guid CommentId,
    CommentReportReason Reason,
    string? ViewedLocale = null) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record DismissCommentReportCommand(Guid ReportId, CommentReportQueue Queue) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record RestrictCommentingCommand(Guid CommunityId, Guid UserId, string? Reason) : IRequest;

[ExcludeFromCodeCoverage]
public sealed record LiftCommentRestrictionCommand(Guid CommunityId, Guid UserId) : IRequest;
