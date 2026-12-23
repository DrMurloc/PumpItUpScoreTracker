using ScoreTracker.Domain.Models;

namespace ScoreTracker.Leaderboards.Domain;

internal static class NumberPrivacy
{
    public static bool ShowsNumbersTo(this User player, Guid? viewerId)
    {
        return player.IsPublic || player.Id == viewerId;
    }
}
