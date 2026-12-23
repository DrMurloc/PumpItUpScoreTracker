using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure.Entities;

namespace ScoreTracker.Leaderboards.Infrastructure;

internal sealed class EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned = { typeof(PlayerNumberEntity), typeof(LeaderboardMondayEntity) };

    public Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        return UserDataPurge.DeleteAll(factory, UserOwned, userId, cancellationToken);
    }
}
