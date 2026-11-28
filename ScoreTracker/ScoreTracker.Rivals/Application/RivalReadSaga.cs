using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Rivals.Application;

internal sealed class RivalReadSaga :
    IRequestHandler<SearchRivalCandidatesQuery, IReadOnlyList<RivalCandidateRecord>>,
    IRequestHandler<SearchRivalTagsQuery, IReadOnlyList<string>>,
    IRequestHandler<GetRivalScoresForChartsQuery, RivalChartScores>,
    IRequestHandler<GetPlayerHeadToHeadQuery, RivalHeadToHeadRecord?>,
    IRequestHandler<GetMyRivalHighlightsQuery, IEnumerable<PlayerHighlightRecord>>
{
    private readonly IChartRepository _charts;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly RivalSubjectResolver _resolver;
    private readonly IRivalRepository _rivals;
    private readonly RivalScoreReader _rivalScores;
    private readonly IScoreReader _scores;
    private readonly IUserReader _users;
    private readonly IPlayerVisibilityReader _visibility;

    public RivalReadSaga(IRivalRepository rivals, RivalSubjectResolver resolver, RivalScoreReader rivalScores,
        IPlayerVisibilityReader visibility, IScoreReader scores, IUserReader users, IChartRepository charts,
        IMediator mediator, ICurrentUserAccessor currentUser)
    {
        _rivals = rivals;
        _resolver = resolver;
        _rivalScores = rivalScores;
        _visibility = visibility;
        _scores = scores;
        _users = users;
        _charts = charts;
        _mediator = mediator;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<RivalCandidateRecord>> Handle(SearchRivalCandidatesQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn || string.IsNullOrWhiteSpace(request.Term))
            return Array.Empty<RivalCandidateRecord>();

        var me = _currentUser.User.Id;
        var hits = await _mediator.Send(
            new ScoreTracker.Identity.Contracts.Queries.SearchPlayersQuery(request.Term, request.Take + 1),
            cancellationToken);

        var already = (await _rivals.GetRivalsOwnedBy(me, cancellationToken))
            .Where(e => e.TargetUserId != null).Select(e => e.TargetUserId!.Value).ToHashSet();

        return hits
            .Where(h => h.UserId != me)
            .Take(request.Take)
            .Select(h => new RivalCandidateRecord(h.UserId, h.Name.ToString(), h.Avatar, h.Visibility.IsPublic,
                h.Visibility.SharedCommunities.Count > 0, already.Contains(h.UserId)))
            .ToArray();
    }

    public async Task<IReadOnlyList<string>> Handle(SearchRivalTagsQuery request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Term)) return Array.Empty<string>();

        return (await _mediator.Send(
                new SearchOfficialBoardTagsQuery(request.Mix, request.Term, request.Take), cancellationToken))
            .Select(p => p.Username)
            .ToArray();
    }

    public async Task<RivalChartScores> Handle(GetRivalScoresForChartsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return RivalChartScores.Empty;
        var rivals = await MyRivals(request.Mix, cancellationToken);
        return await _rivalScores.Read(rivals, request.Mix, request.ChartIds, cancellationToken);
    }

    public async Task<RivalHeadToHeadRecord?> Handle(GetPlayerHeadToHeadQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return null;
        var me = _currentUser.User.Id;
        if (request.OpponentUserId == me) return null;

        var opponent = await _users.GetUser(request.OpponentUserId, cancellationToken);
        if (opponent == null) return null;
        var visibility = (await _visibility.GetAudience(me, cancellationToken)).Describe(opponent.Id, opponent.IsPublic);
        if (!visibility.CanView) return null;

        var subject = new HeadToHeadSubject(opponent.Id, opponent.Name.ToString(), opponent.ProfileImage);
        return await SiteHeadToHead(subject, request.Mix, me, opponent.Id, request.ChartType, request.Level,
            cancellationToken);
    }

    private sealed record Side(int? Score, PhoenixPlate? Plate, XXLetterGrade? Grade);

    private async Task<IReadOnlyDictionary<Guid, Side>> ComparableBests(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring())
            return (await _scores.GetBestXXAttempts(mix, userId, cancellationToken))
                .Where(b => b.BestAttempt is { IsBroken: false })
                .ToDictionary(b => b.Chart.Id,
                    b => new Side((int?)b.BestAttempt!.Score, null, b.BestAttempt.LetterGrade));

        return (await _scores.GetBestScores(mix, userId, cancellationToken))
            .Where(s => s.Score != null && !s.IsBroken)
            .ToDictionary(s => s.ChartId, s => new Side((int)s.Score!.Value, s.Plate, null));
    }

    private async Task<RivalHeadToHeadRecord> SiteHeadToHead(HeadToHeadSubject subject, MixEnum mix, Guid me,
        Guid them, ChartType? chartType, DifficultyLevel? level, CancellationToken cancellationToken)
    {
        var mine = await ComparableBests(mix, me, cancellationToken);
        var theirs = await ComparableBests(mix, them, cancellationToken);

        IEnumerable<Guid> universe = chartType != null && level != null
            ? (await _charts.GetCharts(mix, level, chartType, null, cancellationToken)).Select(c => c.Id)
            : mine.Keys.Union(theirs.Keys);

        var rows = new List<RivalHeadToHeadRow>();
        foreach (var chartId in universe.Distinct())
        {
            var hasMine = mine.TryGetValue(chartId, out var my);
            var hasTheirs = theirs.TryGetValue(chartId, out var their);
            if (!hasMine && !hasTheirs) continue;
            rows.Add(new RivalHeadToHeadRow(chartId, hasMine ? my!.Score : null, hasTheirs ? their!.Score : null,
                RivalScoreSource.Site, hasMine ? my!.Plate : null, false, hasTheirs ? their!.Plate : null, false,
                hasMine ? my!.Grade : null, hasTheirs ? their!.Grade : null));
        }

        return Tally(subject, rows, mix.UsesLegacyScoring());
    }

    private static RivalHeadToHeadRecord Tally(HeadToHeadSubject subject, IReadOnlyList<RivalHeadToHeadRow> rows,
        bool isLegacy)
    {
        bool HasMine(RivalHeadToHeadRow r) => isLegacy ? r.YourLegacyGrade != null : r.YourScore != null;
        bool HasTheirs(RivalHeadToHeadRow r) => isLegacy ? r.TheirLegacyGrade != null : r.TheirScore != null;
        bool Comparable(RivalHeadToHeadRow r) => HasMine(r) && HasTheirs(r);

        int Margin(RivalHeadToHeadRow r)
        {
            var byScore = (r.YourScore ?? 0).CompareTo(r.TheirScore ?? 0);
            if (!isLegacy || byScore != 0) return byScore;

            return ((int)r.YourLegacyGrade!.Value).CompareTo((int)r.TheirLegacyGrade!.Value);
        }

        var comparable = rows.Where(Comparable).ToArray();
        var onlyMine = rows.Where(r => HasMine(r) && !HasTheirs(r)).ToArray();
        var onlyTheirs = rows.Where(r => !HasMine(r) && HasTheirs(r)).ToArray();

        var ordered = comparable
            .OrderByDescending(r => (r.TheirScore ?? 0) - (r.YourScore ?? 0))
            .ThenByDescending(r => ((int?)r.TheirLegacyGrade ?? 0) - ((int?)r.YourLegacyGrade ?? 0))
            .Concat(onlyTheirs.OrderByDescending(r => r.TheirScore ?? 0)
                .ThenByDescending(r => (int?)r.TheirLegacyGrade ?? 0))
            .Concat(onlyMine.OrderByDescending(r => r.YourScore ?? 0)
                .ThenByDescending(r => (int?)r.YourLegacyGrade ?? 0))
            .ToArray();

        return new RivalHeadToHeadRecord(subject,
            comparable.Count(r => Margin(r) > 0),
            comparable.Count(r => Margin(r) < 0),
            comparable.Length, ordered,
            onlyMine.Length, onlyTheirs.Length);
    }

    public async Task<IEnumerable<PlayerHighlightRecord>> Handle(GetMyRivalHighlightsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return Array.Empty<PlayerHighlightRecord>();

        var userIds = (await _rivals.GetRivalsOwnedBy(_currentUser.User.Id, cancellationToken))
            .Where(e => e.TargetUserId != null)
            .Select(e => e.TargetUserId!.Value)
            .Distinct()
            .ToArray();
        if (userIds.Length == 0) return Array.Empty<PlayerHighlightRecord>();

        return await _mediator.Send(new GetPlayerHighlightsQuery(userIds, request.Mix, request.Take),
            cancellationToken);
    }

    private async Task<IReadOnlyList<RivalSubject>> MyRivals(MixEnum mix, CancellationToken cancellationToken)
    {
        var edges = await _rivals.GetRivalsOwnedBy(_currentUser.User.Id, cancellationToken);
        return await _resolver.Resolve(edges, mix, cancellationToken);
    }

}
