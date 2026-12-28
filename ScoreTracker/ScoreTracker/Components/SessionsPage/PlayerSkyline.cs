using ScoreTracker.Components;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed class PlayerSkyline
{
    private const double NoLevel = 1;
    private const double AGain = .005;

    private static readonly string[] Boards = [OfficialPumbilityBoardNames.Combined, OfficialPumbilityBoardNames.Doubles, OfficialPumbilityBoardNames.Singles];

    private readonly ILookup<Guid, KeptPlay> _plays;
    private readonly ILookup<int, PlayerMilestoneRecord> _milestones;
    private readonly IReadOnlyDictionary<string, IReadOnlyList<Move?>> _places;
    private readonly IReadOnlyList<Move?> _pumbility;
    private readonly IReadOnlyDictionary<ChartTypeCategory, IReadOnlyList<Move?>> _levels;

    public PlayerSkyline(MixEnum mix, SessionHistory history, IReadOnlyDictionary<Guid, Chart> charts, IEnumerable<PlayerMilestoneRecord> milestones, PlayerStatsRecord? today = null)
    {
        Mix = mix;
        Charts = charts;
        PlaysCountSince = history.PlaysCountSince;
        Sessions = (history.BeforeSessions is { } before ? history.Sessions.Prepend(before) : history.Sessions)
            .Select((told, at) => new SkylineSession(at, told.Group.SessionId == null ? null : history.BeforeSessions == null ? at + 1 : at, told)).ToArray();
        var played = Sessions.SelectMany(session => session.Told.Group.Rows.Reverse(), (session, play) => new KeptPlay(session.At, play)).Where(kept => charts.ContainsKey(kept.Play.ChartId)).ToArray();
        _plays = played.ToLookup(kept => kept.Play.ChartId);
        Streets = Street.Of(FoldersOf(played));

        var passed = Streets.SelectMany(street => street.Towers).SelectMany(tower => tower.Passes).CountBy(pass => pass.Session).ToDictionary();
        var soFar = 0;
        Sessions = Sessions.Select(session => session with { PassedSoFar = soFar += passed.GetValueOrDefault(session.At) }).ToArray();

        var sessionOf = Sessions.SelectMany(session => session.StoredIds, (session, id) => (Id: id, session.At)).ToDictionary(stored => stored.Id, stored => stored.At);
        _milestones = milestones.Where(each => each.SessionId is { } id && sessionOf.ContainsKey(id)).OrderBy(each => each.OccurredAt).ToLookup(each => sessionOf[each.SessionId!.Value]);
        _pumbility = MovesOf(MilestoneKind.PumbilityGain, today?.SkillRating);
        _levels = new Dictionary<ChartTypeCategory, IReadOnlyList<Move?>>
        {
            [ChartTypeCategory.Single] = MovesOf(MilestoneKind.SinglesCompetitiveGain, today?.SinglesCompetitiveLevel),
            [ChartTypeCategory.Double] = MovesOf(MilestoneKind.DoublesCompetitiveGain, today?.DoublesCompetitiveLevel)
        };
        _places = new Dictionary<string, IReadOnlyList<Move?>>
        {
            [OfficialPumbilityBoardNames.Combined] = MovesOf(MilestoneKind.OfficialPumbilityRank, today?.EstimatedPumbilityRank, OfficialPumbilityBoardNames.Combined),
            [OfficialPumbilityBoardNames.Singles] = MovesOf(MilestoneKind.OfficialPumbilityRank, today?.EstimatedSinglesPumbilityRank, OfficialPumbilityBoardNames.Singles),
            [OfficialPumbilityBoardNames.Doubles] = MovesOf(MilestoneKind.OfficialPumbilityRank, today?.EstimatedDoublesPumbilityRank, OfficialPumbilityBoardNames.Doubles)
        };
    }

    public MixEnum Mix { get; }

    public IReadOnlyList<SkylineSession> Sessions { get; }

    public IReadOnlyList<Street> Streets { get; }

    public IReadOnlyDictionary<Guid, Chart> Charts { get; }

    public DateTimeOffset? PlaysCountSince { get; }

    public SkylineSession? Latest => Sessions.LastOrDefault();

    public SkylineSession? Holding(Guid storedId) => Sessions.FirstOrDefault(session => session.StoredIds.Contains(storedId));

    public IEnumerable<PlayerMilestoneRecord> MilestonesOf(SkylineSession session) => _milestones[session.At];

    public IEnumerable<KeptPlay> PlaysOn(Chart chart) => _plays[chart.Id];

    public IEnumerable<Chart> ChartsOf(SkylineSession session) => session.Told.Group.Rows.Select(play => play.ChartId).Distinct().Where(Charts.ContainsKey).Select(id => Charts[id]);

    public IReadOnlyList<NightColumn> NightOf(SkylineSession session)
    {
        var plays = session.Told.Group.Rows.Where(play => Charts.ContainsKey(play.ChartId)).ToLookup(play => (FolderOf(Charts[play.ChartId]), play.Classification));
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
        var steps = MovesTo(session, _pumbility).Where(some => some.To > 0).Select(some => new ClimbStep(some.From ?? 0, some.To)).ToArray();
        var sinceTheGem = steps.SkipWhile(step => step.After < gem).ToArray();
        return new SkylineNumber(NumberKind.Pumbility, move.To)
        {
            By = move.From > 0 ? move.By : 0,
            Level = level,
            Steps = sinceTheGem.Length > 1 ? sinceTheGem : steps,
            Low = gem > 0 && sinceTheGem.Length > 1 ? gem - (move.To - gem) * .3 : 0,
            High = move.To
        };
    }

    private SkylineNumber? PlaceAfter(SkylineSession session) => Boards
        .Select(board => _places[board][session.At] is { } move ? new SkylineNumber(NumberKind.World, move.To) { By = -move.By, From = move.From, Board = board } : null)
        .FirstOrDefault(number => number != null);

    private SkylineNumber? LevelAfter(SkylineSession session, ChartTypeCategory type)
    {
        if (Streets.All(street => street.Category != type) || _levels[type][session.At] is not { To: > NoLevel } move) return null;

        var moves = _levels[type].Take(session.At + 1).ToArray();
        var whole = (int)Math.Floor(move.To);
        var above = Array.FindIndex(moves, some => some?.To >= whole);
        var wasSeen = moves[above] is { From: > NoLevel } passing ? passing.From < whole : Sessions[above] is { At: 0, Number: 1 };
        return new SkylineNumber(type == ChartTypeCategory.Single ? NumberKind.SinglesLevel : NumberKind.DoublesLevel, move.To)
        {
            By = move is { From: > NoLevel, By: >= AGain } ? move.By : 0,
            Whole = whole,
            IsNewWhole = move.From > NoLevel && move.From < whole,
            Since = wasSeen && above != session.At ? Sessions[above] : null,
            Steps = MovesTo(session, _levels[type]).Where(some => some.To > NoLevel).Select(some => new ClimbStep(some.From > NoLevel ? some.From.Value : some.To, some.To)).ToArray(),
            Low = Math.Max(0, Math.Floor(moves.Min(some => some is { To: > NoLevel } ? some.To : move.To)) - .5),
            High = move.To * 1.002
        };
    }

    private static IEnumerable<Move> MovesTo(SkylineSession session, IReadOnlyList<Move?> moves) => moves.Take(session.At + 1).OfType<Move>();

    private IReadOnlyList<Move?> MovesOf(MilestoneKind kind, double? today, string? board = null)
    {
        var moves = new Move?[Sessions.Count];
        double? holds = null;
        for (var at = 0; at < moves.Length; at++)
        {
            var own = _milestones[at].Where(each => each.Kind == kind && each.NewValue != null && (board == null || each.Detail == board)).ToArray();
            if (own.Length > 0) moves[at] = new Move(own[0].OldValue, own[^1].NewValue!.Value);
            else if (holds is { } still) moves[at] = new Move(still, still);
            holds = moves[at]?.To;
        }

        var first = Array.FindIndex(moves, move => move != null);
        if (first > 0 && moves[first]!.From is { } before) moves[first - 1] = new Move(before, before);
        if (first < 0 && moves.Length > 0 && today is { } now) moves[^1] = new Move(now, now);
        return moves;
    }

    private IEnumerable<PassedFolder> FoldersOf(IReadOnlyCollection<KeptPlay> played)
    {
        var better = played.Where(kept => kept.Play.Classification == ScoreEventClassification.Upscore).ToLookup(kept => kept.Play.ChartId, kept => kept.At);
        var passes = played.Where(kept => kept.Play.Classification == ScoreEventClassification.NewPass).DistinctBy(kept => kept.Play.ChartId).GroupBy(kept => kept.At)
            .SelectMany(session => session.Select((kept, turn) => new Pass(Charts[kept.Play.ChartId], session.Key, turn, better[kept.Play.ChartId].Where(later => later > session.Key).Distinct().ToArray())))
            .ToLookup(pass => FolderOf(pass.Chart));
        return played.Select(kept => FolderOf(Charts[kept.Play.ChartId])).Distinct().Select(folder => new PassedFolder(folder.Category, folder.Level, passes[folder].ToArray()));
    }

    private static (ChartTypeCategory Category, int Level) FolderOf(Chart chart) => (chart.Type.Category(), chart.Level);

    private sealed record Move(double? From, double To)
    {
        public double By => To - From ?? 0;
    }
}

public sealed record KeptPlay(int At, RecentSessionsPage.ScoreEventRecord Play);
