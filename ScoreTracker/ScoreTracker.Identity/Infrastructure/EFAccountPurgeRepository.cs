using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Data.Repositories;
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

    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    public async Task DeleteIdentityData(Guid userId, CancellationToken cancellationToken = default)
    {
        await UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);
        _cache.Remove(EFUserRepository.UiSettingsCacheKey(userId));
    }

    public async Task DeleteUser(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.User.Where(u => u.Id == userId).ExecuteDeleteAsync(cancellationToken);
    }
}
