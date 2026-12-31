using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Translations.Contracts.Messages;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartComments.Application;

internal sealed class CommentSaga :
    IRequestHandler<PostCommentCommand, Guid>,
    IRequestHandler<ReplyToCommentCommand, Guid>,
    IRequestHandler<EditCommentCommand>,
    IRequestHandler<DeleteCommentCommand>,
    IRequestHandler<RemoveCommentCommand>,
    IRequestHandler<VoteOnCommentCommand>,
    IRequestHandler<AcceptCommentTermsCommand>,
    IRequestHandler<GetChartCommentsQuery, CommentPageRecord>,
    IRequestHandler<GetChartCommentMarksQuery, IReadOnlyList<CommentRecord>>,
    IRequestHandler<GetChartCommentScopeCountsQuery, IReadOnlyList<CommentScopeCountRecord>>,
    IRequestHandler<GetMyCommentScopesQuery, IReadOnlyList<CommentScopeRecord>>,
    IRequestHandler<GetCommentConsentQuery, CommentConsentRecord>,
    IRequestHandler<GetMyCommentTextQuery, string?>
{
    internal const int TermsVersion = 1;

    private const string WorldCommunityName = "World";

    private readonly IBus _bus;
    private readonly IMemoryCache _cache;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ICommentConsentRepository _consents;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly ICommentRepository _comments;
    private readonly ICommentReportRepository _reports;
    private readonly ICommentRenderingRepository _renderings;
    private readonly ICommentRestrictionRepository _restrictions;
    private readonly ILanguageModelBatchClient _translationClient;
    private readonly IUserReader _users;

    public CommentSaga(ICommentRepository comments, ICommentConsentRepository consents,
        ICommentReportRepository reports, ICommentRestrictionRepository restrictions,
        ICommentRenderingRepository renderings, ICurrentUserAccessor currentUser,
        IDateTimeOffsetAccessor clock, IMediator mediator, IUserReader users, IMemoryCache cache,
        IBus bus, ILanguageModelBatchClient translationClient)
    {
        _translationClient = translationClient;
        _comments = comments;
        _consents = consents;
        _reports = reports;
        _restrictions = restrictions;
        _renderings = renderings;
        _currentUser = currentUser;
        _clock = clock;
        _mediator = mediator;
        _users = users;
        _cache = cache;
        _bus = bus;
    }

    private Guid ViewerId => _currentUser.IsLoggedIn ? _currentUser.User.Id : Guid.Empty;

    public async Task<Guid> Handle(PostCommentCommand request, CancellationToken cancellationToken)
    {
        var author = RequireSignedIn();
        await EnsureMayWriteTo(request.Audience, author, cancellationToken);
        await EnsureMayPostTo(request.Audience, cancellationToken);
        await EnsureHasAgreedFor(request.Audience, cancellationToken);

        var comment = Comment.Post(request.ChartId, author, request.Audience, request.Text, _clock.Now,
            request.AnchorAt);
        if (!comment.Audience.IsPrivate) comment.StampTranslationQueued(_clock.Now);
        await _comments.Save(comment, cancellationToken);
        await QueueForTranslation(comment, cancellationToken);

        return comment.Id;
    }

    public async Task<Guid> Handle(ReplyToCommentCommand request, CancellationToken cancellationToken)
    {
        var author = RequireSignedIn();
        var parent = await _comments.GetById(request.ParentCommentId, cancellationToken)
                     ?? throw new CommentNotAllowedException("That comment is no longer there.");

        var root = parent.IsRoot
            ? parent
            : await _comments.GetById(parent.ParentCommentId!.Value, cancellationToken)
              ?? throw new CommentNotAllowedException("That comment is no longer there.");

        await EnsureMayWriteTo(root.Audience, author, cancellationToken);
        await EnsureMayPostTo(root.Audience, cancellationToken);
        await EnsureHasAgreedFor(root.Audience, cancellationToken);

        var reply = Comment.Reply(root, author, request.Text, _clock.Now);
        if (!reply.Audience.IsPrivate) reply.StampTranslationQueued(_clock.Now);
        await _comments.Save(reply, cancellationToken);
        await QueueForTranslation(reply, cancellationToken);

        return reply.Id;
    }

    public async Task Handle(EditCommentCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        var comment = await Load(request.CommentId, cancellationToken);

        await EnsureMayWriteTo(comment.Audience, actor, cancellationToken);

        var replaced = comment.Edit(actor, request.Text, _clock.Now);
        if (!comment.Audience.IsPrivate) comment.StampTranslationQueued(_clock.Now);

        await _comments.WriteRevision(comment.Id, replaced, _clock.Now, cancellationToken);
        await _comments.Save(comment, cancellationToken);

        if (!comment.Audience.IsPrivate)
        {
            await _renderings.DeleteFor(comment.Id, cancellationToken);
            await QueueForTranslation(comment, cancellationToken);
        }
    }

    public async Task Handle(DeleteCommentCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        var comment = await Load(request.CommentId, cancellationToken);

        comment.DeleteByAuthor(actor, _clock.Now);
        await _comments.Save(comment, cancellationToken);
        await DiscardTranslation(comment, cancellationToken);
    }

    public async Task Handle(RemoveCommentCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        var comment = await Load(request.CommentId, cancellationToken);
        await EnsureMayModerate(comment, cancellationToken);

        comment.RemoveByModerator(actor, _clock.Now);
        await _comments.Save(comment, cancellationToken);
        await DiscardTranslation(comment, cancellationToken);

        foreach (var report in await _reports.GetOpenForComment(comment.Id, cancellationToken))
        {
            report.ResolveEverywhere(actor, _clock.Now);
            await _reports.Save(report, cancellationToken);
        }
    }

    public async Task Handle(VoteOnCommentCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        var comment = await Load(request.CommentId, cancellationToken);
        comment.EnsureCanBeVotedOnBy(actor);

        if (request.Voted) await _comments.AddVote(comment.Id, actor, _clock.Now, cancellationToken);
        else await _comments.RemoveVote(comment.Id, actor, cancellationToken);
    }

    public async Task Handle(AcceptCommentTermsCommand request, CancellationToken cancellationToken)
    {
        var actor = RequireSignedIn();
        await _consents.Record(actor, TermsVersion, request.ConsentedToPublicIdentity, _clock.Now,
            cancellationToken);
    }

    public async Task<CommentPageRecord> Handle(GetChartCommentsQuery request,
        CancellationToken cancellationToken)
    {
        var viewer = ViewerId;
        if (request.Audience.IsPrivate && viewer == Guid.Empty)
            return new CommentPageRecord(Array.Empty<CommentRecord>(), 0, false);

        var rows = await _comments.GetForChart(request.ChartId, request.Audience, viewer, request.Sort,
            request.TakeRoots, cancellationToken);
        var totalRoots = await _comments.CountRoots(request.ChartId, request.Audience, viewer,
            cancellationToken);

        var roots = await ProjectThreads(rows, request.Audience, request.ReaderLocale, request.PreferredLocale,
            viewer, cancellationToken);

        return new CommentPageRecord(roots, totalRoots, totalRoots > request.TakeRoots,
            !request.Audience.IsPrivate && _translationClient.IsConfigured);
    }

    public async Task<IReadOnlyList<CommentRecord>> Handle(GetChartCommentMarksQuery request,
        CancellationToken cancellationToken)
    {
        var viewer = ViewerId;
        if (request.Audience.IsPrivate && viewer == Guid.Empty) return Array.Empty<CommentRecord>();

        var rows = await _comments.GetAnchoredForChart(request.ChartId, request.Audience, viewer,
            cancellationToken);

        return await ProjectThreads(rows, request.Audience, request.ReaderLocale, request.PreferredLocale,
            viewer, cancellationToken);
    }

    public async Task<IReadOnlyList<CommentScopeCountRecord>> Handle(GetChartCommentScopeCountsQuery request,
        CancellationToken cancellationToken)
    {
        var scopes = _currentUser.IsLoggedIn
            ? await Handle(new GetMyCommentScopesQuery(), cancellationToken)
            : new[] { new CommentScopeRecord(CommentAudience.Public, Name.From("Public")) };
        var counts = await _comments.CountAnchoredForChart(request.ChartId, ViewerId,
            scopes.Select(scope => scope.Audience).ToArray(), cancellationToken);

        return scopes
            .Select(scope => new CommentScopeCountRecord(scope.Audience,
                counts.TryGetValue(scope.Audience, out var count) ? count : 0))
            .ToArray();
    }

    private async Task<CommentRecord[]> ProjectThreads(IReadOnlyList<CommentRow> rows, CommentAudience audience,
        string? readerLocale, string? preferredLocale, Guid viewer, CancellationToken cancellationToken)
    {
        var trust = new LinkTrust(await ToolHostAllowlist.Get(_cache, _mediator, cancellationToken));
        var translationArmed = _translationClient.IsConfigured;
        var renderings = audience.IsPrivate
            ? new Dictionary<Guid, CommentRenderingRow[]>()
            : (await _renderings.GetFor(rows.Select(r => r.Id).ToArray(), cancellationToken))
            .GroupBy(r => r.CommentId)
            .ToDictionary(g => g.Key, g => g.ToArray());
        var authors = (await _users.GetUsers(
                rows.Select(r => r.UserId).Where(id => id != Guid.Empty).Distinct(), cancellationToken))
            .ToDictionary(u => u.Id);
        var moderation = await ModerationContextFor(audience, viewer, cancellationToken);

        var repliesByRoot = rows.Where(r => r.ParentCommentId != null)
            .GroupBy(r => r.ParentCommentId!.Value)
            .ToDictionary(g => g.Key, g => g.ToArray());

        return rows.Where(r => r.ParentCommentId == null)
            .Select(root =>
            {
                var replies = (repliesByRoot.TryGetValue(root.Id, out var found)
                        ? found.Where(reply => reply.DeletedAt == null)
                        : Enumerable.Empty<CommentRow>())
                    .Select(reply => Project(reply, audience, readerLocale, preferredLocale, trust, authors,
                        viewer, moderation, renderings, translationArmed, Array.Empty<CommentRecord>()))
                    .ToArray();

                return Project(root, audience, readerLocale, preferredLocale, trust, authors, viewer,
                    moderation, renderings, translationArmed, replies);
            })
            .Where(record => record.Deletion == null || record.Replies.Count > 0)
            .ToArray();
    }

    public async Task<IReadOnlyList<CommentScopeRecord>> Handle(GetMyCommentScopesQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return Array.Empty<CommentScopeRecord>();

        var locked = _currentUser.User.IsContentLocked;
        var mutedIn = (await _restrictions.GetActiveForUser(_currentUser.User.Id, cancellationToken))
            .Select(mute => mute.CommunityId)
            .ToHashSet();

        var scopes = new List<CommentScopeRecord>
        {
            new(CommentAudience.Public, Name.From("Public"), !locked),
            new(CommentAudience.Private, Name.From("Notes"))
        };

        scopes.AddRange((await _mediator.Send(new GetMyCommunitiesQuery(), cancellationToken))
            .Where(community => !community.IsRegional && community.CommunityName != WorldCommunityName)
            .OrderBy(community => community.CommunityName.ToString())
            .Select(community => new CommentScopeRecord(
                CommentAudience.Community(community.CommunityId), community.CommunityName,
                !locked && !mutedIn.Contains(community.CommunityId))));

        return scopes;
    }

    public async Task<CommentConsentRecord> Handle(GetCommentConsentQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return new CommentConsentRecord(false, false);

        if (request.Audience.IsPrivate) return new CommentConsentRecord(false, false);

        var consent = await _consents.GetFor(_currentUser.User.Id, cancellationToken);
        var needsTerms = consent == null || consent.TermsVersion != TermsVersion;
        var needsIdentity = request.Audience.IsPublic
                            && !_currentUser.User.IsPublic
                            && consent?.ConsentedToPublicIdentityAt == null;

        return new CommentConsentRecord(needsTerms, needsIdentity);
    }

    public async Task<string?> Handle(GetMyCommentTextQuery request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return null;
        var comment = await _comments.GetById(request.CommentId, cancellationToken);

        return comment != null && !comment.IsDeleted && comment.UserId == _currentUser.User.Id
            ? comment.Text
            : null;
    }

    private CommentRecord Project(CommentRow row, CommentAudience audience, string? readerLocale,
        string? preferredLocale, LinkTrust trust, Dictionary<Guid, User> authors, Guid viewer,
        ModerationContext moderation, Dictionary<Guid, CommentRenderingRow[]> renderings,
        bool translationArmed, IReadOnlyList<CommentRecord> replies)
    {
        var isNote = audience.IsPrivate || row.IsNote;
        var deletion = DeletionOf(row);
        var author = row.UserId != Guid.Empty && authors.TryGetValue(row.UserId, out var found) ? found : null;
        var translation = deletion == null && !isNote
            ? ResolveTranslation(row, trust,
                renderings.TryGetValue(row.Id, out var mine) ? mine : Array.Empty<CommentRenderingRow>(),
                readerLocale, preferredLocale,
                translationArmed && CommentTranslationPolicy.PromiseStands(row.TranslationQueuedAt, _clock.Now),
                out var body)
            : null;

        return new CommentRecord(
            row.Id,
            row.ChartId,
            deletion == null ? row.UserId : null,
            deletion == null ? author?.Name : null,
            deletion == null ? author?.Country : null,
            deletion == null ? author?.ProfileImage : null,
            deletion != null ? Array.Empty<CommentSpan>()
            : translation != null && translation.BodyIsTranslated ? BodyOf(row, translation, renderings, trust)
            : CommentText.Parse(row.Text, trust),
            deletion == null ? row.Votes : 0,
            deletion == null && row.ViewerVoted,
            deletion == null && viewer != Guid.Empty && viewer == row.UserId,
            deletion == null && !isNote && viewer != Guid.Empty && viewer != row.UserId &&
            moderation.MayModerateAuthor(row.UserId),
            row.CreatedAt,
            deletion == null ? row.EditedAt : null,
            deletion,
            replies,
            translation,
            row.ParentCommentId == null ? row.AnchorAt : null,
            isNote);
    }

    private static CommentTranslationRecord ResolveTranslation(CommentRow row, LinkTrust trust,
        IReadOnlyList<CommentRenderingRow> mine, string? readerLocale, string? preferredLocale,
        bool promiseStands, out IReadOnlyList<CommentSpan> originalBody)
    {
        var available = mine.Select(rendering => rendering.Locale).OrderBy(l => l, StringComparer.Ordinal)
            .ToArray();
        var resolution = CommentDisplayResolution.Resolve(readerLocale, preferredLocale,
            row.SourceLanguage, available, promiseStands);
        var translated = resolution.RenderingLocale != null;
        originalBody = translated ? CommentText.Parse(row.Text, trust) : Array.Empty<CommentSpan>();

        return new CommentTranslationRecord(row.SourceLanguage, translated, resolution.RenderingLocale,
            originalBody, available, resolution.Pending);
    }

    private static IReadOnlyList<CommentSpan> BodyOf(CommentRow row,
        CommentTranslationRecord translation, Dictionary<Guid, CommentRenderingRow[]> renderings,
        LinkTrust trust)
    {
        var text = renderings[row.Id].First(r => r.Locale == translation.BodyLocale).Text;

        return CommentText.Parse(text, trust);
    }

    private async Task<ModerationContext> ModerationContextFor(CommentAudience audience, Guid viewer,
        CancellationToken cancellationToken)
    {
        var isAdmin = _currentUser.IsLoggedIn && _currentUser.User.IsAdmin;
        if (viewer == Guid.Empty || audience.IsPrivate)
            return new ModerationContext(false, null, CommunityPermission.None, null);
        if (audience.Kind != CommentAudienceKind.Community || audience.CommunityId == null)
            return new ModerationContext(isAdmin, null, CommunityPermission.None, null);

        var (role, permissions) = await CommunityStanding.Mine(_mediator, audience.CommunityId.Value,
            cancellationToken);
        var couldModerate = isAdmin || role == CommunityRole.Creator ||
                            (role == CommunityRole.Admin &&
                             permissions.HasFlag(CommunityPermission.ModerateComments));
        var authorRoles = couldModerate
            ? await CommunityStanding.MemberRoles(_mediator, audience.CommunityId.Value, cancellationToken)
            : null;

        return new ModerationContext(isAdmin, role, permissions, authorRoles);
    }

    private sealed record ModerationContext(
        bool IsSiteAdmin,
        CommunityRole? MyRole,
        CommunityPermission MyPermissions,
        IReadOnlyDictionary<Guid, CommunityRole>? AuthorRoles)
    {
        public bool MayModerateAuthor(Guid authorId)
        {
            return CommentModerationAuthority.MayRemove(IsSiteAdmin, MyRole, MyPermissions,
                AuthorRoles?.RoleOf(authorId));
        }
    }

    private async Task EnsureMayModerate(Comment comment, CancellationToken cancellationToken)
    {
        if (_currentUser.User.IsAdmin) return;
        if (comment.Audience.Kind != CommentAudienceKind.Community || comment.Audience.CommunityId == null)
            throw new CommentNotAllowedException("You cannot remove that comment.");

        var communityId = comment.Audience.CommunityId.Value;
        var (role, permissions) = await CommunityStanding.Mine(_mediator, communityId, cancellationToken);
        var roles = await CommunityStanding.MemberRoles(_mediator, communityId, cancellationToken);

        if (!CommentModerationAuthority.MayRemove(false, role, permissions, roles.RoleOf(comment.UserId)))
            throw new CommentNotAllowedException("You cannot remove that comment.");
    }

    private async Task EnsureMayWriteTo(CommentAudience audience, Guid author,
        CancellationToken cancellationToken)
    {
        if (audience.IsPrivate) return;

        if (_currentUser.User.IsContentLocked)
            throw new CommentNotAllowedException("Your account can't post comments right now.");

        if (audience.Kind == CommentAudienceKind.Community && audience.CommunityId != null &&
            await _restrictions.GetActive(author, audience.CommunityId.Value, cancellationToken) != null)
            throw new CommentNotAllowedException("You can't comment in this community right now.");
    }

    private static CommentDeletion? DeletionOf(CommentRow row)
    {
        if (row.DeletedAt == null) return null;
        if (row.UserId == Guid.Empty) return CommentDeletion.ByDeletedAccount;

        return row.DeletedByUserId == row.UserId ? CommentDeletion.ByAuthor : CommentDeletion.ByModerator;
    }

    private async Task QueueForTranslation(Comment comment, CancellationToken cancellationToken)
    {
        if (comment.Audience.IsPrivate) return;

        await _bus.Publish(new QueueTextForTranslationCommand(CommentSourceKeys.For(comment.Id),
            CommentText.ExtractLinks(comment.Text).Text), cancellationToken);
    }

    private async Task DiscardTranslation(Comment comment, CancellationToken cancellationToken)
    {
        if (comment.Audience.IsPrivate) return;

        await _renderings.DeleteFor(comment.Id, cancellationToken);
        await _bus.Publish(new DiscardTranslationRequestsCommand(
            new[] { CommentSourceKeys.For(comment.Id) }), cancellationToken);
    }

    private Guid RequireSignedIn()
    {
        if (!_currentUser.IsLoggedIn) throw new CommentNotAllowedException("Sign in to comment.");

        return _currentUser.User.Id;
    }

    private async Task<Comment> Load(Guid commentId, CancellationToken cancellationToken)
    {
        return await _comments.GetById(commentId, cancellationToken)
               ?? throw new CommentNotAllowedException("That comment is no longer there.");
    }

    private async Task EnsureMayPostTo(CommentAudience audience, CancellationToken cancellationToken)
    {
        if (audience.Kind != CommentAudienceKind.Community) return;

        var scopes = await Handle(new GetMyCommentScopesQuery(), cancellationToken);
        if (scopes.Any(scope => scope.Audience == audience)) return;

        throw new CommentNotAllowedException("You are not a member of that community.");
    }

    private async Task EnsureHasAgreedFor(CommentAudience audience, CancellationToken cancellationToken)
    {
        if ((await Handle(new GetCommentConsentQuery(audience), cancellationToken)).NeedsAnything)
            throw new CommentNotAllowedException("Agree to the comment rules first.");
    }
}
