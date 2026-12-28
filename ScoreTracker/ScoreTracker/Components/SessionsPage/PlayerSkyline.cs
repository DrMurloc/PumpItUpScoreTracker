using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.WeeklyChallenge.Contracts;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class PlayerSkyline
{
    private const double NoLevel = 1;
    private const double AGain = .005;

    private static readonly string[] BoardsOfTheWorld = [OfficialPumbilityBoardNames.Combined, OfficialPumbilityBoardNames.Doubles, OfficialPumbilityBoardNames.Singles];

    private readonly ILookup<Guid, KeptPlay> _plays;
    private readonly ILookup<int, PlayerMilestoneRecord> _milestones;
    private readonly ILookup<int, ScoreHighlightRecord> _highlights;
    private readonly IReadOnlyDictionary<PumbilityPool, WayUp> _pools;
    private readonly IReadOnlyDictionary<(ChartTypeCategory Category, int Level), int> _sizes;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<Move?>> _places;
    private readonly IReadOnlyList<Move?> _pumbility;
    private readonly IReadOnlyDictionary<ChartTypeCategory, IReadOnlyList<Move?>> _levels;
    private readonly PlayerStatsRecord? _today;
    private readonly Func<SessionHistory, PlayerSkyline> _ofAnotherHistory;

    public PlayerSkyline(MixEnum mix, SessionHistory history, IReadOnlyDictionary<Guid, Chart> charts, IEnumerable<PlayerMilestoneRecord> milestones, PlayerStatsRecord? today = null,
        IEnumerable<ScoreHighlightRecord>? highlights = null, PlayerBoards? boards = null)
    {
        _today = today;
        Mix = mix;
        Charts = charts;
        History = history;
        _sizes = charts.Values.Where(chart => !chart.IsGhost).CountBy(FolderOf).ToDictionary();
        PlaysCountSince = history.PlaysCountSince;
        Sessions = (history.BeforeSessions is { } before ? history.Sessions.Prepend(before) : history.Sessions)
            .Select((told, at) => new SkylineSession(at, told.Group.SessionId == null ? null : history.BeforeSessions == null ? at + 1 : at, told)).ToArray();
        var sessionOf = Sessions.SelectMany(session => session.StoredIds, (session, id) => (Id: id, session.At)).ToDictionary(stored => stored.Id, stored => stored.At);
        _highlights = (highlights ?? []).Where(each => each.SessionId is { } id && sessionOf.ContainsKey(id)).ToLookup(each => sessionOf[each.SessionId!.Value]);
        var played = Sessions.SelectMany(session => session.Told.Group.Rows.Reverse(), (session, play) => new KeptPlay(session.At, play)).Where(kept => charts.ContainsKey(kept.Play.ChartId)).ToArray();
        _plays = played.ToLookup(kept => kept.Play.ChartId);
        Folders = FoldersOf(played.Where(kept => !charts[kept.Play.ChartId].IsGhost).ToArray()).ToDictionary(folder => (folder.Category, folder.Level));
        Streets = Street.Of(Folders.Values);

        var passed = Streets.SelectMany(street => street.Towers).SelectMany(tower => tower.Passes).CountBy(pass => pass.Session).ToDictionary();
        var soFar = 0;
        Sessions = Sessions.Select(session => session with { PassedSoFar = soFar += passed.GetValueOrDefault(session.At) }).ToArray();

        var recorded = milestones.ToArray();
        _ofAnotherHistory = told => new PlayerSkyline(mix, told, charts, recorded, today, highlights, boards);
        _milestones = recorded.Where(each => each.SessionId is { } id && sessionOf.ContainsKey(id)).OrderBy(each => each.OccurredAt).ToLookup(each => sessionOf[each.SessionId!.Value]);
        _pumbility = MovesOf(MilestoneKind.PumbilityGain, stats => stats.SkillRating);
        _levels = new Dictionary<ChartTypeCategory, IReadOnlyList<Move?>>
        {
            [ChartTypeCategory.Single] = MovesOf(MilestoneKind.SinglesCompetitiveGain, stats => stats.SinglesCompetitiveLevel),
            [ChartTypeCategory.Double] = MovesOf(MilestoneKind.DoublesCompetitiveGain, stats => stats.DoublesCompetitiveLevel)
        };
        _pools = new Dictionary<PumbilityPool, WayUp>
        {
            [PumbilityPool.Total] = new(Sessions, _pumbility),
            [PumbilityPool.Singles] = new(Sessions, MovesOf(MilestoneKind.SinglesPumbilityGain)),
            [PumbilityPool.Doubles] = new(Sessions, MovesOf(MilestoneKind.DoublesPumbilityGain))
        };
        _places = new Dictionary<string, IReadOnlyList<Move?>>
        {
            [OfficialPumbilityBoardNames.Combined] = MovesOf(MilestoneKind.OfficialPumbilityRank, stats => stats.EstimatedPumbilityRank, OfficialPumbilityBoardNames.Combined),
            [OfficialPumbilityBoardNames.Singles] = MovesOf(MilestoneKind.OfficialPumbilityRank, stats => stats.EstimatedSinglesPumbilityRank, OfficialPumbilityBoardNames.Singles),
            [OfficialPumbilityBoardNames.Doubles] = MovesOf(MilestoneKind.OfficialPumbilityRank, stats => stats.EstimatedDoublesPumbilityRank, OfficialPumbilityBoardNames.Doubles)
        };
        Ladders = Ladder.Of(this);
        Hardmode = new WayUp(Sessions, MovesOf(MilestoneKind.HardmodePumbilityGain).Select(NeverDown).ToArray());
        Boards = new BoardsEntered(this, boards ?? PlayerBoards.None, recorded);
    }

    public MixEnum Mix { get; }

    public SessionHistory History { get; }

    public IReadOnlyList<SkylineSession> Sessions { get; }

    public IReadOnlyList<Street> Streets { get; }

    public IReadOnlyDictionary<(ChartTypeCategory Category, int Level), PassedFolder> Folders { get; }

    public IReadOnlyList<Ladder> Ladders { get; }

    public WayUp Hardmode { get; }

    public BoardsEntered Boards { get; }

    public IReadOnlyDictionary<Guid, Chart> Charts { get; }

    public DateTimeOffset? PlaysCountSince { get; }

    public IReadOnlyDictionary<Name, int> TitleHolders { get; init; } = new Dictionary<Name, int>();

    public SkylineSession? Latest => Sessions.LastOrDefault();

    public PlayerSkyline Of(SessionHistory history) => _ofAnotherHistory(history);

    public SkylineSession? Holding(Guid storedId) => Sessions.FirstOrDefault(session => session.StoredIds.Contains(storedId));

    public IEnumerable<PlayerMilestoneRecord> MilestonesOf(SkylineSession session) => _milestones[session.At];

    public IEnumerable<ScoreHighlightRecord> HighlightsOf(SkylineSession session) => _highlights[session.At];

    public IEnumerable<Name> TitlesOf(SkylineSession session) => MilestonesOf(session).Where(each => each is { Kind: MilestoneKind.TitleCompleted, Title: not null }).Select(each => Name.From(each.Title!)).Distinct();

    public WayUp WayOf(PumbilityPool pool) => _pools[pool];

    public WayUp WayOf(ChartTypeCategory level) => new(Sessions, _levels[level]);

    public WayUp PlacesOn(string board) => new(Sessions, _places[board]);

    public (int Place, int Players)? HardmodePlaceAfter(SkylineSession session) =>
        MilestonesOf(session).LastOrDefault(each => each.Kind == MilestoneKind.HardmodePumbilityGain)?.Detail?.Split('|') is [var place, var players] ? (int.Parse(place), int.Parse(players)) : null;

    public DateTimeOffset? BoardOf(SkylineSession session, string board) => session == Latest && _today != null ? _today.PumbilityBoardAsOf
        : MilestonesOf(session).Any(each => each.Kind == MilestoneKind.OfficialPumbilityRank && each.Detail == board) ? HighlightsOf(session).Max(earned => earned.Detail?.OfficialAsOf) : null;

    public int SizeOf(PassedFolder folder) => _sizes[(folder.Category, folder.Level)];

    public IEnumerable<KeptPlay> PlaysOn(Chart chart) => _plays[chart.Id];

    public IReadOnlyList<KeptPlay> TriesToPass(Chart chart)
    {
        var plays = PlaysOn(chart).OrderBy(kept => kept.Play.OccurredAt).ToArray();
        return plays.Take(plays.TakeWhile(kept => kept.Play.IsBroken || kept.Play.IsStageBroken).Count() + 1).ToArray();
    }

    public IEnumerable<Chart> ChartsOf(SkylineSession session) => session.Told.Group.Rows.Select(play => play.ChartId).Distinct().Where(Charts.ContainsKey).Select(id => Charts[id]);

    public IReadOnlyList<NightColumn> NightOf(SkylineSession session)
    {
        var plays = session.Told.Group.Rows.Where(play => Charts.TryGetValue(play.ChartId, out var chart) && !chart.IsGhost).ToLookup(play => (FolderOf(Charts[play.ChartId]), play.Classification));
        return Streets.SelectMany(street => street.Towers).Select(tower => new NightColumn(tower.Category.TypeOn(Mix), In(tower, ScoreEventClassification.NewPass), In(tower, ScoreEventClassification.Upscore))).ToArray();

        int In(Tower tower, ScoreEventClassification what) => tower.Folders.Sum(folder => plays[((folder.Category, folder.Level), what)].Count());
    }

    public IReadOnlyList<SkylineNumber> NumbersAfter(SkylineSession session) =>
        new[] { PumbilityAfter(session), PlaceAfter(session), LevelAfter(session, ChartTypeCategory.Single), LevelAfter(session, ChartTypeCategory.Double) }.OfType<SkylineNumber>().ToArray();

    private SkylineNumber? PumbilityAfter(SkylineSession session)
    {
        if (_pumbility[session.At] is not { To: > 0 } move) return null;

        var level = Mix.UsesPhoenix2Pumbility() ? Phoenix2PumbilityLevel.From(Mix, move.To) : (Phoenix2PumbilityLevel?)null;
        var gem = level?.Gem is { } name ? Phoenix2PumbilityLevel.LevelsOf(Mix, name)[0].Threshold : 0;
        var way = WayOf(PumbilityPool.Total).To(session);
        var sinceTheGem = way.SkipWhile(step => step.After < gem).ToArray();
        return new SkylineNumber(NumberKind.Pumbility, move.To)
        {
            By = move.From > 0 ? move.By : 0,
            Level = level,
            Way = sinceTheGem.Length > 1 ? sinceTheGem : way,
            Low = gem > 0 && sinceTheGem.Length > 1 ? gem - (move.To - gem) * .3 : 0,
            High = move.To
        };
    }

    private SkylineNumber? PlaceAfter(SkylineSession session) => BoardsOfTheWorld
        .Select(board => _places[board][session.At] is { } move ? new SkylineNumber(NumberKind.World, move.To) { By = -move.By, From = move.From, Board = board, BoardOf = BoardOf(session, board) } : null)
        .FirstOrDefault(number => number != null);

    private SkylineNumber? LevelAfter(SkylineSession session, ChartTypeCategory type)
    {
        if (Streets.All(street => street.Category != type) || _levels[type][session.At] is not { To: > NoLevel } move) return null;

        var moves = _levels[type].Take(session.At + 1).ToArray();
        var whole = (int)Math.Floor(move.To);
        var above = Math.Max(Array.FindLastIndex(moves, some => !(some?.To >= whole)) + 1, Array.FindLastIndex(moves, some => some is { From: > NoLevel } && some.From < whole));
        var wasSeen = moves[above] is { From: > NoLevel } passing ? passing.From < whole : Sessions[above] is { At: 0, Number: 1 };
        return new SkylineNumber(type == ChartTypeCategory.Single ? NumberKind.SinglesLevel : NumberKind.DoublesLevel, move.To)
        {
            By = move is { From: > NoLevel, By: >= AGain } ? move.By : 0,
            Whole = whole,
            IsNewWhole = move.From > NoLevel && move.From < whole && moves.SkipLast(1).All(some => !(some?.To >= whole)),
            Since = wasSeen && above != session.At ? Sessions[above] : null,
            Way = WayOf(type).To(session).Where(step => step.After > NoLevel).Select(step => step.Before > NoLevel ? step : step with { Before = step.After }).ToArray(),
            Low = Math.Max(0, Math.Floor(moves.Min(some => some is { To: > NoLevel } ? some.To : move.To)) - .5),
            High = move.To * 1.002
        };
    }

    private IReadOnlyList<Move?> MovesOf(MilestoneKind kind, Func<PlayerStatsRecord, double?>? now = null, string? board = null)
    {
        var moves = new Move?[Sessions.Count];
        double? holds = null;
        for (var at = 0; at < moves.Length; at++)
        {
            var own = OwnOf(at);
            if (own.Length > 0) moves[at] = new Move(own[0].OldValue, own[^1].NewValue!.Value);
            else if (holds is { } still) moves[at] = new Move(still, still);
            holds = moves[at]?.To;
        }

        var first = Array.FindIndex(moves, move => move != null);
        if (first > 0 && moves[first]!.From is { } before) moves[first - 1] = new Move(before, before);
        if (now != null && _today != null && moves.Length > 0) moves[^1] = now(_today) is { } today ? new Move(OwnOf(moves.Length - 1) is [var own, ..] ? own.OldValue : today, today) : null;
        return moves;

        PlayerMilestoneRecord[] OwnOf(int at) => _milestones[at].Where(each => each.Kind == kind && each.NewValue != null && (board == null || each.Detail == board)).ToArray();
    }

    private static Move? NeverDown(Move? move) => move?.By < 0 ? new Move(move.To, move.To) : move;

    private IEnumerable<PassedFolder> FoldersOf(IReadOnlyCollection<KeptPlay> played)
    {
        var better = played.Where(kept => kept.Play.Classification == ScoreEventClassification.Upscore).ToLookup(kept => kept.Play.ChartId, kept => kept.At);
        var debuts = _highlights.SelectMany(session => session, (session, each) => (Play: (session.Key, each.ChartId), Place: each.Detail?.FolderDebutOrdinal)).Where(each => each.Place != null).ToLookup(each => each.Play, each => each.Place);
        var passes = played.Where(kept => kept.Play.Classification == ScoreEventClassification.NewPass).DistinctBy(kept => kept.Play.ChartId).GroupBy(kept => kept.At)
            .SelectMany(session => session.Select((kept, turn) => new Pass(Charts[kept.Play.ChartId], session.Key, turn, better[kept.Play.ChartId].Where(later => later > session.Key).Distinct().ToArray(), kept.Play) { Debut = debuts[(kept.At, kept.Play.ChartId)].FirstOrDefault() }))
            .ToLookup(pass => FolderOf(pass.Chart));
        return played.Select(kept => FolderOf(Charts[kept.Play.ChartId])).Distinct().Select(folder => new PassedFolder(folder.Category, folder.Level, InTheirOrder(passes[folder])));
    }

    private static IReadOnlyList<Pass> InTheirOrder(IEnumerable<Pass> passes)
    {
        var inOrder = new List<Pass>();
        foreach (var session in passes.GroupBy(pass => pass.Session))
        {
            var places = new SortedDictionary<int, Pass>();
            foreach (var pass in session)
                if (pass.Debut is { } place && place > inOrder.Count) places.TryAdd(place, pass);

            var rest = new Queue<Pass>(session.Except(places.Values).OrderByDescending(pass => pass.Debut != null));
            for (var place = inOrder.Count + 1; rest.Count > 0; place++)
                if (places.TryAdd(place, rest.Peek())) rest.Dequeue();
            inOrder.AddRange(places.Values);
        }

        return inOrder;
    }

    private static (ChartTypeCategory Category, int Level) FolderOf(Chart chart) => (chart.Type.Category(), chart.Level);
}

public sealed record KeptPlay(int At, RecentSessionsPage.ScoreEventRecord Play);
