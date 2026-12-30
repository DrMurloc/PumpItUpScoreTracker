using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFScoreJournalRepository : IScoreJournalRepository
{

    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFScoreJournalRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<JournalAppend> Append(ScoreJournalEntry entry, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(entry.Mix);
        var existing = await database.Set<ScoreEventJournalEntity>().FirstOrDefaultAsync(
            e => e.UserId == entry.UserId && e.MixId == mixId && e.ChartId == entry.ChartId &&
                 e.OccurredAt == entry.OccurredAt, cancellationToken);
        if (existing != null)
        {
            if (!IsSamePlay(existing, entry)) return JournalAppend.TimeHeldByAnotherPlay;

            existing.IsBest = true;
            existing.SessionId ??= entry.SessionId;
            await database.SaveChangesAsync(cancellationToken);
            return JournalAppend.Written;
        }

        await database.AddAsync(Entity(entry, mixId, true), cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        return JournalAppend.Written;
    }

    public async Task AppendObservations(IReadOnlyList<ScoreJournalEntry> entries,
        CancellationToken cancellationToken)
    {
        if (entries.Count == 0) return;

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var userId = entries[0].UserId;
        var chartIds = entries.Select(e => e.ChartId).Distinct().ToArray();
        var occurred = entries.Select(e => e.OccurredAt).Distinct().ToArray();
        var known = (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && chartIds.Contains(e.ChartId) &&
                            occurred.Contains(e.OccurredAt))
                .ToArrayAsync(cancellationToken))
            .ToDictionary(e => (e.MixId, e.ChartId, e.OccurredAt));

        foreach (var entry in entries.OrderByDescending(e => e.Judgements != null))
        {
            var mixId = MixIds.For(entry.Mix);
            var key = (mixId, entry.ChartId, entry.OccurredAt);
            if (known.TryGetValue(key, out var existing))
            {
                if (existing.Perfects == null && entry.Judgements != null
                    && existing.IsStageBroken == entry.IsStageBroken)
                {
                    SetJudgements(existing, entry.Judgements);
                    SetCause(existing, entry.Cause);
                }

                continue;
            }

            var entity = Entity(entry, mixId, false);
            known.Add(key, entity);
            await database.AddAsync(entity, cancellationToken);
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    private static bool IsSamePlay(ScoreEventJournalEntity existing, ScoreJournalEntry entry)
    {
        var score = entry.Score != null ? (int?)entry.Score.Value
            : entry.LegacyScore != null ? (int?)entry.LegacyScore.Value : null;
        return existing.Score == score
               && existing.IsBroken == entry.IsBroken
               && existing.IsStageBroken == entry.IsStageBroken;
    }

    private static void SetJudgements(ScoreEventJournalEntity entity, JudgementCounts? judgements)
    {
        entity.Perfects = judgements?.Perfects;
        entity.Greats = judgements?.Greats;
        entity.Goods = judgements?.Goods;
        entity.Bads = judgements?.Bads;
        entity.Misses = judgements?.Misses;
        entity.MaxCombo = judgements?.MaxCombo;
    }

    private static void SetCause(ScoreEventJournalEntity entity, StageBreakCause cause)
    {
        entity.IsNonLifebarBreak = cause.IsNonLifebarBreak;
        entity.IsWalkOff = cause.IsWalkOff;
        entity.PassPlate = cause.PassPlate?.GetName();
        entity.PassGrade = cause.PassGrade?.GetName();
    }

    private static ScoreEventJournalEntity Entity(ScoreJournalEntry entry, Guid mixId, bool isBest)
    {
        var entity = new ScoreEventJournalEntity
        {
            Id = Guid.NewGuid(),
            EventId = Guid.NewGuid(),
            OccurredAt = entry.OccurredAt,
            Source = entry.Source,
            MixId = mixId,
            UserId = entry.UserId,
            ChartId = entry.ChartId,
            Score = entry.Score != null ? (int?)entry.Score.Value
                : entry.LegacyScore != null ? (int?)entry.LegacyScore.Value : null,
            Plate = entry.Plate?.GetName(),
            LetterGrade = entry.LegacyGrade?.ToString(),
            IsBroken = entry.IsBroken,
            IsStageBroken = entry.IsStageBroken,
            IsBest = isBest && !entry.IsStageBroken,
            SessionId = entry.SessionId
        };
        SetJudgements(entity, entry.Judgements);
        SetCause(entity, entry.Cause);
        return entity;
    }

    public async Task<(int TotalGroups, IReadOnlyList<JournalSessionRows> Groups)> GetSessionGroups(
        Guid userId, int page, int pageSize, DateTimeOffset? before, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var ordered = (await FoldedSessions(database, userId, cancellationToken))
            .Where(s => before == null || s.End < before)
            .OrderByDescending(s => s.End)
            .ToArray();
        var pageSessions = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToArray();
        if (pageSessions.Length == 0) return (ordered.Length, Array.Empty<JournalSessionRows>());

        return (ordered.Length, await Load(database, userId, pageSessions, cancellationToken));
    }

    public async Task<JournalSessionRows?> GetSessionGroupContaining(Guid userId, Guid sessionId,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var session = (await FoldedSessions(database, userId, cancellationToken))
            .FirstOrDefault(s => s.SessionIds.Contains(sessionId));
        return session == null ? null : (await Load(database, userId, new[] { session }, cancellationToken))[0];
    }

    public async Task<JournalSessionRows?> GetLatestSessionGroup(Guid userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var session = (await FoldedSessions(database, userId, cancellationToken))
            .Where(s => s.Mix == mix)
            .MaxBy(s => s.End);
        return session == null ? null : (await Load(database, userId, new[] { session }, cancellationToken))[0];
    }

    private static async Task<IReadOnlyList<FoldedSession>> FoldedSessions(ChartAttemptDbContext database,
        Guid userId, CancellationToken cancellationToken)
    {
        var rows = database.Set<ScoreEventJournalEntity>().Where(e => e.UserId == userId);
        var sessionKeys = await rows.Where(e => e.SessionId != null)
            .GroupBy(e => e.SessionId)
            .Select(g => new
            {
                SessionId = g.Key, MixId = g.Max(e => e.MixId), Start = g.Min(e => e.OccurredAt),
                End = g.Max(e => e.OccurredAt)
            })
            .ToArrayAsync(cancellationToken);
        var dayKeys = await rows.Where(e => e.SessionId == null)
            .GroupBy(e => new { e.MixId, e.OccurredAt.Date })
            .Select(g => new
            {
                g.Key.MixId, Day = g.Key.Date, Start = g.Min(e => e.OccurredAt), End = g.Max(e => e.OccurredAt)
            })
            .ToArrayAsync(cancellationToken);
        var imported = await database.Set<ScoreSessionEntity>()
            .Where(s => s.UserId == userId)
            .Select(s => new { s.Id, s.StartedAt, s.LastActivityAt })
            .ToDictionaryAsync(s => s.Id, s => new ImportWindow(s.StartedAt, s.LastActivityAt), cancellationToken);

        return SessionFold.Fold(sessionKeys
            .Select(k => new StoredSessionKey(k.SessionId, null, MixIds.ToEnum(k.MixId), k.Start, k.End,
                imported.GetValueOrDefault(k.SessionId!.Value)))
            .Concat(dayKeys.Select(k => new StoredSessionKey(null, DateOnly.FromDateTime(k.Day),
                MixIds.ToEnum(k.MixId), k.Start, k.End))));
    }

    private static async Task<IReadOnlyList<JournalSessionRows>> Load(ChartAttemptDbContext database,
        Guid userId, IReadOnlyList<FoldedSession> sessions, CancellationToken cancellationToken)
    {
        var sessionIds = sessions.SelectMany(s => s.SessionIds).Select(id => (Guid?)id).ToArray();
        var days = sessions.SelectMany(s => s.Days).Distinct()
            .Select(d => d.ToDateTime(TimeOnly.MinValue))
            .ToArray();
        var rows = (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId &&
                            ((e.SessionId != null && sessionIds.Contains(e.SessionId)) ||
                             (e.SessionId == null && days.Contains(e.OccurredAt.Date))))
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();

        return sessions.Select(s => new JournalSessionRows(
                s.SessionId,
                s.SessionIds,
                s.Day,
                s.Mix,
                rows.Where(r => r.SessionId != null
                        ? s.SessionIds.Contains(r.SessionId.Value)
                        : r.Mix == s.Mix && s.Days.Contains(DateOnly.FromDateTime(r.OccurredAt.Date)))
                    .ToArray()))
            .ToArray();
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetChartHistories(Guid userId,
        IEnumerable<Guid> chartIds, CancellationToken cancellationToken)
    {
        var ids = chartIds.Distinct().ToArray();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && ids.Contains(e.ChartId))
                .OrderBy(e => e.OccurredAt)
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task<bool> HasPlayed(Guid userId, Guid chartId, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>()
            .AnyAsync(e => e.UserId == userId && e.ChartId == chartId, cancellationToken);
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetEveryPlay(Guid userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await EFStoredScoreReader.AsKept(database.Set<ScoreEventJournalEntity>()
                    .Where(e => e.UserId == userId && e.MixId == mixId))
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task<IReadOnlySet<Guid>> GetChartsPassedOnOtherMixes(Guid userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var inTheHistory = database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && e.MixId != mixId && e.IsBest && !e.IsBroken)
            .Select(e => e.ChartId);
        var onXx = database.Set<BestAttemptEntity>()
            .Where(b => b.UserId == userId && b.MixId == MixIds.XX && !b.IsBroken)
            .Select(b => b.ChartId);
        return (await inTheHistory.Union(onXx).ToArrayAsync(cancellationToken)).ToHashSet();
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetJournalPage(Guid userId, MixEnum mix,
        DateTimeOffset? beforeOccurredAt, Guid? beforeChartId, DateTimeOffset? since, int limit,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        var query = database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && e.MixId == mixId);

        if (since is not null) query = query.Where(e => e.OccurredAt >= since.Value);

        if (beforeOccurredAt is not null)
            query = beforeChartId is null
                ? query.Where(e => e.OccurredAt < beforeOccurredAt.Value)
                : query.Where(e => e.OccurredAt < beforeOccurredAt.Value
                                   || (e.OccurredAt == beforeOccurredAt.Value && e.ChartId < beforeChartId.Value));

        return (await query
                .OrderByDescending(e => e.OccurredAt)
                .ThenByDescending(e => e.ChartId)
                .Take(limit)
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetJudgedPlays(Guid userId, MixEnum mix, int limit,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && e.MixId == mixId && e.Perfects != null && !e.IsStageBroken)
                .OrderByDescending(e => e.OccurredAt)
                .ThenByDescending(e => e.ChartId)
                .Take(limit)
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task<ChartStageBreaksRead> GetChartStageBreaks(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var unplaced = await database.Set<ScoreEventJournalEntity>()
            .CountAsync(j => j.ChartId == chartId && j.MixId == mixId && j.IsStageBroken &&
                             j.Perfects == null, cancellationToken);
        var finishedFails = await database.Set<ScoreEventJournalEntity>()
            .CountAsync(j => j.ChartId == chartId && j.MixId == mixId && j.IsBroken &&
                             !j.IsStageBroken, cancellationToken);
        var rows = await database.Set<ScoreEventJournalEntity>()
            .Where(j => j.ChartId == chartId && j.MixId == mixId && j.IsStageBroken && j.Perfects != null)
            .Select(j => new
            {
                j.UserId, j.Perfects, j.Greats, j.Goods, j.Bads, j.Misses, j.IsNonLifebarBreak,
                j.IsWalkOff, j.PassPlate, j.PassGrade, j.OccurredAt
            })
            .ToArrayAsync(cancellationToken);
        return new ChartStageBreaksRead(rows
            .Select(r => new ChartStageBreakRow(r.UserId,
                new JudgementCounts(r.Perfects!.Value, r.Greats ?? 0, r.Goods ?? 0, r.Bads ?? 0,
                    r.Misses ?? 0),
                r.IsNonLifebarBreak, r.PassPlate, r.PassGrade, r.IsWalkOff, r.OccurredAt))
            .ToArray(), unplaced, finishedFails);
    }

    public async Task<IReadOnlyList<UserPhoenixScore>> GetLowestPassingPlays(MixEnum mix, Guid chartId,
        int limit, CancellationToken cancellationToken)
    {
        if (mix.UsesLegacyScoring()) return Array.Empty<UserPhoenixScore>();

        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await (from j in database.Set<ScoreEventJournalEntity>()
                join u in database.User on j.UserId equals u.Id
                where j.ChartId == chartId && j.MixId == mixId && !j.IsBroken && j.Score != null
                      && u.IsPublic
                group new { j.Score, j.OccurredAt } by new { j.UserId, u.Name }
                into g
                select new
                {
                    g.Key.UserId,
                    g.Key.Name,
                    Lowest = g.Min(x => x.Score!.Value),
                    FirstClear = g.Min(x => x.OccurredAt)
                })
            .OrderBy(r => r.Lowest)
            .ThenBy(r => r.FirstClear)
            .Take(limit)
            .ToArrayAsync(cancellationToken);

        return rows
            .Select(r => new UserPhoenixScore(r.UserId, chartId, r.Name, r.Lowest, null, false, true,
                r.FirstClear))
            .ToArray();
    }

    public async Task DeleteForUser(Guid userId, MixEnum? mix, CancellationToken cancellationToken)
    {
        var mixId = mix == null ? (Guid?)null : MixIds.For(mix.Value);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && (mixId == null || e.MixId == mixId))
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetChartPlayCounts(Guid userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && e.MixId == mixId)
            .GroupBy(e => e.ChartId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetSessionEntries(Guid userId, Guid sessionId,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && e.SessionId == sessionId)
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task DeleteSession(Guid userId, Guid sessionId, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && e.SessionId == sessionId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetUsersWithJudgedEntries(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.MixId == mixId && e.Perfects != null)
            .Select(e => e.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetUsersWithPlaysInWindow(MixEnum mix, DateTimeOffset from,
        DateTimeOffset to, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.MixId == mixId && e.Source == ScoreJournalEntry.OfficialImportSource
                                         && e.OccurredAt >= from && e.OccurredAt <= to)
            .Select(e => e.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetPlaysInWindow(Guid userId, MixEnum mix,
        DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && e.MixId == mixId
                                               && e.Source == ScoreJournalEntry.OfficialImportSource
                                               && e.OccurredAt >= from && e.OccurredAt <= to)
                .OrderBy(e => e.OccurredAt)
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetJudgedStageBreaks(Guid userId, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && e.MixId == mixId && e.Perfects != null && e.IsStageBroken)
                .ToArrayAsync(cancellationToken))
            .Select(Map)
            .ToArray();
    }

    public async Task SetStageBreakCauses(Guid userId, MixEnum mix,
        IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt, StageBreakCause Cause)> causes,
        CancellationToken cancellationToken)
    {
        if (causes.Count == 0) return;

        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && e.MixId == mixId && e.Perfects != null && e.IsStageBroken)
            .ToArrayAsync(cancellationToken);
        var byKey = rows.ToDictionary(r => (r.ChartId, r.OccurredAt));
        foreach (var (chartId, occurredAt, cause) in causes)
            if (byKey.TryGetValue((chartId, occurredAt), out var row))
                SetCause(row, cause);

        await database.SaveChangesAsync(cancellationToken);
    }

    internal static ScoreJournalEntry Map(ScoreEventJournalEntity e)
    {
        var mix = MixIds.ToEnum(e.MixId);
        var isLegacy = mix.UsesLegacyScoring();
        return new ScoreJournalEntry(e.OccurredAt, e.Source, e.UserId, e.ChartId,
            isLegacy ? null : e.Score,
            isLegacy ? null : PhoenixPlateHelperMethods.TryParse(e.Plate),
            e.IsBroken, mix, e.SessionId, JudgementsOf(e), e.IsBest,
            isLegacy && e.Score != null ? (XXScore?)e.Score.Value : null,
            Enum.TryParse<XXLetterGrade>(e.LetterGrade, out var grade) ? grade : null,
            e.IsStageBroken,
            new StageBreakCause(e.IsNonLifebarBreak, PhoenixPlateHelperMethods.TryParse(e.PassPlate),
                PhoenixLetterGradeHelperMethods.TryParse(e.PassGrade), e.IsWalkOff));
    }

    internal static JudgementCounts? JudgementsOf(ScoreEventJournalEntity e)
    {
        return e.Perfects == null
            ? null
            : new JudgementCounts(e.Perfects.Value, e.Greats!.Value, e.Goods!.Value, e.Bads!.Value, e.Misses!.Value,
                e.MaxCombo);
    }
}
