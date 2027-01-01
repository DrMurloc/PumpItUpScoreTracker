using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Domain;
using ScoreTracker.Operations.Infrastructure.Entities;

namespace ScoreTracker.Operations.Infrastructure;

internal sealed class EFRunRepository(IDbContextFactory<ChartAttemptDbContext> factory) : IRunRepository
{
    private const string Job = nameof(RunKind.Job);
    private const string Finished = nameof(RunOutcome.Finished);
    private const string Crashed = nameof(RunOutcome.Crashed);
    private const string CutShort = nameof(RunOutcome.CutShort);

    public async Task Start(DateTimeOffset at, string commit, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await using var both = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.Set<RunEntity>().Where(r => r.EndedAt == null).ExecuteUpdateAsync(r => r
            .SetProperty(e => e.EndedAt, at)
            .SetProperty(e => e.Outcome, CutShort)
            .SetProperty(e => e.LongestMs, e => EF.Functions.DateDiffSecond(e.BeganAt, at) * 1000L), cancellationToken);
        database.Set<SiteStartEntity>().Add(new SiteStartEntity { At = at, Commit = commit });
        await database.SaveChangesAsync(cancellationToken);
        await both.CommitAsync(cancellationToken);
    }

    public async Task Save(RunRecord run, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var row = await database.Set<RunEntity>().FindAsync([run.Id], cancellationToken);
        if (row == null) database.Set<RunEntity>().Add(row = new RunEntity { Id = run.Id });
        Copy(run, row);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task AddToItsDay(RunRecord run, CancellationToken cancellationToken)
    {
        var (from, name) = (new DateTimeOffset(run.BeganAt.UtcDateTime.Date, TimeSpan.Zero), run.Name);
        var to = from.AddDays(1);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await using var both = await database.Database.BeginTransactionAsync(cancellationToken);
        var day = await database.Set<RunEntity>().Where(r => r.Name == name && r.Kind == Job && r.Outcome == Finished && r.Id != run.Id)
            .FirstOrDefaultAsync(r => r.BeganAt >= from && r.BeganAt < to, cancellationToken);
        if (day == null || await database.Set<RunEntity>().Where(r => r.Id == run.Id).ExecuteDeleteAsync(cancellationToken) == 0) return;
        Copy(Run.AddToItsDay(ToRecord(day), run), day);
        await database.SaveChangesAsync(cancellationToken);
        await both.CommitAsync(cancellationToken);
    }

    public async Task DeleteBefore(DateTimeOffset moment, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await database.Set<RunEntity>().Where(r => r.BeganAt < moment).ExecuteDeleteAsync(cancellationToken);
        await database.Set<SiteStartEntity>().Where(s => s.At < moment).ExecuteDeleteAsync(cancellationToken);
    }

    public Task<IReadOnlyList<RunRecord>> GetLast(CancellationToken cancellationToken)
    {
        return Read(runs => runs.Where(r => r.EndedAt == null || !runs.Any(other => other.Name == r.Name && other.EndedAt > r.EndedAt)), cancellationToken);
    }

    public Task<IReadOnlyList<RunRecord>> GetRuns(string name, int count, CancellationToken cancellationToken)
    {
        return Read(runs => runs.Where(r => r.Name == name).OrderByDescending(r => r.EndedAt ?? DateTimeOffset.MaxValue).Take(count), cancellationToken);
    }

    public Task<IReadOnlyList<RunRecord>> GetCrashes(DateTimeOffset since, CancellationToken cancellationToken)
    {
        return Read(runs => runs.Where(r => r.EndedAt >= since && (r.Outcome == Crashed || r.Outcome == CutShort)).OrderByDescending(r => r.EndedAt),
            cancellationToken);
    }

    public async Task<IReadOnlyList<SiteStartRecord>> GetStarts(DateTimeOffset since, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var starts = await database.Set<SiteStartEntity>().AsNoTracking().OrderBy(s => s.At).ToArrayAsync(cancellationToken);
        return starts.Select((start, i) => new SiteStartRecord(start.At, start.Commit, i > 0 && starts[i - 1].Commit != start.Commit))
            .Where(start => start.At >= since).Reverse().ToArray();
    }

    private async Task<IReadOnlyList<RunRecord>> Read(Func<IQueryable<RunEntity>, IQueryable<RunEntity>> which, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return (await which(database.Set<RunEntity>().AsNoTracking()).ToArrayAsync(cancellationToken)).Select(ToRecord).ToArray();
    }

    private static void Copy(RunRecord run, RunEntity row)
    {
        (row.Name, row.Kind, row.BeganAt, row.EndedAt, row.Outcome) = (run.Name, run.Kind.ToString(), run.BeganAt, run.EndedAt, run.Outcome?.ToString());
        (row.Times, row.LongestMs, row.MoreCrashes, row.MoreWentOn) = (run.Times, (long?)run.Longest?.TotalMilliseconds, run.MoreCrashes, run.MoreWentOn);
        row.ErrorsJson = run.Errors.Count == 0 ? null : JsonSerializer.Serialize(run.Errors);
    }

    private static RunRecord ToRecord(RunEntity row)
    {
        return new RunRecord(row.Id, row.Name, Enum.Parse<RunKind>(row.Kind), row.BeganAt, row.EndedAt,
            row.Outcome == null ? null : Enum.Parse<RunOutcome>(row.Outcome), row.Times, row.LongestMs is { } ms ? TimeSpan.FromMilliseconds(ms) : null,
            row.ErrorsJson == null ? [] : JsonSerializer.Deserialize<RunErrorRecord[]>(row.ErrorsJson)!, row.MoreCrashes, row.MoreWentOn);
    }
}
