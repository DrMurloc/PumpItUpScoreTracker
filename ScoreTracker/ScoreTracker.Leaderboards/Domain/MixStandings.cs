using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Leaderboards.Domain;

[ExcludeFromCodeCoverage]
internal sealed record RankedPlayer(User User, PlayerFigures Figures,
    IReadOnlyDictionary<LeaderboardKind, double> OnMonday);

[ExcludeFromCodeCoverage]
internal sealed record SeenPlayer(User User, PlayerFigures Figures,
    IReadOnlyDictionary<LeaderboardKind, double> OnMonday, PlayerVisibility Seen);

internal sealed record MixStandings(DateTimeOffset ReadAt, IReadOnlyList<RankedPlayer> Players, BoardsSoFar SoFar)
{
    public IReadOnlyList<SeenPlayer> SeenBy(PlayerAudience viewer)
    {
        return Players
            .Select(p => new SeenPlayer(p.User, FiguresFor(viewer, p), p.OnMonday,
                viewer.Describe(p.User.Id, p.User.IsPublic)))
            .Where(p => p.Seen.CanView)
            .ToArray();
    }

    public EveryoneTogether PublicPlayersTogether()
    {
        var numbers = Players.Where(p => p.User.IsPublic).Select(p => p.Figures.Numbers).OfType<NumberFigures>().ToArray();
        return new EveryoneTogether(numbers.Sum(n => n.ArrowsPressed), new TimeSpan(numbers.Sum(n => n.TimePlayed.Ticks)),
            numbers.Sum(n => n.Plays), numbers.Sum(n => n.PerfectGames));
    }

    private static PlayerFigures FiguresFor(PlayerAudience viewer, RankedPlayer player)
    {
        return player.User.ShowsNumbersTo(viewer.ViewerId) ? player.Figures : player.Figures with { Numbers = null };
    }
}
