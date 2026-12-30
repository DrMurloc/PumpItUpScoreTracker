using MediatR;
using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Components.Theming;
using LeaderboardScope = ScoreTracker.Web.Components.ChartLeaderboardScopes.LeaderboardScope;

namespace ScoreTracker.Web.Services;

public sealed record BoardRow(int Place, double Percentile, UserPhoenixScore Score, bool IsMe,
    bool IsCommunity, bool IsRival, bool IsOfficial, bool IsSupplemented);

public sealed record BoardAnswer(LeaderboardScope Scope, IReadOnlyList<UserPhoenixScore> Scores)
{
    private static readonly IReadOnlySet<string> Nobody = new HashSet<string>();

    public DateTimeOffset? OfficialAsOf { get; init; }

    public IReadOnlySet<string>? RivalTags { get; init; }

    public IReadOnlySet<string> OfficialNames { get; init; } = Nobody;

    public IReadOnlySet<string> SupplementedTags { get; init; } = Nobody;

    public IReadOnlyDictionary<string, Uri?> Avatars { get; init; } = new Dictionary<string, Uri?>();

    public int RivalsWithoutAScore { get; init; }

    public bool HasNoPeers { get; init; }

    public string WhyEmpty(IStringLocalizer L)
    {
        return Scope switch
        {
            LeaderboardScope.Official => L["The official site doesn't publish a board for this chart."],
            LeaderboardScope.PumbilityPeers when HasNoPeers =>
                L["You have no PUMBILITY peers for this type yet — a pool of {0} charts lights them up.",
                    PeerGroup.PumbilityProjectionGate],
            _ => L["Nobody here has played this yet."]
        };
    }
}

public sealed class ChartBoards(IMediator mediator, ICurrentUserAccessor currentUser, IUserReader users,
    FeatureGate features)
{
    private const string WorldCommunity = "World";

    private Guid _chartId;
    private IReadOnlyDictionary<Guid, Name> _communitiesById = new Dictionary<Guid, Name>();
    private IReadOnlySet<Guid> _clubmates = new HashSet<Guid>();
    private bool _isLimboChart;
    private Task<User?>? _me;
    private MixEnum _mix;
    private readonly Dictionary<bool, OfficialChartBoardRecord?> _officialBoards = new();
    private IReadOnlySet<Name> _places = new HashSet<Name>();
    private IReadOnlySet<PeerVoice>? _pumbilityPeers;
    private IReadOnlySet<Guid> _rivalUserIds = new HashSet<Guid>();
    private IReadOnlyList<RivalSubject> _rivals = Array.Empty<RivalSubject>();
    private UserPhoenixScore[] _world = Array.Empty<UserPhoenixScore>();

    public Chart? Chart { get; private set; }

    public IReadOnlyList<Name> Communities { get; private set; } = Array.Empty<Name>();

    public IReadOnlySet<Name> Regions { get; private set; } = new HashSet<Name>();

    public IReadOnlySet<string> TagsOfRivals => _rivals.Where(r => r.Tag != null).Select(r => r.Tag!)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private Guid? Viewer => currentUser.IsLoggedIn ? currentUser.User.Id : null;

    private bool ChartHasPeers => Chart?.Type is { } type && type.Category() != ChartTypeCategory.CoOp &&
                                  MixProfiles.For(_mix).ChartTypes.Contains(type);

    public async Task<Chart?> TurnToAsync(Guid chartId, MixEnum mix)
    {
        (_chartId, _mix) = (chartId, mix);
        _officialBoards.Clear();
        _pumbilityPeers = null;
        _me = null;
        return Chart = (await mediator.Send(new GetChartsQuery(mix, ChartIds: new[] { chartId }))).FirstOrDefault();
    }

    public async Task ReadAsync()
    {
        await Task.WhenAll(ReadTheScoresAsync(), ReadLimboAsync(), ReadCommunitiesAsync(), ReadRivalsAsync());
    }

    public async Task ReadTheScoresAsync()
    {
        _world = (await mediator.Send(new GetPhoenixScoresForChartQuery(_chartId, _mix)))
            .Where(s => s.IsPublic)
            .OrderByDescending(s => (int)s.Score)
            .ToArray();
    }

    public bool Has(LeaderboardScope scope, Guid? subject)
    {
        return scope switch
        {
            LeaderboardScope.Region => Regions.Count > 0,
            LeaderboardScope.Community => Communities.Count > 0,
            LeaderboardScope.Rivals => _rivals.Count > 0,
            LeaderboardScope.CompetitivePeers => ChartHasPeers && (currentUser.IsLoggedIn || subject != null),
            LeaderboardScope.PumbilityPeers => ChartHasPeers && _mix.UsesPhoenix2Pumbility() && currentUser.IsLoggedIn,
            LeaderboardScope.Official => _mix.HasOfficialBoards(),
            LeaderboardScope.LowestPassing => _isLimboChart,
            _ => true
        };
    }

    public async Task<BoardAnswer> AskAsync(LeaderboardScope scope, Name? community = null, Guid? subject = null,
        bool supplemented = false)
    {
        return scope switch
        {
            LeaderboardScope.CompetitivePeers => await CompetitivePeersAsync(subject),
            LeaderboardScope.PumbilityPeers => await PumbilityPeersAsync(),
            LeaderboardScope.LowestPassing => new BoardAnswer(scope,
                (await mediator.Send(new GetLowestPassingScoresQuery(_chartId, _mix))).ToArray()),
            LeaderboardScope.Rivals => await RivalsAsync(),
            LeaderboardScope.Official => await OfficialAsync(supplemented),
            LeaderboardScope.Region => await CommunityAsync(scope, Regions.Count == 0 ? null : Regions.First()),
            LeaderboardScope.Community => await CommunityAsync(scope, community),
            _ => new BoardAnswer(scope, _world)
        };
    }

    public IReadOnlyList<(LeaderboardScope Scope, Name? Community)> BoardsOf(PeerSourceSelection peers)
    {
        var boards = new List<(LeaderboardScope Scope, Name? Community)>();
        if (peers.Rivals) boards.Add((LeaderboardScope.Rivals, null));
        if (peers.CompetitiveLevel) boards.Add((LeaderboardScope.CompetitivePeers, null));
        if (peers.Pumbility) boards.Add((LeaderboardScope.PumbilityPeers, null));
        boards.AddRange(_communitiesById.Where(c => peers.CommunityIds.Contains(c.Key)).Select(c =>
            c.Value == WorldCommunity ? (LeaderboardScope.World, (Name?)null) : (LeaderboardScope.Community, c.Value)));
        return boards.Where(board => Has(board.Scope, null) || board.Community != null).ToArray();
    }

    public BoardAnswer Merge(IReadOnlyCollection<BoardAnswer> boards)
    {
        return new BoardAnswer(LeaderboardScope.World, boards.SelectMany(board => board.Scores)
            .Concat(_world.Where(score => score.UserId == Viewer))
            .DistinctBy(score => (score.UserId, score.UserId == Guid.Empty ? score.UserName.ToString().ToUpperInvariant() : null))
            .ToArray())
        {
            OfficialAsOf = boards.Max(board => board.OfficialAsOf),
            OfficialNames = boards.SelectMany(board => board.OfficialNames).ToHashSet(StringComparer.OrdinalIgnoreCase),
            Avatars = AvatarsOf(boards.SelectMany(board => board.Avatars).Select(each => (each.Key, each.Value)))
        };
    }

    public IReadOnlyList<BoardRow> Rank(BoardAnswer answer, IReadOnlySet<string> rivalTags)
    {
        var rows = new List<BoardRow>();
        var (total, place) = (answer.Scores.Count, 1);
        var byScore = answer.Scores.GroupBy(s => (s.IsBroken, Score: (int)s.Score)).OrderBy(g => g.Key.IsBroken);
        foreach (var tie in answer.Scope == LeaderboardScope.LowestPassing
                     ? byScore.ThenBy(g => g.Key.Score)
                     : byScore.ThenByDescending(g => g.Key.Score))
        {
            var tiePlace = place;
            foreach (var score in tie.OrderBy(s => s.RecordedAt ?? DateTimeOffset.MaxValue))
            {
                var (name, isNoAccount) = (score.UserName.ToString(), score.UserId == Guid.Empty);
                rows.Add(new BoardRow(tiePlace,
                    ThemeScales.PlaceFraction(tiePlace, total),
                    score, score.UserId == Viewer, _clubmates.Contains(score.UserId),
                    isNoAccount ? rivalTags.Contains(name) : _rivalUserIds.Contains(score.UserId),
                    isNoAccount && answer.OfficialNames.Contains(name),
                    answer.SupplementedTags.Contains(name)));
                place++;
            }
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<Guid, User>> PeopleOnAsync(IEnumerable<BoardRow> rows)
    {
        return (await users.GetUsers(rows.Select(r => r.Score.UserId).Distinct())).ToDictionary(u => u.Id);
    }

    private async Task ReadLimboAsync()
    {
        _isLimboChart = (await mediator.Send(new GetLimboChartsQuery(_mix))).Contains(_chartId);
    }

    private async Task ReadCommunitiesAsync()
    {
        if (!currentUser.IsLoggedIn) return;
        var communities = (await mediator.Send(new GetMyCommunitiesQuery())).ToArray();
        _communitiesById = communities.ToDictionary(c => c.CommunityId, c => c.CommunityName);
        _places = communities.Where(c => c.IsRegional).Select(c => c.CommunityName).ToHashSet();
        Communities = communities
            .Where(c => !c.IsRegional && c.CommunityName != WorldCommunity)
            .Select(c => c.CommunityName).ToArray();
        var countries = communities.Where(c => c.IsRegional && !c.IsBigRegionOrState);
        if (features.IsOn(FeatureToggle.CommunityMap))
        {
            var home = (await MeAsync())?.Country;
            countries = countries.Where(c => c.CommunityName == home);
        }

        Regions = countries.Select(c => c.CommunityName).ToHashSet();
        var members = await Task.WhenAll(Communities.Select(community =>
            mediator.Send(new GetCommunityMembersQuery(community))));
        _clubmates = members.SelectMany(each => each).ToHashSet();
    }

    private Task<User?> MeAsync()
    {
        return _me is null or { IsFaulted: true } ? _me = users.GetUser(currentUser.User.Id) : _me;
    }

    private async Task ReadRivalsAsync()
    {
        if (!currentUser.IsLoggedIn) return;
        _rivals = await mediator.Send(new GetMyRivalsQuery(_mix)) ?? Array.Empty<RivalSubject>();
        _rivalUserIds = _rivals.Where(r => r.UserId != null).Select(r => r.UserId!.Value).ToHashSet();
    }

    private async Task<BoardAnswer> CompetitivePeersAsync(Guid? subject)
    {
        if (Chart == null) return new BoardAnswer(LeaderboardScope.CompetitivePeers, Array.Empty<UserPhoenixScore>());
        var peers = (await mediator.Send(new GetCompetitivePlayersQuery(Chart.Type, _mix, subject))).ToHashSet();
        return new BoardAnswer(LeaderboardScope.CompetitivePeers,
            _world.Where(s => peers.Contains(s.UserId)).ToArray());
    }

    private async Task<BoardAnswer> PumbilityPeersAsync()
    {
        if (Chart == null) return new BoardAnswer(LeaderboardScope.PumbilityPeers, Array.Empty<UserPhoenixScore>());
        var peers = _pumbilityPeers ??= (await mediator.Send(new GetPumbilityPeersQuery(Chart.Type, _mix))).ToHashSet();
        var siteRows = _world.Where(s => peers.Contains(PeerVoice.Account(s.UserId)) || s.UserId == Viewer);

        var boardTags = peers.Where(p => p.IsFromBoard && p.Tag != null).Select(p => p.Tag!).ToArray();
        if (boardTags.Length == 0)
            return new BoardAnswer(LeaderboardScope.PumbilityPeers, siteRows.ToArray()) { HasNoPeers = peers.Count == 0 };

        var mirrored = await mediator.Send(new GetOfficialScoresForTagsQuery(_mix, boardTags, new[] { _chartId }));
        return new BoardAnswer(LeaderboardScope.PumbilityPeers, siteRows
            .Concat(mirrored.Scores.Select(r => new UserPhoenixScore(Guid.Empty, _chartId, r.Tag, r.Score, null, false)))
            .ToArray())
        {
            OfficialAsOf = mirrored.AsOf,
            OfficialNames = mirrored.Scores.Select(r => r.Tag).ToHashSet(StringComparer.OrdinalIgnoreCase),
            Avatars = AvatarsOf(mirrored.Scores.Select(r => (r.Tag, r.Avatar)))
        };
    }

    private async Task<BoardAnswer> RivalsAsync()
    {
        var rivalScores = await mediator.Send(new GetRivalScoresForChartsQuery(_mix, new[] { _chartId }));
        var rivalRows = rivalScores.ByChart.TryGetValue(_chartId, out var found) ? found : Array.Empty<RivalChartScore>();
        var ghosts = rivalRows.Where(r => r.UserId == null).ToArray();
        var ghostNames = ghosts.Select(r => r.DisplayName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var mine = Viewer is { } me ? _world.Where(s => s.UserId == me) : Array.Empty<UserPhoenixScore>();
        return new BoardAnswer(LeaderboardScope.Rivals, rivalRows
            .Select(r => new UserPhoenixScore(r.UserId ?? Guid.Empty, _chartId, r.DisplayName, r.Score, r.Plate, r.IsBroken))
            .Concat(mine)
            .ToArray())
        {
            OfficialAsOf = rivalScores.OfficialAsOf,
            OfficialNames = rivalRows.Any(r => r.Source == RivalScoreSource.Official) ? ghostNames : new HashSet<string>(),
            RivalTags = ghostNames,
            Avatars = AvatarsOf(ghosts.Select(r => (r.DisplayName, r.Avatar))),
            RivalsWithoutAScore = Math.Max(0, _rivals.Count - rivalRows.Count)
        };
    }

    private async Task<BoardAnswer> OfficialAsync(bool supplemented)
    {
        if (!_mix.HasOfficialBoards()) return new BoardAnswer(LeaderboardScope.Official, Array.Empty<UserPhoenixScore>());
        if (!_officialBoards.TryGetValue(supplemented, out var board) || board == null)
            _officialBoards[supplemented] = board =
                await mediator.Send(new GetOfficialChartBoardQuery(_mix, _chartId, supplemented));
        if (board is not { Entries.Count: > 0 })
            return new BoardAnswer(LeaderboardScope.Official, Array.Empty<UserPhoenixScore>()) { OfficialAsOf = board?.AsOf };

        return new BoardAnswer(LeaderboardScope.Official, board.Entries
            .Select(e => new UserPhoenixScore(
                e.Player.UserId is { } id && (id == Viewer || _clubmates.Contains(id) || _rivalUserIds.Contains(id))
                    ? id
                    : Guid.Empty,
                _chartId, e.Player.Username, e.Score, null, false))
            .ToArray())
        {
            OfficialAsOf = board.AsOf,
            RivalTags = TagsOfRivals,
            SupplementedTags = board.Entries.Where(e => e.IsSupplemented)
                .Select(e => e.Player.Username).ToHashSet(StringComparer.OrdinalIgnoreCase),
            Avatars = AvatarsOf(board.Entries.Select(e => (e.Player.Username, e.Player.AvatarUrl)))
        };
    }

    private async Task<BoardAnswer> CommunityAsync(LeaderboardScope scope, Name? community)
    {
        if (community is not { } name) return new BoardAnswer(scope, Array.Empty<UserPhoenixScore>());
        var scores = await mediator.Send(new GetPhoenixRecordsForCommunityQuery(name, _chartId, _mix));
        if (scope == LeaderboardScope.Community && _places.Contains(name) && (await MeAsync())?.Country != name)
            scores = scores.Where(score => score.IsPublic || score.UserId == Viewer);
        return new BoardAnswer(scope, scores.ToArray());
    }

    private static IReadOnlyDictionary<string, Uri?> AvatarsOf(IEnumerable<(string Name, Uri? Avatar)> pictures)
    {
        var avatars = new Dictionary<string, Uri?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, avatar) in pictures) avatars[name] = avatar;
        return avatars;
    }
}
