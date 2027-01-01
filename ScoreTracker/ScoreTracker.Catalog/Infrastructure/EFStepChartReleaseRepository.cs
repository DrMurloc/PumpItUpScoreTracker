using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFStepChartReleaseRepository(IDbContextFactory<ChartAttemptDbContext> factory) : IStepChartReleaseRepository
{
    private const int LongestReason = 1000;
    private const char BetweenCharts = '\n';

    private static readonly TimeSpan LongestLoad = TimeSpan.FromMinutes(30);

    public async Task<IReadOnlyList<MetRelease>> GetAll(CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<StepChartReleaseEntity>().Select(row => new MetRelease(row.PublishedAt, row.Number, row.LoadedAt, row.WhyNot)).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>?> GetChartsOfTheLastLoaded(CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<StepChartReleaseEntity>().Where(row => row.LoadedAt != null).OrderByDescending(row => row.PublishedAt).Select(row => row.Charts).FirstOrDefaultAsync(cancellationToken))?.Split(BetweenCharts);
    }

    public async Task<bool> TryBegin(DateTimeOffset publishedAt, int number, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var longAgo = now - LongestLoad;
        if (await Of(database, publishedAt).Where(row => row.LoadedAt == null && row.WhyNot == null && (row.BegunAt == null || row.BegunAt < longAgo)).ExecuteUpdateAsync(row => row.SetProperty(each => each.BegunAt, now), cancellationToken) == 1) return true;
        if (await Of(database, publishedAt).AnyAsync(cancellationToken)) return false;
        database.Add(new StepChartReleaseEntity { PublishedAt = publishedAt, Number = number, BegunAt = now });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            if (await Of(database, publishedAt).AnyAsync(cancellationToken)) return false;
            throw;
        }
    }

    public async Task Finish(DateTimeOffset publishedAt, int number, DateTimeOffset loadedAt, IReadOnlyCollection<string>? charts, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var row = await Of(database, publishedAt).SingleOrDefaultAsync(cancellationToken);
        if (row == null) database.Add(row = new StepChartReleaseEntity { PublishedAt = publishedAt, Number = number });
        (row.BegunAt, row.LoadedAt, row.Charts) = (null, loadedAt, charts == null ? null : string.Join(BetweenCharts, charts));
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task Refuse(DateTimeOffset publishedAt, string why, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var shortened = why.Length <= LongestReason ? why : $"{why[..(LongestReason - 1)]}…";
        await Of(database, publishedAt).ExecuteUpdateAsync(row => row.SetProperty(each => each.BegunAt, (DateTimeOffset?)null).SetProperty(each => each.WhyNot, shortened), cancellationToken);
    }

    public async Task LetGo(DateTimeOffset publishedAt, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await Of(database, publishedAt).ExecuteUpdateAsync(row => row.SetProperty(each => each.BegunAt, (DateTimeOffset?)null), cancellationToken);
    }

    private static IQueryable<StepChartReleaseEntity> Of(ChartAttemptDbContext database, DateTimeOffset publishedAt) => database.Set<StepChartReleaseEntity>().Where(row => row.PublishedAt == publishedAt);
}
