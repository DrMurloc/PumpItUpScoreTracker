using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Components.Leaderboards;

namespace ScoreTracker.Web.Services;

public static class PlayerCards
{
    public static PlayerCard Of(User player, string? flag, Guid? reader)
    {
        var hasAPage = player.IsPublic || player.Id == reader;
        return new PlayerCard(player.Name)
        {
            Picture = player.ProfileImage.ToString(),
            Country = player.Country is { } country ? LeaderboardBoard.ShortNameOf(country) : null,
            Flag = flag,
            IsPrivate = !hasAPage,
            Href = hasAPage ? $"/Player/{player.Id}" : null
        };
    }
}
