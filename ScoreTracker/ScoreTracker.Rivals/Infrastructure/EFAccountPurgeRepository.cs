using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.Rivals.Infrastructure.Entities;

namespace ScoreTracker.Rivals.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(RivalEntity),
        typeof(RivalBlockEntity),
        typeof(RivalInviteCodeEntity)
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        await database.Set<RivalEntity>()
            .Where(r => r.OwnerUserId == userId || r.TargetUserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await database.Set<RivalBlockEntity>()
            .Where(b => b.UserId == userId || b.BlockedUserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await database.Set<RivalInviteCodeEntity>()
            .Where(c => c.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
