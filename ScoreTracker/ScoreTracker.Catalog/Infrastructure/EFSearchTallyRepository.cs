using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFSearchTallyRepository : ISearchTallyRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFSearchTallyRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task Increment(DateOnly day, SearchEnd ended, bool isQuestion, bool isPhone,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Database.ExecuteSqlInterpolatedAsync($"""
            MERGE [scores].[SearchTally] WITH (HOLDLOCK) AS [kept]
            USING (SELECT {day} AS [Day], {ended.ToString()} AS [Ended], {isQuestion} AS [IsQuestion], {isPhone} AS [IsPhone]) AS [one]
            ON [kept].[Day] = [one].[Day] AND [kept].[Ended] = [one].[Ended]
                AND [kept].[IsQuestion] = [one].[IsQuestion] AND [kept].[IsPhone] = [one].[IsPhone]
            WHEN MATCHED THEN UPDATE SET [Count] = [kept].[Count] + 1
            WHEN NOT MATCHED THEN INSERT ([Day], [Ended], [IsQuestion], [IsPhone], [Count])
                VALUES ([one].[Day], [one].[Ended], [one].[IsQuestion], [one].[IsPhone], 1);
            """, cancellationToken);
    }

    public async Task<IReadOnlyList<SearchTally>> GetTotalsSince(DateOnly day,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var totals = await database.Set<SearchTallyEntity>()
            .Where(t => t.Day >= day)
            .GroupBy(t => new { t.Ended, t.IsQuestion, t.IsPhone })
            .Select(g => new { g.Key, Count = g.Sum(t => t.Count) })
            .ToArrayAsync(cancellationToken);
        return totals.Select(t => new SearchTally(Enum.Parse<SearchEnd>(t.Key.Ended), t.Key.IsQuestion, t.Key.IsPhone,
            t.Count)).ToArray();
    }
}
