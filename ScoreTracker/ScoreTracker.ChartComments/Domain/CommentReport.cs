using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Domain.Exceptions;

namespace ScoreTracker.ChartComments.Domain;

internal sealed class CommentReport
{
    private CommentReport(CommentReportState state)
    {
        Id = state.Id;
        CommentId = state.CommentId;
        ReporterUserId = state.ReporterUserId;
        Reason = state.Reason;
        RenderingLocale = state.RenderingLocale;
        CreatedAt = state.CreatedAt;
        CommunityResolvedAt = state.CommunityResolvedAt;
        CommunityResolvedByUserId = state.CommunityResolvedByUserId;
        SiteResolvedAt = state.SiteResolvedAt;
        SiteResolvedByUserId = state.SiteResolvedByUserId;
    }

    public Guid Id { get; }
    public Guid CommentId { get; }
    public Guid ReporterUserId { get; }
    public CommentReportReason Reason { get; }

    public string? RenderingLocale { get; }

    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? CommunityResolvedAt { get; private set; }
    public Guid? CommunityResolvedByUserId { get; private set; }
    public DateTimeOffset? SiteResolvedAt { get; private set; }
    public Guid? SiteResolvedByUserId { get; private set; }

    public bool IsOpenForCommunity => CommunityResolvedAt == null;
    public bool IsOpenForSite => SiteResolvedAt == null;

    public static CommentReport File(Guid commentId, Guid reporterUserId, CommentReportReason reason,
        string? renderingLocale, DateTimeOffset now)
    {
        if (reporterUserId == Guid.Empty)
            throw new CommentNotAllowedException("Sign in to report a comment.");

        return new CommentReport(new CommentReportState(Guid.NewGuid(), commentId, reporterUserId,
            reason, renderingLocale, now));
    }

    public static CommentReport FromStorage(CommentReportState state)
    {
        return new CommentReport(state);
    }

    public void ResolveForCommunity(Guid moderatorId, DateTimeOffset now)
    {
        RequireResolver(moderatorId);
        if (CommunityResolvedAt != null) return;

        CommunityResolvedAt = now;
        CommunityResolvedByUserId = moderatorId;
    }

    public void ResolveForSite(Guid adminId, DateTimeOffset now)
    {
        RequireResolver(adminId);
        if (SiteResolvedAt != null) return;

        SiteResolvedAt = now;
        SiteResolvedByUserId = adminId;
    }

    public void ResolveEverywhere(Guid actorId, DateTimeOffset now)
    {
        ResolveForCommunity(actorId, now);
        ResolveForSite(actorId, now);
    }

    private static void RequireResolver(Guid actorId)
    {
        if (actorId == Guid.Empty)
            throw new CommentNotAllowedException("A resolution needs a moderator.");
    }
}
