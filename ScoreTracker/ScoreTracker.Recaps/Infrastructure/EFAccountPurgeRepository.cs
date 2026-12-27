using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.Recaps.Infrastructure.Entities;

namespace ScoreTracker.Recaps.Infrastructure;

internal sealed class EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned = { typeof(RecapEntity), typeof(RecapPartEntity) };

    public Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        return UserDataPurge.DeleteAll(factory, UserOwned, userId, cancellationToken);
    }
}
