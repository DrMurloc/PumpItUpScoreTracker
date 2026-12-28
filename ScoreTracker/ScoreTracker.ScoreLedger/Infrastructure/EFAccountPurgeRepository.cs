using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFAccountPurgeRepository : IAccountPurgeRepository
{
    internal static readonly Type[] UserOwned =
    {
        typeof(ScoreEventJournalEntity),
        typeof(PhoenixRecordStatsEntity),
        typeof(PhoenixRecordEntity),
        typeof(BestAttemptEntity),
        typeof(ScoreSessionEntity)
    };

    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFAccountPurgeRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    public async Task DeleteAllForUser(Guid userId, CancellationToken cancellationToken = default)
    {
        await UserDataPurge.DeleteAll(_factory, UserOwned, userId, cancellationToken);
        foreach (var mix in Enum.GetValues<MixEnum>())
        {
            _cache.Remove(EFPhoenixRecordsRepository.ScoreCache(userId, mix, SeasonId.AllTime));
            _cache.Remove(EFXXChartAttemptRepository.BestsCache(userId, mix));
        }
    }
}
