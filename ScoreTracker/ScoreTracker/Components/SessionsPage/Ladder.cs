using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components.SessionsPage;

public sealed record Rung(Name Title, int At);

public sealed class Ladder
{
    private readonly IReadOnlyList<IReadOnlyList<Rung>> _completed;
    private readonly IReadOnlyList<SkylineSession> _sessions;

    private Ladder(PlayerSkyline skyline, IEnumerable<PhoenixTitle> titles, PumbilityPool? pool)
    {
        _sessions = skyline.Sessions;
        Pool = pool;
        Rungs = titles.Select(title => new Rung(title.Name, title.CompletionRequired)).OrderBy(rung => rung.At).ToArray();
        _completed = _sessions.Select(session => (IReadOnlyList<Rung>)Rungs.IntersectBy(skyline.TitlesOf(session), rung => rung.Title).ToArray()).ToArray();
        Way = pool is { } of ? skyline.WayOf(of) : new WayUp(_sessions, MovesOfItsTitles(skyline));
    }

    public PumbilityPool? Pool { get; }

    public ChartTypeCategory? Type => Pool switch
    {
        PumbilityPool.Singles => ChartTypeCategory.Single,
        PumbilityPool.Doubles => ChartTypeCategory.Double,
        _ => null
    };

    public IReadOnlyList<Rung> Rungs { get; }

    public WayUp Way { get; }

    public static IReadOnlyList<Ladder> Of(PlayerSkyline skyline) => skyline.Mix.UsesPhoenix2Pumbility()
        ? Enum.GetValues<PumbilityPool>().Select(pool => new Ladder(skyline, PumbilityLadders.For(skyline.Mix, pool), pool)).ToArray()
        : TitleLists.HasDifficultyTitles(skyline.Mix)
            ? TitleLists.For(skyline.Mix)!.BuildList().OfType<PhoenixDifficultyTitle>().GroupBy(title => (int)title.Level).Select(level => new Ladder(skyline, level, null)).ToArray()
            : [];

    public IReadOnlyList<Rung> CompletedIn(SkylineSession session) => _completed[session.At];

    public Rung? Below(Rung rung) => Rungs.LastOrDefault(other => other.At < rung.At);

    public Rung? Above(double rating) => Rungs.FirstOrDefault(rung => rung.At > rating);

    public double ShareOf(Rung rung, double rating) => Math.Clamp((rating - FloorOf(rung)) / (rung.At - FloorOf(rung)), 0, 1);

    public SkylineSession? Reaching(Rung? rung, SkylineSession last) => rung == null ? null
        : _sessions.Take(last.At + 1).FirstOrDefault(session => _completed[session.At].Contains(rung)) ?? Way.Passing(rung.At, last);

    private int FloorOf(Rung rung) => Below(rung)?.At ?? 0;

    private Move?[] MovesOfItsTitles(PlayerSkyline skyline)
    {
        var moves = new Move?[_sessions.Count];
        double? holds = null;
        foreach (var session in _sessions)
        {
            var progress = skyline.MilestonesOf(session).Where(each => each.Kind == MilestoneKind.TitleProgress).Select(each => (Rung: Rungs.FirstOrDefault(rung => rung.Title.ToString() == each.Title), each.OldValue, each.NewValue)).Where(each => each.Rung != null).ToArray();
            var reached = progress.Select(each => RatingAt(each.Rung!, each.NewValue)).Concat(_completed[session.At].Select(rung => (double)rung.At)).DefaultIfEmpty(holds ?? 0).Max();
            if (progress.Length == 0 && _completed[session.At].Count == 0) moves[session.At] = holds is { } still ? new Move(still, still) : null;
            else moves[session.At] = new Move(holds ?? (_completed[session.At].Count == 0 ? RatingAt(progress[0].Rung!, progress[0].OldValue) : null), reached);
            holds = moves[session.At]?.To;
        }

        return moves;
    }

    private double RatingAt(Rung rung, double? share) => FloorOf(rung) + (share ?? 0) * (rung.At - FloorOf(rung));
}
