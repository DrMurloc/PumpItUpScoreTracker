using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartComments.Application;

internal sealed class CommentModerationSaga :
    IRequestHandler<ReportCommentCommand>,
    IRequestHandler<DismissCommentReportCommand>,
    IRequestHandler<RestrictCommentingCommand>,
    IRequestHandler<LiftCommentRestrictionCommand>,
    IRequestHandler<GetOpenCommentReportsQuery, IReadOnlyList<ReportedCommentRecord>>,
    IRequestHandler<GetSiteReportedCommentsQuery, IReadOnlyList<SiteReportedCommentRecord>>,
    IRequestHandler<GetSiteReportedCommentCountQuery, int>,
    IRequestHandler<GetCommunityCommentRestrictionsQuery, IReadOnlyList<CommentRestrictionRecord>>
{
    private readonly IMemoryCache _cache;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ICommentRepository _comments;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly ICommentRenderingRepository _renderings;
    private readonly ICommentReportRepository _reports;
    private readonly ICommentRestrictionRepository _restrictions;
    private readonly IUserReader _users;

    public CommentModerationSaga(ICommentRepository comments, ICommentReportRepository reports,
        ICommentRestrictionRepository restrictions, ICommentRenderingRepository renderings,
        ICurrentUserAccessor currentUser,
        IDateTimeOffsetAccessor clock, IMediator mediator, IUserReader users, IMemoryCache cache)
    {
        _comments = comments;
        _reports = reports;
        _restrictions = restrictions;
        _renderings = renderings;
        _currentUser = currentUser;
        _clock = clock;
        _mediator = mediator;
        _users = users;
        _cache = cache;
    }

    public async Task Handle(ReportCommentCommand request, CancellationToken cancellationToken)
    {
        var reporter = RequireSignedIn();
        var comment = await _comments.GetById(request.CommentId, cancellationToken)
                      ?? throw new CommentNotAllowedException("That comment is no longer there.");

        if (comment.Audience.IsPrivate)
            throw new CommentNotAllowedException("Personal notes are not reported.");
        if (comment.IsDeleted)
            throw new CommentNotAllowedException("That comment is no longer there.");
        if (comment.UserId == reporter)
            throw new CommentNotAllowedException("You cannot report your own comment.");

        if (await _reports.HasOpenFrom(comment.Id, reporter, cancellationToken)) return;

        var viewed = request.ViewedLocale is { Length: > 0 and <= 20 } ? request.ViewedLocale : null;
        var report = CommentReport.File(comment.Id, reporter, request.Reason, viewed, _clock.Now);
        await _reports.Save(report, cancellationToken);
    }

    public async Task Handle(DismissCommentReportCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        var report = await _reports.GetById(request.ReportId, cancellationToken)
                     ?? throw new CommentNotAllowedException("That report is no longer there.");

        if (request.Queue == CommentReportQueue.Site)
        {
            if (!_currentUser.User.IsAdmin)
                throw new CommentNotAllowedException("That report is not on your desk.");
            report.ResolveForSite(actor, _clock.Now);
        }
        else
        {
            if (CommentReportRouting.IsSiteOnly(report.Reason))
                throw new CommentNotAllowedException("That report is not on your desk.");

            var comment = await _comments.GetById(report.CommentId, cancellationToken)
                          ?? throw new CommentNotAllowedException("That comment is no longer there.");
            await EnsureMayModerateInCommunity(comment, cancellationToken);
            report.ResolveForCommunity(actor, _clock.Now);
        }

        await _reports.Save(report, cancellationToken);
    }

    public async Task Handle(RestrictCommentingCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        await EnsureMayMute(request.CommunityId, request.UserId, cancellationToken);

        if (await _restrictions.GetActive(request.UserId, request.CommunityId, cancellationToken) != null)
            return;

        var mute = CommentRestriction.Impose(request.UserId, request.CommunityId, actor, request.Reason,
            _clock.Now);
        await _restrictions.Save(mute, cancellationToken);
    }

    public async Task Handle(LiftCommentRestrictionCommand request, CancellationToken cancellationToken)
    {
        RequireSignedIn();
        await EnsureMayMute(request.CommunityId, request.UserId, cancellationToken);

        var active = await _restrictions.GetActive(request.UserId, request.CommunityId, cancellationToken);
        if (active == null) return;

        active.Lift(_clock.Now);
        await _restrictions.Save(active, cancellationToken);
    }

    public async Task<IReadOnlyList<ReportedCommentRecord>> Handle(GetOpenCommentReportsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return Array.Empty<ReportedCommentRecord>();

        var moderated = (await _mediator.Send(new GetMyCommunityRolesQuery(), cancellationToken))
            .Where(role => role.Role == CommunityRole.Creator ||
                           (role.Role == CommunityRole.Admin &&
                            role.Permissions.HasFlag(CommunityPermission.ModerateComments)))
            .Where(role => request.CommunityId == null || role.CommunityId == request.CommunityId)
            .ToDictionary(role => role.CommunityId);
        if (moderated.Count == 0) return Array.Empty<ReportedCommentRecord>();

        var rows = await _reports.GetOpenForCommunities(moderated.Keys.ToArray(), cancellationToken);

        var kept = new List<ReportQueueRow>();
        foreach (var byCommunity in rows.GroupBy(row => row.CommunityId!.Value))
        {
            var mine = moderated[byCommunity.Key];
            var roles = await CommunityStanding.MemberRoles(_mediator, byCommunity.Key, cancellationToken);
            kept.AddRange(byCommunity.Where(row => CommentModerationAuthority.MayRemove(false,
                mine.Role, mine.Permissions, roles.RoleOf(row.AuthorUserId))));
        }

        var names = await NamesFor(kept.Select(row => row.CommunityId!.Value), cancellationToken);
        var users = await UsersFor(kept, cancellationToken);

        return kept.Select(row => new ReportedCommentRecord(row.ReportId, row.CommentId, row.ChartId,
                row.CommunityId!.Value, names.TryGetValue(row.CommunityId!.Value, out var name) ? name : (Name?)null,
                row.AuthorUserId, users.TryGetValue(row.AuthorUserId, out var author) ? author : (Name?)null,
                users.TryGetValue(row.ReporterUserId, out var reporter) ? reporter : (Name?)null,
                row.Reason, row.ReportedAt))
            .ToArray();
    }

    public async Task<IReadOnlyList<SiteReportedCommentRecord>> Handle(GetSiteReportedCommentsQuery request,
        CancellationToken cancellationToken)
    {
        RequireMaintainer();

        var rows = await _reports.GetOpenForSite(cancellationToken);
        var trust = new LinkTrust(await ToolHostAllowlist.Get(_cache, _mediator, cancellationToken));
        var names = await NamesFor(rows.Where(row => row.CommunityId != null)
            .Select(row => row.CommunityId!.Value), cancellationToken);
        var users = await UsersFor(rows, cancellationToken);
        var reportedRenderings = (await _renderings.GetFor(
                rows.Where(row => row.RenderingLocale != null).Select(row => row.CommentId).Distinct()
                    .ToArray(), cancellationToken))
            .ToDictionary(r => (r.CommentId, r.Locale), r => r.Text);

        return rows.Select(row => new SiteReportedCommentRecord(row.ReportId, row.CommentId, row.ChartId,
                row.CommunityId,
                row.CommunityId != null && names.TryGetValue(row.CommunityId.Value, out var name)
                    ? name
                    : (Name?)null,
                row.AuthorUserId, users.TryGetValue(row.AuthorUserId, out var author) ? author : (Name?)null,
                users.TryGetValue(row.ReporterUserId, out var reporter) ? reporter : (Name?)null,
                row.Reason, row.ReportedAt,
                CommentText.Parse(row.CommentText, trust),
                row.RenderingLocale,
                row.RenderingLocale != null &&
                reportedRenderings.TryGetValue((row.CommentId, row.RenderingLocale), out var saw)
                    ? CommentText.Parse(saw, trust)
                    : null))
            .ToArray();
    }

    public async Task<IReadOnlyList<CommentRestrictionRecord>> Handle(
        GetCommunityCommentRestrictionsQuery request, CancellationToken cancellationToken)
    {
        RequireSignedIn();
        var (role, permissions) = await CommunityStanding.Mine(_mediator, request.CommunityId,
            cancellationToken);
        var moderates = role == CommunityRole.Creator ||
                        (role == CommunityRole.Admin &&
                         permissions.HasFlag(CommunityPermission.ModerateComments));
        if (!moderates)
            throw new CommentNotAllowedException("That list is not yours to read.");

        var mutes = await _restrictions.GetActiveForCommunity(request.CommunityId, cancellationToken);
        var users = (await _users.GetUsers(
                mutes.SelectMany(m => new[] { m.UserId, m.RestrictedByUserId }).Distinct(),
                cancellationToken))
            .ToDictionary(u => u.Id, u => u.Name);

        return mutes.Select(mute => new CommentRestrictionRecord(mute.UserId,
                users.TryGetValue(mute.UserId, out var target) ? target : (Name?)null,
                mute.RestrictedByUserId,
                users.TryGetValue(mute.RestrictedByUserId, out var moderator) ? moderator : (Name?)null,
                mute.Reason, mute.CreatedAt))
            .ToArray();
    }

    public Task<int> Handle(GetSiteReportedCommentCountQuery request, CancellationToken cancellationToken)
    {
        RequireMaintainer();
        return _reports.CountOpenForSite(cancellationToken);
    }

    private void RequireMaintainer()
    {
        RequireSignedIn();
        if (!_currentUser.User.IsAdmin)
            throw new CommentNotAllowedException("That queue is not yours to read.");
    }

    private Guid RequireSignedIn()
    {
        if (!_currentUser.IsLoggedIn) throw new CommentNotAllowedException("Sign in first.");

        return _currentUser.User.Id;
    }

    private async Task EnsureMayModerateInCommunity(Comment comment, CancellationToken cancellationToken)
    {
        if (comment.Audience.Kind != CommentAudienceKind.Community || comment.Audience.CommunityId == null)
            throw new CommentNotAllowedException("That report is not on your desk.");

        var communityId = comment.Audience.CommunityId.Value;
        var (role, permissions) = await CommunityStanding.Mine(_mediator, communityId, cancellationToken);
        var roles = await CommunityStanding.MemberRoles(_mediator, communityId, cancellationToken);

        if (!CommentModerationAuthority.MayRemove(false, role, permissions, roles.RoleOf(comment.UserId)))
            throw new CommentNotAllowedException("That report is not on your desk.");
    }

    private async Task EnsureMayMute(Guid communityId, Guid targetUserId,
        CancellationToken cancellationToken)
    {
        var (role, permissions) = await CommunityStanding.Mine(_mediator, communityId, cancellationToken);
        var roles = await CommunityStanding.MemberRoles(_mediator, communityId, cancellationToken);

        if (!CommentModerationAuthority.MayMute(role, permissions, roles.RoleOf(targetUserId)))
            throw new CommentNotAllowedException("You cannot mute that member.");
    }

    private async Task<IReadOnlyDictionary<Guid, Name>> NamesFor(IEnumerable<Guid> communityIds,
        CancellationToken cancellationToken)
    {
        var distinct = communityIds.Distinct().ToArray();

        return distinct.Length == 0
            ? new Dictionary<Guid, Name>()
            : await _mediator.Send(new GetCommunityNamesQuery(distinct), cancellationToken);
    }

    private async Task<IReadOnlyDictionary<Guid, Name>> UsersFor(IEnumerable<ReportQueueRow> rows,
        CancellationToken cancellationToken)
    {
        var ids = rows.SelectMany(row => new[] { row.AuthorUserId, row.ReporterUserId })
            .Where(id => id != Guid.Empty)
            .Distinct();

        return (await _users.GetUsers(ids, cancellationToken)).ToDictionary(u => u.Id, u => u.Name);
    }
}
