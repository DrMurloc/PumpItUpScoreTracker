using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Identity.Domain;
using ScoreTracker.Identity.Infrastructure.Entities;

namespace ScoreTracker.Identity.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(UserApiTokenEntity),
        typeof(UserSettingsEntity),
        typeof(SavedChartEntity),
        typeof(ExternalLoginEntity),
        typeof(UserImportCredentialKeyEntity)
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public Task DeleteIdentityData(Guid userId, CancellationToken cancellationToken = default)
    {
        return UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);
    }

    public async Task DeleteUser(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.User.Where(u => u.Id == userId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetRemovedAccounts(CancellationToken cancellationToken = default)
    {
        var purged = MergeState.Purged.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<MergeRequestEntity>().Where(m => m.State == purged).Select(m => m.RetiredUserId)
            .Union(database.Set<AccountDeletionRequestEntity>().Where(d => d.PurgedAt != null).Select(d => d.UserId))
            .ToArrayAsync(cancellationToken);
    }
}
