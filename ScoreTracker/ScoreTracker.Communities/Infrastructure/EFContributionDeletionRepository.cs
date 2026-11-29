using Microsoft.EntityFrameworkCore;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.Communities.Infrastructure;

internal sealed class EFContributionDeletionRepository : IContributionDeletionRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFContributionDeletionRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public Task Delete(Guid userId, ContributionDeletionItems items,
        CancellationToken cancellationToken = default)
    {
        if (!items.HasFlag(ContributionDeletionItems.CommunityMemberships)) return Task.CompletedTask;
        return UserDataPurge.DeleteAll(_factory, new[]
        {
            typeof(CommunityHighlightEntity),
            typeof(CommunityMembershipEntity)
        }, userId, cancellationToken);
    }
}
