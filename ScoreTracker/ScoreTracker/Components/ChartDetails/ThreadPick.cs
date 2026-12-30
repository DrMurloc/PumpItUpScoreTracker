using ScoreTracker.ChartComments.Contracts;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record ThreadPick(Guid? Comment, CommentAudience? Audience)
{
    public bool TakesTheFocus { get; init; }
}
