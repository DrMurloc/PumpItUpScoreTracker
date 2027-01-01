using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class EFImportResultRepository : IImportResultRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFImportResultRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<Guid> Open(Guid userId, MixEnum mix, ImportKind kind, string? cardId,
        DateTimeOffset startedAt, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var id = Guid.NewGuid();
        database.Set<ImportResultEntity>().Add(new ImportResultEntity
        {
            Id = id,
            UserId = userId,
            MixId = MixIds.For(mix),
            Kind = kind.ToString(),
            CardId = string.IsNullOrWhiteSpace(cardId) ? null : cardId,
            StartedAt = startedAt
        });
        await database.SaveChangesAsync(cancellationToken);
        return id;
    }

    public async Task Close(Guid id, DateTimeOffset finishedAt, ImportOutcome outcome, int? scoreCount,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ImportResultEntity>()
            .Where(r => r.Id == id && r.FinishedAt == null)
            .ExecuteUpdateAsync(u => u
                .SetProperty(r => r.FinishedAt, finishedAt)
                .SetProperty(r => r.Outcome, outcome.ToString())
                .SetProperty(r => r.ScoreCount, scoreCount), cancellationToken);
    }

    public async Task AttachSession(Guid id, Guid sessionId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ImportResultEntity>()
            .Where(r => r.Id == id)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.SessionId, sessionId), cancellationToken);
    }

    public async Task<int> CloseAbandoned(DateTimeOffset startedBefore, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ImportResultEntity>()
            .Where(r => r.FinishedAt == null && r.StartedAt < startedBefore)
            .ExecuteUpdateAsync(u => u
                .SetProperty(r => r.FinishedAt, at)
                .SetProperty(r => r.Outcome, ImportOutcome.Interrupted.ToString())
                .SetProperty(r => r.AcknowledgedAt, at), cancellationToken);
    }

    public async Task<IReadOnlyList<ImportRunForRecovery>> GetUnfinishedStartedBetween(DateTimeOffset from,
        DateTimeOffset before, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ImportResultEntity>()
            .Where(r => r.FinishedAt == null && r.StartedAt >= from && r.StartedAt < before)
            .OrderByDescending(r => r.StartedAt)
            .Select(r => new ImportRunForRecovery(r.Id, r.UserId, r.SessionId, r.StartedAt, r.FinishedAt))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ImportRunForRecovery>> GetFailedSince(DateTimeOffset since,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var completed = ImportOutcome.Completed.ToString();
        return await database.Set<ImportResultEntity>()
            .Where(r => r.FinishedAt >= since && r.StartedAt >= since && r.SessionId != null &&
                        r.Outcome != completed)
            .OrderByDescending(r => r.FinishedAt)
            .Select(r => new ImportRunForRecovery(r.Id, r.UserId, r.SessionId, r.StartedAt, r.FinishedAt))
            .ToArrayAsync(cancellationToken);
    }

    public async Task MarkInterrupted(Guid id, DateTimeOffset finishedAt,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ImportResultEntity>()
            .Where(r => r.Id == id && r.FinishedAt == null)
            .ExecuteUpdateAsync(u => u
                .SetProperty(r => r.FinishedAt, finishedAt)
                .SetProperty(r => r.Outcome, ImportOutcome.Interrupted.ToString()), cancellationToken);
    }

    public async Task<ImportAttemptRecord?> GetUnacknowledgedInterrupted(Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var row = await database.Set<ImportResultEntity>()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null || row.AcknowledgedAt != null) return null;
        return row.Outcome == ImportOutcome.Interrupted.ToString() ? Map(row) : null;
    }

    public async Task Acknowledge(Guid id, DateTimeOffset at, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ImportResultEntity>()
            .Where(r => r.Id == id && r.AcknowledgedAt == null)
            .ExecuteUpdateAsync(u => u.SetProperty(r => r.AcknowledgedAt, at), cancellationToken);
    }

    public async Task<IReadOnlyList<ImportAttemptRecord>> GetRecent(Guid userId, int take,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<ImportResultEntity>()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.StartedAt)
            .Take(take)
            .ToArrayAsync(cancellationToken);

        return rows.Select(Map).ToArray();
    }

    public async Task<ImportAttemptRecord?> GetLast(Guid userId, MixEnum mix,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var row = await database.Set<ImportResultEntity>()
            .Where(r => r.UserId == userId && r.MixId == mixId)
            .OrderByDescending(r => r.StartedAt)
            .FirstOrDefaultAsync(cancellationToken);

        return row == null ? null : Map(row);
    }

    public async Task<IReadOnlyList<(DateOnly Day, ImportOutcome Outcome, int Count)>> CountByDay(DateOnly since, CancellationToken cancellationToken = default)
    {
        var from = new DateTimeOffset(since, TimeOnly.MinValue, TimeSpan.Zero);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var counts = await database.Set<ImportResultEntity>()
            .Where(r => r.FinishedAt >= from && r.Outcome != null)
            .GroupBy(r => new { Day = EF.Functions.DateDiffDay(from, r.FinishedAt!.Value), r.Outcome })
            .Select(group => new { group.Key.Day, group.Key.Outcome, Count = group.Count() })
            .ToArrayAsync(cancellationToken);
        return counts.Select(each => (since.AddDays(each.Day), Enum.Parse<ImportOutcome>(each.Outcome!), each.Count)).ToArray();
    }

    private static ImportAttemptRecord Map(ImportResultEntity r)
    {
        return new ImportAttemptRecord(
            r.Id,
            MixIds.ToEnum(r.MixId),
            Enum.TryParse<ImportKind>(r.Kind, out var kind) ? kind : ImportKind.Standard,
            r.StartedAt,
            r.FinishedAt,
            Enum.TryParse<ImportOutcome>(r.Outcome, out var outcome) ? outcome : null,
            r.SessionId,
            r.ScoreCount);
    }
}
