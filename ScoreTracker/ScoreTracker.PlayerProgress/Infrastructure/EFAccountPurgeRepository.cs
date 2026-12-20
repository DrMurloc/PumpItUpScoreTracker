using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Infrastructure.Entities;

namespace ScoreTracker.PlayerProgress.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(UserTitleEntity),
        typeof(SuggestionFeedbackEntity),
        typeof(ScoreHighlightEntity),
        typeof(PlayerMilestoneEntity),
        typeof(PlayerFolderLevelEntity),
        typeof(PlayerHighlightEntity),
        typeof(PlayerSeasonRecapEntity),
        typeof(PlayerHistoryEntity),
        typeof(PlayerStatsEntity),
        typeof(UserHighestTitleEntity)
    };

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        return UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);
    }
}
