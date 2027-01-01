using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Infrastructure.Entities;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class EFPutAwayRepository(IDbContextFactory<ChartAttemptDbContext> factory) : IPutAwayRepository
{
    public async Task PutAway(PutAwayRecord issue, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        if (await IsUpdatedAsync(database, issue, cancellationToken)) return;
        database.Set<PutAwayIssueEntity>().Add(new PutAwayIssueEntity { Key = issue.Key, At = issue.At, Amount = issue.Amount });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (!await IsUpdatedAsync(database, issue, cancellationToken)) throw;
        }
    }

    private static async Task<bool> IsUpdatedAsync(ChartAttemptDbContext database, PutAwayRecord issue, CancellationToken cancellationToken)
    {
        return await database.Set<PutAwayIssueEntity>().Where(row => row.Key == issue.Key)
            .ExecuteUpdateAsync(row => row.SetProperty(each => each.At, issue.At).SetProperty(each => each.Amount, issue.Amount), cancellationToken) > 0;
    }

    public async Task ShowAgain(IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<PutAwayIssueEntity>().Where(issue => keys.Contains(issue.Key)).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<StartsAndPutAwayRecord> GetWithStarts(DateTimeOffset since, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<SiteStartEntity>().Select(start => new { start.At, Words = start.Commit, Amount = (double?)null })
            .Concat(database.Set<PutAwayIssueEntity>().Select(issue => new { issue.At, Words = issue.Key, Amount = (double?)issue.Amount }))
            .OrderBy(row => row.At).ToArrayAsync(cancellationToken);
        var starts = rows.Where(row => row.Amount == null).ToArray();
        return new StartsAndPutAwayRecord(
            starts.Select((start, i) => new SiteStartRecord(start.At, start.Words, i > 0 && starts[i - 1].Words != start.Words)).Where(start => start.At >= since).Reverse().ToArray(),
            rows.Where(row => row.Amount != null).Select(row => new PutAwayRecord(row.Words, row.At, row.Amount!.Value)).ToArray());
    }
}
