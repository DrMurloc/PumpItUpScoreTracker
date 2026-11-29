using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.HomePage.Domain;
using ScoreTracker.HomePage.Infrastructure.Entities;

namespace ScoreTracker.HomePage.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(HomePageEntity)
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        await using (var database = await _factory.CreateDbContextAsync(cancellationToken))
        {
            var pageIds = database.Set<HomePageEntity>().Where(p => p.UserId == userId).Select(p => p.Id);
            await database.Set<HomePageWidgetEntity>().Where(w => pageIds.Contains(w.PageId))
                .ExecuteDeleteAsync(cancellationToken);
        }

        await UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);
    }
}
