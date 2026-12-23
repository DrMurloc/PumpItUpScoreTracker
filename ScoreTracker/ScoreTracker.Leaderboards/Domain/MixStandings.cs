using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Leaderboards.Domain;

[ExcludeFromCodeCoverage]
internal sealed record RankedPlayer(User User, PlayerFigures Figures);

[ExcludeFromCodeCoverage]
internal sealed record SeenPlayer(User User, PlayerFigures Figures, PlayerVisibility Seen);

internal sealed record MixStandings(DateTimeOffset ReadAt, IReadOnlyList<RankedPlayer> Players)
{
    public IReadOnlyList<SeenPlayer> SeenBy(PlayerAudience viewer)
    {
        return Players
            .Select(p => new SeenPlayer(p.User, p.Figures, viewer.Describe(p.User.Id, p.User.IsPublic)))
            .Where(p => p.Seen.CanView)
            .ToArray();
    }
}
