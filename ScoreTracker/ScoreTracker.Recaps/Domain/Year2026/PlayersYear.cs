using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class PlayersYear
{
    public const int EnoughPlays = 50;

    private static readonly PlayerOnMix Nothing = new(MixEnum.Phoenix2, Array.Empty<RecapPlay>(),
        new Dictionary<Guid, PassedChart>());

    private readonly Dictionary<Badge2026, MeasuredBadge?> _badges = new();
    private readonly Lazy<IReadOnlyList<bool>> _isWhole;

    public PlayersYear(RecapPlayer player, Crowd crowd)
    {
        Player = player;
        Crowd = crowd;
        Phoenix2 = player.Scores.Mixes.GetValueOrDefault(MixEnum.Phoenix2) ?? Nothing;
        _isWhole = new Lazy<IReadOnlyList<bool>>(() => WholeSessions.Among(Phoenix2, player.Imports));
    }

    public RecapPlayer Player { get; }

    public Crowd Crowd { get; }

    public PlayerOnMix Phoenix2 { get; }

    public Guid Person => Player.SecondAccountOf ?? Player.Id;

    public bool HasFiftyPlays => Phoenix2.Plays.Count >= EnoughPlays;

    public bool IsWhole(int session)
    {
        return _isWhole.Value[session];
    }

    public bool Holds(Badge2026 badge)
    {
        return Measured(badge) is { IsEarned: true };
    }

    public MeasuredBadge? Measured(Badge2026 badge)
    {
        if (!_badges.TryGetValue(badge, out var measured))
            _badges[badge] = measured = Badges.All[badge].Of(this);
        return measured;
    }
}
