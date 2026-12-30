using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Rivals.Application;

internal sealed class PeerStandingReader : IPeerStandingReader,
    IRequestHandler<GetPeerStandingsQuery, IReadOnlyDictionary<Guid, PeerStanding>>,
    IRequestHandler<GetPeerStandingsForScoresQuery, IReadOnlyDictionary<ScoreOnChart, PeerStanding>>,
    IRequestHandler<GetScoresAmongPeersQuery, ScoresAmongPeers>,
    IRequestHandler<GetMyPeerRosterQuery, PeerList>,
    IRequestHandler<GetPeerSourceCatalogQuery, PeerSourceCatalog>,
    IRequestHandler<GetMyPeersInCountsQuery, PeersInCounts>
{
    private const string WorldCommunity = "World";
    private const int FullThousand = 1_000;
    private static readonly TimeSpan BandTtl = TimeSpan.FromHours(1);
    private static readonly TimeSpan ScoresTtl = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;
    private readonly IChartRepository _charts;
    private readonly ICommunityReader _communities;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IMediator _mediator;
    private readonly RivalSubjectResolver _resolver;
    private readonly RivalScoreReader _rivalScores;
    private readonly IRivalRepository _rivals;
    private readonly IScoreReader _scores;
    private readonly IOfficialPlacementReader _official;
    private readonly IPlayerStatsReader _stats;
    private readonly IUserReader _users;
    private readonly IPlayerVisibilityReader _visibility;

    public PeerStandingReader(IRivalRepository rivals, RivalSubjectResolver resolver, RivalScoreReader rivalScores,
        ICommunityReader communities, IPlayerStatsReader stats, IScoreReader scores, IChartRepository charts,
        IUserReader users, IPlayerVisibilityReader visibility, IMediator mediator,
        ICurrentUserAccessor currentUser, IMemoryCache cache, IOfficialPlacementReader official)
    {
        _rivals = rivals;
        _resolver = resolver;
        _rivalScores = rivalScores;
        _communities = communities;
        _stats = stats;
        _scores = scores;
        _charts = charts;
        _users = users;
        _visibility = visibility;
        _mediator = mediator;
        _currentUser = currentUser;
        _cache = cache;
        _official = official;
    }

    public Task<IReadOnlyDictionary<Guid, PeerStanding>> Handle(GetPeerStandingsQuery request,
        CancellationToken cancellationToken)
    {
        var viewer = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var subject = request.SubjectUserId ?? viewer;
        if (subject == null) return Task.FromResult(Empty);
        var selection = subject == viewer ? null : PeerSourceSelection.Default;
        return GetStandings(subject.Value, request.Mix, request.ChartIds, selection, cancellationToken);
    }

    public Task<IReadOnlyDictionary<ScoreOnChart, PeerStanding>> Handle(GetPeerStandingsForScoresQuery request,
        CancellationToken cancellationToken)
    {
        var viewer = _currentUser.IsLoggedIn ? _currentUser.User.Id : (Guid?)null;
        var subject = request.SubjectUserId ?? viewer;
        if (subject == null) return Task.FromResult(EmptyScores);
        var selection = subject == viewer ? null : PeerSourceSelection.Default;
        return GetStandingsForScores(subject.Value, request.Mix, request.Scores, selection, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, PeerStanding>> GetStandings(Guid userId, MixEnum mix,
        IReadOnlyCollection<Guid> chartIds, PeerSourceSelection? selection = null,
        CancellationToken cancellationToken = default)
    {
        if (chartIds.Count == 0 || mix.UsesLegacyScoring()) return Empty;
        selection ??= await ReadSelection(userId, cancellationToken);
        if (!selection.Any) return Empty;

        var bests = (await _scores.GetBestScoresWithGhosts(mix, userId, cancellationToken))
            .Where(b => b.Score != null && !b.IsBroken && chartIds.Contains(b.ChartId))
            .Select(b => new ScoreOnChart(b.ChartId, (int)b.Score!.Value))
            .ToArray();
        if (bests.Length == 0) return Empty;

        var standings = await GetStandingsForScores(userId, mix, bests, selection, cancellationToken);
        return standings.ToDictionary(kv => kv.Key.ChartId, kv => kv.Value);
    }

    public async Task<IReadOnlyDictionary<ScoreOnChart, PeerStanding>> GetStandingsForScores(Guid userId,
        MixEnum mix, IReadOnlyCollection<ScoreOnChart> scores, PeerSourceSelection? selection = null,
        CancellationToken cancellationToken = default)
    {
        if (scores.Count == 0 || mix.UsesLegacyScoring()) return EmptyScores;
        selection ??= await ReadSelection(userId, cancellationToken);
        if (!selection.Any) return EmptyScores;

        var chartIds = scores.Select(s => s.ChartId).Distinct().ToArray();
        var charts = (await _charts.GetCharts(mix, chartIds: chartIds, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);
        var result = new Dictionary<ScoreOnChart, PeerStanding>();
        foreach (var byType in scores.Distinct().Where(s => charts.ContainsKey(s.ChartId))
                     .GroupBy(s => charts[s.ChartId].Type))
        {
            var peers = await ResolvePeers(userId, mix, byType.Key, selection, cancellationToken);
            if (peers.Union.Count == 0)
            {
                foreach (var score in byType)
                    result[score] = PeerStanding.NoCohort(0, 0, peers.Lines());
                continue;
            }

            var rows = await ReadRows(userId, mix, peers,
                byType.Select(s => s.ChartId).Distinct().ToArray(), cancellationToken);
            foreach (var score in byType)
            {
                var chartRows = (rows.GetValueOrDefault(score.ChartId) ?? ChartRows.None).Without(PeerVoice.Account(userId));
                result[score] = PeerStandingCalculator.Compute(score.Score, chartRows.Passes,
                    chartRows.Broken, peers.Sources, peers.Union, chartRows.OfficialAsOf);
            }
        }

        return result;
    }

    public async Task<ScoresAmongPeers> Handle(GetScoresAmongPeersQuery request, CancellationToken cancellationToken)
    {
        var (mix, chartId, scores) = request;
        if (mix.UsesLegacyScoring()) return ScoresAmongPeers.None;
        if (!_currentUser.IsLoggedIn)
        {
            var everybody = await EverybodysRows(mix, chartId, cancellationToken);
            return Among(scores, everybody, everybody.Passes.Select(pass => pass.PlayerKey).ToHashSet(),
                Array.Empty<PeerStandingCalculator.SourceMembers>(), null);
        }

        var me = _currentUser.User.Id;
        var aheadRead = JustAhead(me, mix, chartId, cancellationToken);
        var peersRead = PeersOnOneChart(me, mix, chartId, cancellationToken);
        await Task.WhenAll(aheadRead, peersRead);

        var ahead = await aheadRead;
        return await peersRead is var (peers, rows)
            ? Among(ahead == null ? scores : scores.Append(ahead.ScoreToPass), rows, peers.Union, peers.Sources, ahead)
            : ScoresAmongPeers.None with { JustAhead = ahead };
    }

    private static ScoresAmongPeers Among(IEnumerable<PhoenixScore> scores, ChartRows rows,
        IReadOnlySet<PeerVoice> peers, IReadOnlyList<PeerStandingCalculator.SourceMembers> sources, PlayerAhead? ahead)
    {
        var middle = MiddleScore.Among(PeerStandingCalculator.BestOf(rows.Passes, peers).Values
            .Select(pass => PhoenixScore.From(pass.Score)));
        return new ScoresAmongPeers(
            scores.Distinct().ToDictionary(score => score, score => PeerStandingCalculator.Compute(score, rows.Passes,
                rows.Broken, sources, peers, rows.OfficialAsOf)),
            middle == null ? null : middle with { Score = middle.Score / FullThousand * FullThousand },
            ahead);
    }

    private async Task<(ResolvedPeers Peers, ChartRows Rows)?> PeersOnOneChart(Guid me, MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        var selection = await ReadSelection(me, cancellationToken);
        var chart = (await _charts.GetCharts(mix, chartIds: new[] { chartId }, cancellationToken: cancellationToken))
            .FirstOrDefault();
        if (!selection.Any || chart == null) return null;

        var peers = await ResolvePeers(me, mix, chart.Type, selection, cancellationToken);
        if (peers.Union.Count == 0) return (peers, ChartRows.None);
        var rows = await ReadRows(me, mix, peers, new[] { chartId }, cancellationToken);
        return (peers, rows[chartId].Without(PeerVoice.Account(me)));
    }

    private async Task<ChartRows> EverybodysRows(MixEnum mix, Guid chartId, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(RowsKey(mix, "Everybody", chartId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = ScoresTtl;
            var passes = (await _scores.GetEveryonesScores(mix, chartId, cancellationToken))
                .Where(score => score is { IsPublic: true, IsBroken: false });
            return ChartRows.None with
            {
                Passes = passes.Select(score => new PeerStandingCalculator.PeerPass(PeerVoice.Account(score.UserId),
                    score.Score, false)).ToArray()
            };
        }) ?? ChartRows.None;
    }

    private async Task<PlayerAhead?> JustAhead(Guid me, MixEnum mix, Guid chartId, CancellationToken cancellationToken)
    {
        var mine = (await _scores.GetBestScoresWithGhosts(mix, me, cancellationToken))
            .FirstOrDefault(best => best.ChartId == chartId);
        if (mine is not { Score: { } best, IsBroken: false }) return null;

        var edgesRead = _rivals.GetRivalsOwnedBy(me, cancellationToken);
        var clubsRead = _communities.GetUserCommunityMembers(me, cancellationToken);
        await Task.WhenAll(edgesRead, clubsRead);

        var edges = await edgesRead;
        var rivals = edges.Select(edge => edge.TargetUserId).OfType<Guid>().ToHashSet();
        var clubmates = (await clubsRead).Values.SelectMany(members => members).ToHashSet();
        var onTheSite = (await _scores.GetPlayerScores(mix, rivals.Union(clubmates).Where(id => id != me).ToArray(),
                new[] { chartId }, cancellationToken))
            .Where(score => score.IsPublic)
            .Select(score => new PlayerAhead(score.UserId, score.UserName.ToString(), null, score.Score,
                rivals.Contains(score.UserId), clubmates.Contains(score.UserId)));
        var onTheBoards = (await OnTheBoards(mix, chartId, edges.Select(edge => edge.TargetTag).OfType<string>().ToArray(),
                cancellationToken))
            .Select(score => new PlayerAhead(null, score.Tag, score.Avatar, score.Score, true, false));

        var closest = onTheSite.Concat(onTheBoards)
            .Where(player => player.Score > best && player.Score < PhoenixScore.Max)
            .OrderBy(player => player.Score).ThenByDescending(player => player.IsRival)
            .FirstOrDefault();
        if (closest?.UserId is not { } userId) return closest;
        return await _users.GetUser(userId, cancellationToken) is { IsPublic: true } user
            ? closest with { Avatar = user.ProfileImage }
            : null;
    }

    private async Task<IReadOnlyList<OfficialTagScore>> OnTheBoards(MixEnum mix, Guid chartId, IReadOnlyList<string> tags,
        CancellationToken cancellationToken)
    {
        if (tags.Count == 0) return Array.Empty<OfficialTagScore>();
        return await _cache.GetOrCreateAsync(RowsKey(mix, string.Join('|', tags.Order()), chartId, "BoardRivals"),
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ScoresTtl;
                return (await _mediator.Send(new GetOfficialScoresForTagsQuery(mix, tags, new[] { chartId }),
                    cancellationToken)).Scores;
            }) ?? Array.Empty<OfficialTagScore>();
    }

    public async Task<PeerList> Handle(GetMyPeerRosterQuery request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return new PeerList(Array.Empty<PeerListEntry>(),
            Array.Empty<RivalSubject>(), 0, 0);
        var me = _currentUser.User.Id;
        var selection = await ReadSelection(me, cancellationToken);
        var myStats = await _stats.GetStats(request.Mix, me, cancellationToken);
        var dimension = OnMix(request.Mix, request.Dimension);
        var myLevel = LevelOn(myStats, dimension);
        if (!selection.Any) return new PeerList(Array.Empty<PeerListEntry>(), Array.Empty<RivalSubject>(), 0, myLevel);

        var peers = await ResolvePeers(me, request.Mix, dimension, selection, cancellationToken,
            forRoster: true);
        var readIds = peers.Union.Where(v => v.UserId != null).Select(v => v.UserId!.Value)
            .Append(me).Distinct().ToArray();
        var setKey = PeerSetKey(peers, me);
        var users = await _cache.GetOrCreateAsync($"{nameof(PeerStandingReader)}__RosterUsers__{setKey}",
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ScoresTtl;
                return (await _users.GetUsers(readIds, cancellationToken)).ToDictionary(u => u.Id);
            }) ?? new Dictionary<Guid, User>();
        var audience = await _visibility.GetAudience(me, cancellationToken);
        var visible = users.Values.Where(u => u.Id != me && audience.Describe(u.Id, u.IsPublic).CanView).ToArray();
        var levels = await _cache.GetOrCreateAsync(
            CacheKeys.Viewer(nameof(PeerStandingReader), request.Mix, SeasonId.AllTime, "RosterStats", setKey),
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ScoresTtl;
                return (await _stats.GetStats(request.Mix, readIds, cancellationToken)).ToDictionary(s => s.UserId);
            }) ?? new Dictionary<Guid, PlayerStatsRecord>();

        var rows = visible
            .Select(u => new PeerListEntry(u,
                levels.TryGetValue(u.Id, out var s) ? LevelOn(s, dimension) : 0,
                peers.Has(PeerSourceKind.Rivals, u.Id),
                peers.CommunityNames(u.Id),
                peers.Has(PeerSourceKind.CompetitiveLevel, u.Id),
                peers.Has(PeerSourceKind.Pumbility, u.Id),
                peers.IsClubmate(u.Id)))
            .OrderBy(r => Math.Abs(r.Level - myLevel))
            .ThenBy(r => r.User.Name.ToString())
            .Take(request.Take)
            .ToArray();
        return new PeerList(rows, peers.Ghosts, peers.Union.Count, myLevel);
    }

    public async Task<PeerSourceCatalog> Handle(GetPeerSourceCatalogQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return PeerSourceCatalog.Empty;
        return new PeerSourceCatalog((await OfferedOn(request.Mix, _currentUser.User.Id, cancellationToken)).Options);
    }

    public async Task<PeersInCounts> Handle(GetMyPeersInCountsQuery request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsLoggedIn) return PeersInCounts.Empty;
        var me = _currentUser.User.Id;
        var offered = await OfferedOn(request.Mix, me, cancellationToken);
        return new PeersInCounts(
            offered.Options.Select(option => new PeerSourceInCounts(SourceOf(option), option.Available,
                option.SinglesMembers.Count, option.DoublesMembers.Count, option.BoardOnlyRivals)).ToArray(),
            PeerCounter.Count(offered.Options.Select(option => option.SinglesMembers).ToArray()),
            PeerCounter.Count(offered.Options.Select(option => option.DoublesMembers).ToArray()),
            await CountOnOneChart(request, me, offered, cancellationToken));
    }

    private async Task<PeersOnChart?> CountOnOneChart(GetMyPeersInCountsQuery request, Guid me, Offered offered,
        CancellationToken cancellationToken)
    {
        var mix = request.Mix;
        var types = (await _charts.GetCharts(mix, chartIds: request.Scores.Select(score => score.ChartId).ToArray(),
                cancellationToken: cancellationToken))
            .Where(chart => BandTypeFor(mix, chart.Type) != null)
            .ToDictionary(chart => chart.Id, chart => chart.Type);
        if (types.Count == 0) return null;

        var (mine, everybody) = request.Scores.Where(score => types.ContainsKey(score.ChartId))
            .GroupBy(score => types[score.ChartId])
            .Select(mine => (Scores: mine.ToArray(), Peers: EverybodyOffered(offered, mix, mine.Key, me)))
            .MaxBy(each => (each.Peers.Among(request.Ticked).Union.Count, each.Scores.Length));
        var shown = await WithPeersOnBothSides(me, mix, mine, everybody, request.Ticked, cancellationToken);
        var row = (await ReadRows(me, mix, everybody, new[] { shown.ChartId }, cancellationToken))[shown.ChartId];
        return new PeersOnChart(shown.ChartId, everybody.Sources.Select(SourceOf).ToArray(),
            PeerCounter.Count(everybody.Sources.Select(source => source.Members).ToArray(), shown.Score,
                PeerStandingCalculator.BestOf(row.Passes, everybody.Union), row.Broken), row.OfficialAsOf);
    }

    private async Task<ScoreOnChart> WithPeersOnBothSides(Guid me, MixEnum mix, IReadOnlyList<ScoreOnChart> mine,
        ResolvedPeers everybody, PeerSourceSelection ticked, CancellationToken cancellationToken)
    {
        foreach (var among in new[] { ticked, PeerSourceSelection.Default }.Select(everybody.Among))
        {
            if (among.Union.Count == 0) continue;
            var rows = await ReadRows(me, mix, among, mine.Select(score => score.ChartId).ToArray(), cancellationToken);
            var (shown, standing) = mine.Select(score => (Score: score, Standing: PeerStandingCalculator.Compute(
                    score.Score, rows[score.ChartId].Passes, rows[score.ChartId].Broken,
                    Array.Empty<PeerStandingCalculator.SourceMembers>(), among.Union, null)))
                .OrderByDescending(each => each.Standing.Better > 0 && each.Standing.Better < each.Standing.Passed)
                .ThenByDescending(each => each.Standing.Passed)
                .First();
            if (standing.HasCohort) return shown;
        }

        return mine[0];
    }

    private static ResolvedPeers EverybodyOffered(Offered offered, MixEnum mix, ChartType type, Guid me)
    {
        var peers = new ResolvedPeers { Ghosts = offered.Ghosts };
        foreach (var option in offered.Options.Where(option => option.Available)
                     .OrderBy(option => option.Kind switch
                         { PeerSourceKind.Rivals => 0, PeerSourceKind.Community => 1, _ => 2 }))
        {
            var members = type == PumbilityPools.SinglesOn(mix) ? option.SinglesMembers : option.DoublesMembers;
            peers.Add(new PeerStandingCalculator.SourceMembers(option.Kind, option.CommunityId, SourceOf(option).Name,
                option.IsRegional, option.IsWorld, members.Where(voice => voice.UserId != me).ToHashSet()));
        }

        return peers;
    }

    private static PeerSource SourceOf(PeerSourceOption option) => new(option.Kind, option.CommunityId,
        option.CommunityId == null ? null : option.Name, option.IsRegional, option.IsWorld);

    private static PeerSource SourceOf(PeerStandingCalculator.SourceMembers source) => new(source.Kind,
        source.CommunityId, source.CommunityName, source.IsRegional, source.IsWorld);

    private sealed record Offered(IReadOnlyList<PeerSourceOption> Options, IReadOnlyList<RivalSubject> Ghosts);

    private async Task<Offered> OfferedOn(MixEnum mix, Guid me, CancellationToken cancellationToken)
    {
        var options = new List<PeerSourceOption>();

        var rivals = await _resolver.Resolve(await _rivals.GetRivalsOwnedBy(me, cancellationToken), mix,
            cancellationToken);
        var rivalIds = rivals
            .Select(r => r.UserId is { } id
                ? PeerVoice.Account(id)
                : PeerVoice.RivalGhost(r.EdgeId, r.Tag ?? r.DisplayName))
            .ToHashSet();
        options.Add(new PeerSourceOption(PeerSourceKind.Rivals, null, string.Empty, false, false, true, rivalIds,
            rivalIds, rivals.Count(r => r.IsGhost)));

        var stats = await _stats.GetStats(mix, me, cancellationToken);
        options.Add(new PeerSourceOption(PeerSourceKind.CompetitiveLevel, null, string.Empty, false, false, true,
            await CompetitiveBand(mix, PumbilityPools.SinglesOn(mix), stats, me, cancellationToken),
            await CompetitiveBand(mix, PumbilityPools.DoublesOn(mix), stats, me, cancellationToken),
            0));

        var pumbilityAvailable = mix.UsesPhoenix2Pumbility();
        options.Add(new PeerSourceOption(PeerSourceKind.Pumbility, null, string.Empty, false, false,
            pumbilityAvailable,
            pumbilityAvailable
                ? await PumbilityPeers(mix, PumbilityPools.SinglesOn(mix), me, cancellationToken)
                : NoIds,
            pumbilityAvailable
                ? await PumbilityPeers(mix, PumbilityPools.DoublesOn(mix), me, cancellationToken)
                : NoIds,
            0));

        foreach (var community in (await _communities.GetUserCommunities(me, cancellationToken))
                 .OrderBy(c => IsWorld(c) ? 2 : c.IsRegional ? 1 : 0)
                 .ThenBy(c => c.CommunityName.ToString()))
        {
            var members = await CommunityMembers(community, me, cancellationToken);
            options.Add(new PeerSourceOption(PeerSourceKind.Community, community.CommunityId,
                community.CommunityName.ToString(), community.IsRegional, IsWorld(community), true, members, members,
                0));
        }

        return new Offered(options, rivals.Where(rival => rival.IsGhost).ToArray());
    }

    private static readonly IReadOnlyDictionary<Guid, PeerStanding> Empty = new Dictionary<Guid, PeerStanding>();
    private static readonly IReadOnlyDictionary<ScoreOnChart, PeerStanding> EmptyScores =
        new Dictionary<ScoreOnChart, PeerStanding>();
    private static readonly IReadOnlySet<PeerVoice> NoIds = new HashSet<PeerVoice>();

    private async Task<PeerSourceSelection> ReadSelection(Guid userId, CancellationToken cancellationToken)
    {
        var settings = await _mediator.Send(new GetUserUiSettingsQuery(userId), cancellationToken);
        return PeerSourceSelection.Parse(settings.TryGetValue(PeerSourceSelection.SettingKey, out var stored)
            ? stored
            : null);
    }

    private sealed class ResolvedPeers
    {
        public List<PeerStandingCalculator.SourceMembers> Sources { get; } = new();
        public HashSet<PeerVoice> Union { get; } = new();
        public IReadOnlyList<RivalSubject> Ghosts { get; set; } = Array.Empty<RivalSubject>();
        public IReadOnlySet<PeerVoice> GhostKeys =>
            Ghosts.Select(g => PeerVoice.RivalGhost(g.EdgeId, g.Tag ?? g.DisplayName)).ToHashSet();

        public bool Has(PeerSourceKind kind, Guid id) =>
            Sources.Any(s => s.Kind == kind && s.Members.Contains(PeerVoice.Account(id)));

        public ResolvedPeers Among(PeerSourceSelection ticked)
        {
            var some = new ResolvedPeers { Ghosts = ticked.Rivals ? Ghosts : Array.Empty<RivalSubject>() };
            foreach (var source in Sources.Where(source => SourceOf(source).IsTickedIn(ticked))) some.Add(source);
            return some;
        }

        public bool IsClubmate(Guid id) =>
            Sources.Any(s => s.Kind == PeerSourceKind.Community && !s.IsRegional && !s.IsWorld
                             && s.Members.Contains(PeerVoice.Account(id)));

        public IReadOnlyList<string> CommunityNames(Guid id) =>
            Sources.Where(s => s.Kind == PeerSourceKind.Community && s.Members.Contains(PeerVoice.Account(id)))
                .Select(s => s.CommunityName ?? string.Empty).ToArray();

        public IReadOnlyList<PeerStandingSource> Lines() =>
            Sources.Select(s => new PeerStandingSource(s.Kind, s.CommunityId, s.CommunityName, s.IsRegional,
                s.IsWorld, s.Members.Count, 0, 0, 0)).ToArray();

        public void Add(PeerStandingCalculator.SourceMembers source)
        {
            Sources.Add(source);
            Union.UnionWith(source.Members);
        }
    }

    private async Task<ResolvedPeers> ResolvePeers(Guid userId, MixEnum mix, ChartType? chartType,
        PeerSourceSelection selection, CancellationToken cancellationToken, bool forRoster = false)
    {
        var peers = new ResolvedPeers();
        if (selection.Rivals)
        {
            var rivals = await _resolver.Resolve(await _rivals.GetRivalsOwnedBy(userId, cancellationToken), mix,
                cancellationToken);
            peers.Ghosts = rivals.Where(r => r.IsGhost).ToArray();
            var members = rivals
                .Select(r => r.UserId is { } id
                    ? PeerVoice.Account(id)
                    : PeerVoice.RivalGhost(r.EdgeId, r.Tag ?? r.DisplayName))
                .Where(v => v.UserId != userId).ToHashSet();
            peers.Add(new PeerStandingCalculator.SourceMembers(PeerSourceKind.Rivals, null, null, false, false,
                members));
        }

        if (selection.CommunityIds.Count > 0)
            foreach (var community in (await _communities.GetUserCommunities(userId, cancellationToken))
                     .Where(c => selection.CommunityIds.Contains(c.CommunityId))
                     .OrderBy(c => IsWorld(c) ? 2 : c.IsRegional ? 1 : 0)
                     .ThenBy(c => c.CommunityName.ToString()))
                peers.Add(new PeerStandingCalculator.SourceMembers(PeerSourceKind.Community, community.CommunityId,
                    community.CommunityName.ToString(), community.IsRegional, IsWorld(community),
                    await CommunityMembers(community, userId, cancellationToken)));

        var bandType = forRoster ? chartType : BandTypeFor(mix, chartType);
        var hasBand = forRoster || bandType != null;
        if (selection.CompetitiveLevel && hasBand)
        {
            var stats = await _stats.GetStats(mix, userId, cancellationToken);
            peers.Add(new PeerStandingCalculator.SourceMembers(PeerSourceKind.CompetitiveLevel, null, null, false,
                false, await CompetitiveBand(mix, bandType, stats, userId, cancellationToken)));
        }

        if (selection.Pumbility && mix.UsesPhoenix2Pumbility() && _currentUser.IsLoggedIn &&
            _currentUser.User.Id == userId && (forRoster || bandType != null))
        {
            var ids = new HashSet<PeerVoice>();
            foreach (var type in bandType is { } one ? new[] { one } : PumbilityPools.TypesOn(mix))
                ids.UnionWith(await PumbilityPeers(mix, type, userId, cancellationToken));
            peers.Add(new PeerStandingCalculator.SourceMembers(PeerSourceKind.Pumbility, null, null, false, false,
                ids));
        }

        return peers;
    }

    private static ChartType? BandTypeFor(MixEnum mix, ChartType? chartType) =>
        chartType == PumbilityPools.SinglesOn(mix) || chartType == PumbilityPools.DoublesOn(mix) ? chartType : null;

    private static ChartType? OnMix(MixEnum mix, ChartType? type) => type?.Category() switch
    {
        ChartTypeCategory.Single => PumbilityPools.SinglesOn(mix),
        ChartTypeCategory.Double => PumbilityPools.DoublesOn(mix),
        _ => type
    };

    private static bool IsWorld(CommunityOverviewRecord community) =>
        community.CommunityName.ToString().Equals(WorldCommunity, StringComparison.OrdinalIgnoreCase);

    private static double LevelOn(PlayerStatsRecord stats, ChartType? dimension) => dimension?.Category() switch
    {
        ChartTypeCategory.Single => stats.SinglesCompetitiveLevel,
        ChartTypeCategory.Double => stats.DoublesCompetitiveLevel,
        _ => stats.CompetitiveLevel
    };

    private static double Bucket(double competitiveLevel) =>
        Math.Round(competitiveLevel * 2, MidpointRounding.AwayFromZero) / 2.0;

    private async Task<IReadOnlySet<PeerVoice>> CompetitiveBand(MixEnum mix, ChartType? type,
        PlayerStatsRecord stats, Guid exclude, CancellationToken cancellationToken)
    {
        var bucket = Bucket(LevelOn(stats, type));
        if (bucket <= 0) return NoIds;
        var band = await _cache.GetOrCreateAsync(
            CacheKeys.Mix(nameof(PeerStandingReader), mix, "Band", type, bucket),
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = BandTtl;
                return (await _stats.GetPlayersByCompetitiveRange(mix, type, bucket, .5, cancellationToken))
                    .ToHashSet();
            }) ?? new HashSet<Guid>();
        return band.Where(id => id != exclude).Select(PeerVoice.Account).ToHashSet();
    }

    private async Task<IReadOnlySet<PeerVoice>> PumbilityPeers(MixEnum mix, ChartType type, Guid exclude,
        CancellationToken cancellationToken)
    {
        return (await _mediator.Send(new GetPumbilityPeersQuery(type, mix), cancellationToken))
            .Where(voice => voice.UserId != exclude).ToHashSet();
    }

    private async Task<IReadOnlySet<PeerVoice>> CommunityMembers(CommunityOverviewRecord community, Guid exclude,
        CancellationToken cancellationToken)
    {
        var members = IsAGuestOf(community, exclude)
            ? await PublicMembers(community, cancellationToken)
            : await Members(community, cancellationToken);
        return members.Where(id => id != exclude).Select(PeerVoice.Account).ToHashSet();
    }

    private bool IsAGuestOf(CommunityOverviewRecord community, Guid player)
    {
        if (!community.IsRegional || IsWorld(community)) return false;
        var home = _currentUser.IsLoggedIn && _currentUser.User.Id == player ? _currentUser.User.Country : null;
        return home != community.CommunityName;
    }

    private async Task<IReadOnlySet<Guid>> Members(CommunityOverviewRecord community,
        CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            $"{nameof(PeerStandingReader)}__Members__{community.CommunityId}",
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = BandTtl;
                return (await _communities.GetMembers(community.CommunityName, cancellationToken)).ToHashSet();
            }) ?? new HashSet<Guid>();
    }

    private async Task<IReadOnlySet<Guid>> PublicMembers(CommunityOverviewRecord community,
        CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            $"{nameof(PeerStandingReader)}__PublicMembers__{community.CommunityId}",
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = ScoresTtl;
                var players = await _users.GetUsers(await Members(community, cancellationToken), cancellationToken);
                return players.Where(player => player.IsPublic).Select(player => player.Id).ToHashSet();
            }) ?? new HashSet<Guid>();
    }

    private sealed record ChartRows(IReadOnlyList<PeerStandingCalculator.PeerPass> Passes,
        IReadOnlySet<PeerVoice> Broken, DateTimeOffset? OfficialAsOf)
    {
        public static ChartRows None { get; } =
            new(Array.Empty<PeerStandingCalculator.PeerPass>(), new HashSet<PeerVoice>(), null);

        public ChartRows Without(PeerVoice subject) =>
            Passes.All(p => p.PlayerKey != subject) && !Broken.Contains(subject)
                ? this
                : new ChartRows(Passes.Where(p => p.PlayerKey != subject).ToArray(),
                    Broken.Where(voice => voice != subject).ToHashSet(), OfficialAsOf);
    }

    private static string PeerSetKey(ResolvedPeers peers, Guid subject)
    {
        var ids = peers.Union.Append(PeerVoice.Account(subject)).Select(v => v.ToString()).Distinct().Order();
        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(string.Join(",", ids))), 0, 16);
    }

    private async Task<IReadOnlyDictionary<Guid, ChartRows>> ReadRows(Guid userId, MixEnum mix,
        ResolvedPeers peers, IReadOnlyCollection<Guid> chartIds, CancellationToken cancellationToken)
    {
        var setKey = PeerSetKey(peers, userId);
        var result = new Dictionary<Guid, ChartRows>();
        var missing = new List<Guid>();
        foreach (var chartId in chartIds)
            if (_cache.TryGetValue(RowsKey(mix, setKey, chartId), out ChartRows? cached) && cached != null)
                result[chartId] = cached;
            else
                missing.Add(chartId);
        if (missing.Count == 0) return result;

        var siteIds = peers.Union.Where(v => v.UserId != null).Select(v => v.UserId!.Value)
            .Append(userId).Distinct().ToArray();
        var passes = new Dictionary<Guid, List<PeerStandingCalculator.PeerPass>>();
        var broken = new Dictionary<Guid, HashSet<PeerVoice>>();
        if (siteIds.Length > 0)
        {
            foreach (var score in await _scores.GetPlayerScores(mix, siteIds, missing, cancellationToken))
                Passes(passes, score.ChartId).Add(new PeerStandingCalculator.PeerPass(
                    PeerVoice.Account(score.UserId), (int)score.Score, false));
            foreach (var (user, chart) in await _scores.GetBrokenBests(mix, siteIds, missing, cancellationToken))
                Broken(broken, chart).Add(PeerVoice.Account(user));
        }

        DateTimeOffset? asOf = null;

        var boardVoices = peers.Union.Where(v => v.IsFromBoard && v.RivalEdgeId == null)
            .ToDictionary(v => v.BoardPlayerId);
        if (boardVoices.Count > 0)
        {
            var board = await _official.GetBoardScoresOn(mix, boardVoices.Keys.ToArray(), missing,
                cancellationToken);
            asOf ??= board.AsOf;
            foreach (var row in board.Scores)
            {
                if (!boardVoices.TryGetValue(row.BoardPlayerId, out var voice)) continue;
                Passes(passes, row.ChartId).Add(new PeerStandingCalculator.PeerPass(voice, row.Score, true));
            }
        }

        if (peers.Ghosts.Count > 0)
        {
            var official = await _rivalScores.Read(peers.Ghosts, mix, missing, cancellationToken);
            asOf ??= official.OfficialAsOf;
            foreach (var (chartId, rows) in official.ByChart)
            foreach (var row in rows.Where(r => r.Source == RivalScoreSource.Official && !r.IsBroken))
                Passes(passes, chartId).Add(new PeerStandingCalculator.PeerPass(
                    PeerVoice.RivalGhost(row.EdgeId, row.Tag ?? row.DisplayName), row.Score, true));
        }

        foreach (var chartId in missing)
        {
            var rows = new ChartRows(
                passes.TryGetValue(chartId, out var p) ? p : Array.Empty<PeerStandingCalculator.PeerPass>(),
                broken.TryGetValue(chartId, out var b) ? b : new HashSet<PeerVoice>(),
                asOf);
            _cache.Set(RowsKey(mix, setKey, chartId), rows, ScoresTtl);
            result[chartId] = rows;
        }

        return result;
    }

    private static List<PeerStandingCalculator.PeerPass> Passes(
        Dictionary<Guid, List<PeerStandingCalculator.PeerPass>> passes, Guid chartId)
    {
        if (!passes.TryGetValue(chartId, out var list)) passes[chartId] = list = new List<PeerStandingCalculator.PeerPass>();
        return list;
    }

    private static HashSet<PeerVoice> Broken(Dictionary<Guid, HashSet<PeerVoice>> broken, Guid chartId)
    {
        if (!broken.TryGetValue(chartId, out var set)) broken[chartId] = set = new HashSet<PeerVoice>();
        return set;
    }

    private static string RowsKey(MixEnum mix, string setKey, Guid chartId, string rows = "Rows") =>
        CacheKeys.Viewer(nameof(PeerStandingReader), mix, SeasonId.AllTime, rows, setKey, chartId);
}
