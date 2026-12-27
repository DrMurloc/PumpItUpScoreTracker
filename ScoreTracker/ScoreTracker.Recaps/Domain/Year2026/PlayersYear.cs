using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PlayersYear
{
    public const int EnoughPlays = 50;

    private static readonly PlayerOnMix Nothing = new(MixEnum.Phoenix2, Array.Empty<RecapPlay>(),
        new Dictionary<Guid, PassedChart>());

    private readonly Dictionary<Badge2026, MeasuredBadge?> _badges = new();
    private readonly Lazy<OwnClock> _clock;
    private readonly Lazy<OneOfTheCrowd> _inTheCrowd;
    private readonly Lazy<IReadOnlyList<bool>> _isWhole;
    private readonly Lazy<IReadOnlyList<RecapPlay>> _passes;

    public PlayersYear(RecapPlayer player, Crowd crowd)
    {
        Player = player;
        Crowd = crowd;
        Phoenix2 = player.Scores.Mixes.GetValueOrDefault(MixEnum.Phoenix2) ?? Nothing;
        _clock = new Lazy<OwnClock>(() => OwnDays.ClockOf(player));
        _inTheCrowd = new Lazy<OneOfTheCrowd>(() => new OneOfTheCrowd(YearForOthers.Of(new TheirYear(this)), Person, crowd));
        _isWhole = new Lazy<IReadOnlyList<bool>>(() => WholeSessions.Among(Phoenix2, player.Imports));
        _passes = new Lazy<IReadOnlyList<RecapPlay>>(() => PassesOf(Phoenix2));
    }

    public PlayersYear(RecapPlayer player, Crowd crowd, IReadOnlyDictionary<Badge2026, MeasuredBadge> badges)
        : this(player, crowd)
    {
        foreach (var badge in Badges.All.Keys)
            _badges[badge] = badges.TryGetValue(badge, out var measured) ? measured : null;
    }

    public RecapPlayer Player { get; }

    public Crowd Crowd { get; }

    public PlayerOnMix Phoenix2 { get; }

    public OwnClock Clock => _clock.Value;

    public IReadOnlyList<RecapPlay> Passes => _passes.Value;

    public Guid Person => Player.SecondAccountOf ?? Player.Id;

    public OneOfTheCrowd InTheCrowd => _inTheCrowd.Value;

    public bool HasFiftyPlays => Phoenix2.Plays.Count >= EnoughPlays;

    public bool HasDatesOnMostPlays => Phoenix2.DatedPlays.Count * 10 >= Phoenix2.Plays.Count * 7;

    public bool IsWhole(int session)
    {
        return _isWhole.Value[session];
    }

    public bool Holds(Badge2026 badge)
    {
        return Measured(badge) is { IsEarned: true };
    }

    public double ValueOf(Badge2026 badge)
    {
        return Measured(badge)!.Value.Value;
    }

    public MeasuredBadge? Measured(Badge2026 badge)
    {
        if (!_badges.TryGetValue(badge, out var measured))
            _badges[badge] = measured = Badges.All[badge].Of(this);
        return measured;
    }

    private static IReadOnlyList<RecapPlay> PassesOf(PlayerOnMix player)
    {
        return player.Plays.Where(play => !play.IsBroken)
            .Concat(player.PassedCharts.Values.Select(passed => new RecapPlay(passed.Chart, DateTimeOffset.MaxValue,
                false, passed.BestScore, passed.Plate, false, false, false, false, null)))
            .ToArray();
    }
}
