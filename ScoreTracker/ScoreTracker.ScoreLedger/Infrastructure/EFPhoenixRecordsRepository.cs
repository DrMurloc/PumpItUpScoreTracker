using System.Collections.Concurrent;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFPhoenixRecordsRepository : IPhoenixRecordRepository,
    IScoreReader,
    IRequestHandler<GetPlayerChartAggregatesQuery, IEnumerable<UserChartAggregate>>
{
    Task<IEnumerable<RecordedPhoenixScore>> IScoreReader.GetBestScores(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        return ((IScoreReader)this).GetBestScores(mix, userId, SeasonId.AllTime, cancellationToken);
    }

    Task<IEnumerable<RecordedPhoenixScore>> IScoreReader.GetBestScoresWithGhosts(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        return GetRecordedScores(mix, userId, cancellationToken);
    }

    private async Task<IReadOnlySet<Guid>> GhostCharts(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await _charts.GetChartsWithGhosts(mix, cancellationToken: cancellationToken))
            .Where(c => c.IsGhost)
            .Select(c => c.Id)
            .ToHashSet();
    }

    async Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> IScoreReader.GetScores(
        MixEnum mix, ChartType chartType, DifficultyLevel level, CancellationToken cancellationToken)
    {
        return await GetAllPlayerScores(mix, chartType, level, cancellationToken);
    }

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> IScoreReader.GetChartScores(
        MixEnum mix, Guid chartId, CancellationToken cancellationToken)
    {
        return GetRecordedScoresForChart(mix, chartId, cancellationToken);
    }

    public async Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetRecordedScoresForChart(
        MixEnum mix, Guid chartId, SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await Records(database, season)
                .Where(pr => pr.ChartId == chartId && pr.MixId == mixId)
                .ToArrayAsync(cancellationToken))
            .Select(pb => (pb.UserId,
                new RecordedPhoenixScore(pb.ChartId, pb.Score, PhoenixPlateHelperMethods.TryParse(pb.Plate),
                    pb.IsBroken, pb.RecordedDate, pb.Source, JudgementsOf(pb))));
    }

    public Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> GetRecordedScoresForChart(
        MixEnum mix, Guid chartId, CancellationToken cancellationToken = default)
    {
        return GetRecordedScoresForChart(mix, chartId, SeasonId.AllTime, cancellationToken);
    }

    Task<IEnumerable<RecordedPhoenixScore>> IScoreReader.GetScores(MixEnum mix, IEnumerable<Guid> userIds,
        ChartType chartType, DifficultyLevel minimumLevel, DifficultyLevel maximumLevel,
        CancellationToken cancellationToken)
    {
        return GetRecordedScores(mix, userIds, chartType, minimumLevel, maximumLevel, cancellationToken);
    }

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> IScoreReader.GetPgUsers(MixEnum mix, ChartType chartType,
        DifficultyLevel level, CancellationToken cancellationToken)
    {
        return GetPgUsers(mix, chartType, level, cancellationToken);
    }

    Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> IScoreReader.GetPlayerScores(
        MixEnum mix, IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel difficulty,
        CancellationToken cancellationToken)
    {
        return GetPlayerScores(mix, userIds, chartType, difficulty, cancellationToken);
    }

    Task<IEnumerable<UserPhoenixScore>> IScoreReader.GetPlayerScores(MixEnum mix, IEnumerable<Guid> userIds,
        IEnumerable<Guid> chartIds, CancellationToken cancellationToken)
    {
        return GetPlayerScores(mix, userIds, chartIds, cancellationToken);
    }

    Task<IEnumerable<UserPhoenixScore>> IScoreReader.GetPlayerScoresInLevelRange(MixEnum mix,
        IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel minimumLevel,
        DifficultyLevel maximumLevel, CancellationToken cancellationToken)
    {
        return GetPlayerScoresInLevelRange(mix, userIds, chartType, minimumLevel, maximumLevel,
            cancellationToken);
    }

    Task<IEnumerable<UserPhoenixScore>> IScoreReader.GetPhoenixScores(MixEnum mix, IEnumerable<Guid> userIds,
        Guid chartId,
        CancellationToken cancellationToken)
    {
        return GetPhoenixScores(mix, userIds, chartId, cancellationToken);
    }

    Task<IEnumerable<UserPhoenixScore>> IScoreReader.GetEveryonesScores(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken)
    {
        return GetRecordedUserScores(mix, chartId, cancellationToken);
    }

    Task<int> IScoreReader.GetClearCount(MixEnum mix, Guid userId, ChartType chartType, DifficultyLevel level,
        CancellationToken cancellationToken)
    {
        return GetClearCount(mix, userId, chartType, level, cancellationToken);
    }

    async Task<IEnumerable<ScoreJournalEntry>> IScoreReader.GetScoreHistory(MixEnum mix, Guid userId, Guid chartId,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && e.ChartId == chartId && e.MixId == mixId)
                .OrderBy(e => e.OccurredAt)
                .ToArrayAsync(cancellationToken))
            .Select(e => new ScoreJournalEntry(e.OccurredAt, e.Source, e.UserId, e.ChartId,
                e.Score, PhoenixPlateHelperMethods.TryParse(e.Plate), e.IsBroken, MixIds.ToEnum(e.MixId),
                Judgements: EFScoreJournalRepository.JudgementsOf(e), IsBest: e.IsBest,
                IsStageBroken: e.IsStageBroken));
    }

    async Task<IReadOnlyList<ScoreJournalEntry>> IScoreReader.GetRecentPlays(MixEnum mix, Guid userId,
        DateTimeOffset since, DateTimeOffset? until, int limit, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.UserId == userId && e.MixId == mixId && e.OccurredAt >= since &&
                            (until == null || e.OccurredAt <= until))
                .OrderByDescending(e => e.OccurredAt)
                .Take(limit)
                .ToArrayAsync(cancellationToken))
            .Select(e => new ScoreJournalEntry(e.OccurredAt, e.Source, e.UserId, e.ChartId,
                e.Score, PhoenixPlateHelperMethods.TryParse(e.Plate), e.IsBroken, MixIds.ToEnum(e.MixId),
                Judgements: EFScoreJournalRepository.JudgementsOf(e), IsBest: e.IsBest,
                IsStageBroken: e.IsStageBroken))
            .OrderBy(e => e.OccurredAt)
            .ToArray();
    }

    async Task<IReadOnlySet<Guid>> IScoreReader.GetActiveUserIds(MixEnum mix, DateTimeOffset since,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<PhoenixRecordEntity>()
                .Where(pba => pba.MixId == mixId && pba.RecordedDate >= since)
                .Select(pba => pba.UserId)
                .Distinct()
                .ToArrayAsync(cancellationToken))
            .ToHashSet();
    }

    async Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> IScoreReader.GetVerifiedBests(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, SeasonId season, CancellationToken cancellationToken)
    {
        if (userIds.Count == 0) return Array.Empty<(Guid, RecordedPhoenixScore)>();

        var ghosts = await GhostCharts(mix, cancellationToken);
        return (await ReadVerified(mix, userIds, season, verified => verified.Select(pba => new
            {
                pba.UserId, pba.ChartId, pba.Score, pba.Plate, pba.IsBroken, pba.RecordedDate, pba.Source
            }), cancellationToken))
            .Where(pba => !ghosts.Contains(pba.ChartId))
            .Select(pba => (pba.UserId, new RecordedPhoenixScore(pba.ChartId, pba.Score,
                PhoenixPlateHelperMethods.TryParse(pba.Plate), pba.IsBroken, pba.RecordedDate, pba.Source)))
            .ToArray();
    }

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> IScoreReader.GetVerifiedBests(MixEnum mix,
        IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        return ((IScoreReader)this).GetVerifiedBests(mix, userIds, SeasonId.AllTime, cancellationToken);
    }

    async Task<IReadOnlyList<(Guid UserId, DateTimeOffset LastRecordedAt)>> IScoreReader.GetVerifiedRecordActivity(
        MixEnum mix, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        return (await ReadVerified(mix, userIds, SeasonId.AllTime, verified => verified
                .GroupBy(pba => pba.UserId)
                .Select(g => new { UserId = g.Key, Last = g.Max(pba => pba.RecordedDate) }), cancellationToken))
            .Select(x => (x.UserId, x.Last))
            .ToArray();
    }

    private async Task<IReadOnlyList<T>> ReadVerified<T>(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        SeasonId season, Func<IQueryable<PhoenixRecordEntity>, IQueryable<T>> read,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        var rows = new List<T>();
        foreach (var userId in userIds)
            rows.AddRange(await SmallPieces.ThenRest(async () =>
            {
                await using var database = await _factory.CreateDbContextAsync(cancellationToken);
                return await read(Records(database, season)
                        .Where(pba => pba.MixId == mixId
                                      && pba.UserId == userId
                                      && !pba.IsBroken
                                      && pba.Score != null
                                      && (pba.Source == null || pba.Source == ScoreJournalEntry.OfficialImportSource)))
                    .ToArrayAsync(cancellationToken);
            }, cancellationToken));
        return rows;
    }

    Task<IEnumerable<ChartScoreAggregate>> IScoreReader.GetChartScoreAggregates(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return GetAllChartScoreAggregates(mix, cancellationToken);
    }

    async Task<IEnumerable<ChartScoreAggregate>> IScoreReader.GetChartScoreAggregates(MixEnum mix,
        IReadOnlyCollection<Guid> chartIds, CancellationToken cancellationToken)
    {
        if (chartIds.Count == 0) return Array.Empty<ChartScoreAggregate>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await Aggregates(Records(database, SeasonId.AllTime).Where(pba => chartIds.Contains(pba.ChartId)),
            mix, cancellationToken);
    }

    async Task<int> IScoreReader.GetPlayDayCount(MixEnum mix, Guid userId, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>()
            .Where(e => e.UserId == userId && e.MixId == mixId)
            .Select(e => e.OccurredAt.Date)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    async Task<IReadOnlyDictionary<Guid, int>> IScoreReader.GetJournaledChartCounts(MixEnum mix,
        IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        var ids = userIds.Distinct().ToArray();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var counts = new Dictionary<Guid, int>();
        foreach (var chunk in ids.Chunk(1000))
        {
            var rows = await database.Set<ScoreEventJournalEntity>()
                .Where(e => e.MixId == mixId && chunk.Contains(e.UserId))
                .GroupBy(e => e.UserId)
                .Select(g => new { UserId = g.Key, Count = g.Select(e => e.ChartId).Distinct().Count() })
                .ToArrayAsync(cancellationToken);
            foreach (var row in rows) counts[row.UserId] = row.Count;
        }

        return counts;
    }

    Task<IEnumerable<BestXXChartAttempt>> IScoreReader.GetBestXXAttempts(Guid userId,
        CancellationToken cancellationToken)
    {
        return _xxAttempts.GetBestAttempts(userId, MixEnum.XX, cancellationToken);
    }

    Task<IEnumerable<BestXXChartAttempt>> IScoreReader.GetBestXXAttempts(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        return _xxAttempts.GetBestAttempts(userId, mix, cancellationToken);
    }

    Task<IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, XXChartAttempt>>> IScoreReader.GetLegacyBests(
        IReadOnlyCollection<MixEnum> mixes, Guid userId, CancellationToken cancellationToken)
    {
        return _xxAttempts.GetBests(userId, mixes, cancellationToken);
    }

    async Task<IEnumerable<UserLegacyScore>> IScoreReader.GetPlayerLegacyScores(MixEnum mix,
        IEnumerable<Guid> userIds, IEnumerable<Guid> chartIds, CancellationToken cancellationToken)
    {
        var ids = userIds as Guid[] ?? userIds.ToArray();
        var charts = chartIds as Guid[] ?? chartIds.ToArray();
        if (ids.Length == 0 || charts.Length == 0) return Array.Empty<UserLegacyScore>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        var rows = await (from b in database.Set<BestAttemptEntity>()
            where b.MixId == mixId && ids.Contains(b.UserId) && charts.Contains(b.ChartId)
            join u in database.User on b.UserId equals u.Id
            select new { b.UserId, b.ChartId, u.Name, u.IsPublic, b.LetterGrade, b.Score, b.IsBroken, b.RecordedDate })
            .ToArrayAsync(cancellationToken);

        return rows
            .Where(r => Enum.TryParse<XXLetterGrade>(r.LetterGrade, out _))
            .Select(r => new UserLegacyScore(r.UserId, r.ChartId,
                r.IsPublic ? Name.From(r.Name) : Name.From("Anonymous"),
                Enum.Parse<XXLetterGrade>(r.LetterGrade), r.Score, r.IsBroken, r.IsPublic,
                r.RecordedDate))
            .ToArray();
    }

    async Task<IReadOnlyDictionary<Guid, LegacyScoreTotals>> IScoreReader.GetLegacyTotals(MixEnum mix,
        IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds as Guid[] ?? userIds.ToArray();
        if (ids.Length == 0) return new Dictionary<Guid, LegacyScoreTotals>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        return (await Totals(database.Set<BestAttemptEntity>()
                .Where(b => b.MixId == mixId && ids.Contains(b.UserId)), cancellationToken))
            .ToDictionary(t => t.UserId);
    }

    async Task<IReadOnlyList<LegacyScoreTotals>> IScoreReader.GetEveryonesLegacyTotals(MixEnum mix,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        return await Totals(database.Set<BestAttemptEntity>().Where(b => b.MixId == mixId), cancellationToken);
    }

    async Task<IEnumerable<ChartScoreAggregate>> IScoreReader.GetLegacyPlayerCounts(MixEnum mix,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        return await database.Set<BestAttemptEntity>()
            .Where(b => b.MixId == mixId)
            .GroupBy(b => b.ChartId)
            .Select(g => new ChartScoreAggregate(g.Key, g.Count(), 0, 0))
            .ToArrayAsync(cancellationToken);
    }

    private static async Task<LegacyScoreTotals[]> Totals(IQueryable<BestAttemptEntity> attempts,
        CancellationToken cancellationToken)
    {
        var rows = await attempts
            .GroupBy(b => b.UserId)
            .Select(g => new
            {
                UserId = g.Key,
                NetScore = g.Sum(b => (long?)b.Score) ?? 0L,
                Scored = g.Count(b => b.Score != null),
                Recorded = g.Count(),
                Passed = g.Count(b => !b.IsBroken),
                TripleS = g.Count(b => b.LetterGrade == "SSS" && !b.IsBroken),
                DoubleS = g.Count(b => b.LetterGrade == "SS" && !b.IsBroken),
                SingleS = g.Count(b => b.LetterGrade == "S" && !b.IsBroken),
                A = g.Count(b => b.LetterGrade == "A" && !b.IsBroken)
            })
            .ToArrayAsync(cancellationToken);

        return rows.Select(r => new LegacyScoreTotals(r.UserId, r.NetScore, r.Scored, r.Recorded, r.Passed,
            r.TripleS, r.DoubleS, r.SingleS, r.A)).ToArray();
    }

    async Task<IEnumerable<RecordedPhoenixScore>> IScoreReader.GetBestScores(MixEnum mix, Guid userId,
        SeasonId season, CancellationToken cancellationToken)
    {
        var ghosts = await GhostCharts(mix, cancellationToken);
        return (await GetRecordedScores(mix, userId, season, cancellationToken))
            .Where(s => !ghosts.Contains(s.ChartId));
    }

    async Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> IScoreReader.GetScores(MixEnum mix,
        ChartType chartType, DifficultyLevel level, SeasonId season, CancellationToken cancellationToken)
    {
        return await GetAllPlayerScores(mix, chartType, level, season, cancellationToken);
    }

    Task<IEnumerable<(Guid UserId, RecordedPhoenixScore Record)>> IScoreReader.GetChartScores(MixEnum mix,
        Guid chartId, SeasonId season, CancellationToken cancellationToken)
    {
        return GetRecordedScoresForChart(mix, chartId, season, cancellationToken);
    }

    Task<IEnumerable<RecordedPhoenixScore>> IScoreReader.GetScores(MixEnum mix, IEnumerable<Guid> userIds,
        ChartType chartType, DifficultyLevel minimumLevel, DifficultyLevel maximumLevel, SeasonId season,
        CancellationToken cancellationToken)
    {
        return GetRecordedScores(mix, userIds, chartType, minimumLevel, maximumLevel, season, cancellationToken);
    }

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> IScoreReader.GetPgUsers(MixEnum mix, ChartType chartType,
        DifficultyLevel level, SeasonId season, CancellationToken cancellationToken)
    {
        return GetPgUsers(mix, chartType, level, season, cancellationToken);
    }

    Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> IScoreReader.GetPlayerScores(MixEnum mix,
        IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel difficulty, SeasonId season,
        CancellationToken cancellationToken)
    {
        return GetPlayerScores(mix, userIds, chartType, difficulty, season, cancellationToken);
    }

    Task<IEnumerable<(Guid UserId, Guid ChartId)>> IScoreReader.GetBrokenBests(MixEnum mix,
        IEnumerable<Guid> userIds, IEnumerable<Guid> chartIds, SeasonId season, CancellationToken cancellationToken)
    {
        return GetBrokenBests(mix, userIds, chartIds, season, cancellationToken);
    }

    Task<IEnumerable<UserPhoenixScore>> IScoreReader.GetPhoenixScores(MixEnum mix, IEnumerable<Guid> userIds,
        Guid chartId, SeasonId season, CancellationToken cancellationToken)
    {
        return GetPhoenixScores(mix, userIds, chartId, season, cancellationToken);
    }

    Task<int> IScoreReader.GetClearCount(MixEnum mix, Guid userId, ChartType chartType, DifficultyLevel level,
        SeasonId season, CancellationToken cancellationToken)
    {
        return GetClearCount(mix, userId, chartType, level, season, cancellationToken);
    }

    Task<IEnumerable<ChartScoreAggregate>> IScoreReader.GetChartScoreAggregates(MixEnum mix, SeasonId season,
        CancellationToken cancellationToken)
    {
        return GetAllChartScoreAggregates(mix, season, cancellationToken);
    }

    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly PeerScoreStore _peers;
    private readonly IChartRepository _charts;
    private readonly IXXChartAttemptRepository _xxAttempts;
    private readonly IMediator _mediator;
    private readonly IPlayerStatsReader _playerStats;

    internal static string ScoreCache(Guid userId, MixEnum mix, SeasonId season)
    {
        return CacheKeys.Viewer(nameof(EFPhoenixRecordsRepository), mix, season, userId);
    }

    private static IQueryable<PhoenixRecordEntity> Records(ChartAttemptDbContext database, SeasonId season)
    {
        if (season.IsAllTime) return database.Set<PhoenixRecordEntity>();
        var value = season.Value;
        return database.Set<PhoenixRecordEntity>().IgnoreQueryFilters([QueryFilters.AllTime])
            .Where(p => p.SeasonId == value);
    }

    public EFPhoenixRecordsRepository(IDbContextFactory<ChartAttemptDbContext> factory,
        IMemoryCache cache,
        IChartRepository charts,
        IXXChartAttemptRepository xxAttempts,
        IMediator mediator,
        IPlayerStatsReader playerStats,
        PeerScoreStore peers)
    {
        _cache = cache;
        _factory = factory;
        _charts = charts;
        _xxAttempts = xxAttempts;
        _mediator = mediator;
        _playerStats = playerStats;
        _peers = peers;
    }

    internal static JudgementCounts? JudgementsOf(PhoenixRecordEntity pba)
    {
        return pba.Perfects == null
            ? null
            : new JudgementCounts(pba.Perfects.Value, pba.Greats!.Value, pba.Goods!.Value, pba.Bads!.Value,
                pba.Misses!.Value, pba.MaxCombo);
    }

    private static void SetJudgements(PhoenixRecordEntity entity, JudgementCounts? judgements)
    {
        entity.Perfects = judgements?.Perfects;
        entity.Greats = judgements?.Greats;
        entity.Goods = judgements?.Goods;
        entity.Bads = judgements?.Bads;
        entity.Misses = judgements?.Misses;
        entity.MaxCombo = judgements?.MaxCombo;
    }

    public async Task UpdateBestAttempt(MixEnum mix, Guid userId, RecordedPhoenixScore score,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var existing =
            await Records(database, season).FirstOrDefaultAsync(
                pba => pba.UserId == userId && pba.ChartId == score.ChartId && pba.MixId == mixId,
                cancellationToken);
        if (existing == null)
        {
            var entity = new PhoenixRecordEntity
            {
                ChartId = score.ChartId,
                UserId = userId,
                Id = new Guid(),
                MixId = mixId,
                SeasonId = season.Value,
                IsBroken = score.IsBroken,
                Score = score.Score,
                LetterGrade = score.Score?.LetterGradeFor(mix).GetName(),
                Plate = score.Plate?.GetName(),
                RecordedDate = score.RecordedDate,
                Source = score.Source
            };
            SetJudgements(entity, score.Judgements);
            await database.AddAsync(entity, cancellationToken);
        }
        else
        {
            existing.Score = score.Score;
            existing.LetterGrade = score.Score?.LetterGradeFor(mix).GetName();
            existing.Plate = score.Plate?.GetName();
            existing.IsBroken = score.IsBroken;
            existing.RecordedDate = score.RecordedDate;
            existing.Source = score.Source;
            SetJudgements(existing, score.Judgements);
        }

        await database.SaveChangesAsync(cancellationToken);
        var cache = await GetCachedScores(mix, userId, season, cancellationToken);
        cache[score.ChartId] = score;
        _cache.Set(ScoreCache(userId, mix, season), cache, ScoreCacheExpiry(season));
        if (season.IsAllTime) _peers.Evict(userId, mix);
    }

    public Task UpdateBestAttempt(MixEnum mix, Guid userId, RecordedPhoenixScore score,
        CancellationToken cancellationToken = default)
    {
        return UpdateBestAttempt(mix, userId, score, SeasonId.AllTime, cancellationToken);
    }

    private static DateTimeOffset ScoreCacheExpiry(SeasonId season)
    {
        return DateTimeOffset.Now + (season.IsAllTime ? TimeSpan.FromMinutes(60) : TimeSpan.FromMinutes(5));
    }

    private async Task<ConcurrentDictionary<Guid, RecordedPhoenixScore>> GetCachedScores(MixEnum mix, Guid userId,
        SeasonId season, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(ScoreCache(userId, mix, season), async o =>
        {
            o.AbsoluteExpiration = ScoreCacheExpiry(season);
            var mixId = MixIds.For(mix);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await Records(database, season)
                .Where(pba => pba.UserId == userId && pba.MixId == mixId)
                .Select(pba => new RecordedPhoenixScore(pba.ChartId, pba.Score,
                    PhoenixPlateHelperMethods.TryParse(pba.Plate), pba.IsBroken, pba.RecordedDate, pba.Source,
                    JudgementsOf(pba)))
                .ToArrayAsync(cancellationToken);

            return new ConcurrentDictionary<Guid, RecordedPhoenixScore>(
                rows.Select(r => new KeyValuePair<Guid, RecordedPhoenixScore>(r.ChartId, r)));
        });
    }

    public async Task<IEnumerable<RecordedPhoenixScore>> GetRecordedScores(MixEnum mix, Guid userId,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        return (await GetCachedScores(mix, userId, season, cancellationToken)).Values;
    }

    public Task<IEnumerable<RecordedPhoenixScore>> GetRecordedScores(MixEnum mix, Guid userId,
        CancellationToken cancellationToken = default)
    {
        return GetRecordedScores(mix, userId, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetPgUsers(MixEnum mix, ChartType chartType,
        DifficultyLevel level,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        var intLevel = (int)level;
        var chartTypeString = chartType.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await (from cm in database.ChartMix
                join c in database.Chart on cm.ChartId equals c.Id
                join pba in Records(database, season) on c.Id equals pba.ChartId
                where cm.MixId == mixId && pba.MixId == mixId && cm.Level == intLevel && c.Type == chartTypeString &&
                      !cm.IsGhost && pba.Score == 1000000
                select pba).ToArrayAsync(cancellationToken))
            .Select(pb =>
                (pb.UserId, pb.ChartId));
    }

    public Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetPgUsers(MixEnum mix, ChartType chartType,
        DifficultyLevel level,
        CancellationToken cancellationToken = default)
    {
        return GetPgUsers(mix, chartType, level, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<RecordedPhoenixScore>> GetRecordedScores(MixEnum mix, IEnumerable<Guid> userIds,
        ChartType chartType, DifficultyLevel minimumLevel, DifficultyLevel maximumLevel,
        SeasonId season, CancellationToken cancellationToken)
    {
        var userIdArray = userIds.ToArray();
        var mixId = MixIds.For(mix);
        var intMin = (int)minimumLevel;
        var intMax = (int)maximumLevel;
        var chartTypeString = chartType.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await (from cm in database.ChartMix
                join c in database.Chart on cm.ChartId equals c.Id
                join pba in Records(database, season) on c.Id equals pba.ChartId
                where userIdArray.Contains(pba.UserId)
                      && cm.MixId == mixId && pba.MixId == mixId && cm.Level >= intMin && cm.Level <= intMax &&
                      c.Type == chartTypeString && !cm.IsGhost
                select pba).ToArrayAsync(cancellationToken))
            .Select(pb =>
                new RecordedPhoenixScore(pb.ChartId, pb.Score, PhoenixPlateHelperMethods.TryParse(pb.Plate),
                    pb.IsBroken, pb.RecordedDate, Judgements: JudgementsOf(pb)));
    }

    public Task<IEnumerable<RecordedPhoenixScore>> GetRecordedScores(MixEnum mix, IEnumerable<Guid> userIds,
        ChartType chartType, DifficultyLevel minimumLevel, DifficultyLevel maximumLevel,
        CancellationToken cancellationToken)
    {
        return GetRecordedScores(mix, userIds, chartType, minimumLevel, maximumLevel, SeasonId.AllTime, cancellationToken);
    }

    public async Task<RecordedPhoenixScore?> GetRecordedScore(MixEnum mix, Guid userId, Guid chartId,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        return (await GetCachedScores(mix, userId, season, cancellationToken)).TryGetValue(chartId, out var r) ? r : null;
    }

    public Task<RecordedPhoenixScore?> GetRecordedScore(MixEnum mix, Guid userId, Guid chartId,
        CancellationToken cancellationToken = default)
    {
        return GetRecordedScore(mix, userId, chartId, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<UserPhoenixScore>> GetRecordedUserScores(MixEnum mix, Guid chartId,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await (from pba in Records(database, season)
                join u in database.User on pba.UserId equals u.Id
                where pba.ChartId == chartId && pba.MixId == mixId && pba.Score != null
                select new UserPhoenixScore(pba.UserId, pba.ChartId, u.IsPublic ? u.Name : "Anonymous",
                    pba.Score!.Value,
                    PhoenixPlateHelperMethods.TryParse(pba.Plate), pba.IsBroken, u.IsPublic, pba.RecordedDate))
            .ToArrayAsync(cancellationToken);
    }

    public Task<IEnumerable<UserPhoenixScore>> GetRecordedUserScores(MixEnum mix, Guid chartId,
        CancellationToken cancellationToken = default)
    {
        return GetRecordedUserScores(mix, chartId, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<ChartScoreAggregate>> GetAllChartScoreAggregates(MixEnum mix,
        SeasonId season, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await Aggregates(Records(database, season), mix, cancellationToken);
    }

    private async Task<ChartScoreAggregate[]> Aggregates(IQueryable<PhoenixRecordEntity> records, MixEnum mix,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        var perfectGame = PhoenixPlate.PerfectGame.GetName();
        var ghosts = await GhostCharts(mix, cancellationToken);
        return (await (from pba in records
            where pba.Score != null && pba.MixId == mixId
            group pba by pba.ChartId
            into g
            select new ChartScoreAggregate(g.Key, g.Count(), g.Count(p => !p.IsBroken),
                g.Count(p => !p.IsBroken && p.Plate == perfectGame)))
            .ToArrayAsync(cancellationToken))
            .Where(a => !ghosts.Contains(a.ChartId))
            .ToArray();
    }

    public Task<IEnumerable<ChartScoreAggregate>> GetAllChartScoreAggregates(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return GetAllChartScoreAggregates(mix, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<UserPhoenixScore>> GetPlayerScores(MixEnum mix, IEnumerable<Guid> userIds,
        IEnumerable<Guid> chartIds, CancellationToken cancellationToken = default)
    {
        return await _peers.OnCharts(mix, userIds.Distinct().ToArray(), chartIds.Distinct().ToArray(),
            cancellationToken);
    }

    public async Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetBrokenBests(MixEnum mix,
        IEnumerable<Guid> userIds, IEnumerable<Guid> chartIds, SeasonId season, CancellationToken cancellationToken = default)
    {
        var userIdArray = userIds.Distinct().ToArray();
        var chartIdArray = chartIds.Distinct().ToArray();
        if (userIdArray.Length == 0 || chartIdArray.Length == 0) return Array.Empty<(Guid, Guid)>();
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await Records(database, season)
                .Where(pba => chartIdArray.Contains(pba.ChartId) && pba.MixId == mixId && pba.IsBroken &&
                              userIdArray.Contains(pba.UserId))
                .Select(pba => new { pba.UserId, pba.ChartId })
                .ToArrayAsync(cancellationToken))
            .Select(r => (r.UserId, r.ChartId))
            .ToArray();
    }

    public Task<IEnumerable<(Guid UserId, Guid ChartId)>> GetBrokenBests(MixEnum mix,
        IEnumerable<Guid> userIds, IEnumerable<Guid> chartIds, CancellationToken cancellationToken = default)
    {
        return GetBrokenBests(mix, userIds, chartIds, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<UserPhoenixScore>> GetPlayerScoresInLevelRange(MixEnum mix,
        IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel minimumLevel,
        DifficultyLevel maximumLevel, CancellationToken cancellationToken = default)
    {
        return await _peers.InLevelRange(mix, userIds.Distinct().ToArray(), chartType, minimumLevel,
            maximumLevel, cancellationToken);
    }

    public async Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> GetPlayerScores(
        MixEnum mix, IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel difficulty,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var userIdArray = userIds.ToArray();
        var mixId = MixIds.For(mix);
        var intLevel = (int)difficulty;
        var chartTypeString = chartType.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await (from cm in database.ChartMix
                join c in database.Chart on cm.ChartId equals c.Id
                join pba in Records(database, season) on c.Id equals pba.ChartId
                where
                    userIdArray.Contains(pba.UserId) && !pba.IsBroken &&
                    cm.MixId == mixId && pba.MixId == mixId && cm.Level == intLevel && c.Type == chartTypeString &&
                    !cm.IsGhost
                select pba).ToArrayAsync(cancellationToken))
            .Select(pb => (pb.UserId,
                new RecordedPhoenixScore(pb.ChartId, pb.Score, PhoenixPlateHelperMethods.TryParse(pb.Plate),
                    pb.IsBroken, pb.RecordedDate, Judgements: JudgementsOf(pb))));
    }

    public Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> GetPlayerScores(
        MixEnum mix, IEnumerable<Guid> userIds, ChartType chartType, DifficultyLevel difficulty,
        CancellationToken cancellationToken = default)
    {
        return GetPlayerScores(mix, userIds, chartType, difficulty, SeasonId.AllTime, cancellationToken);
    }


    public async Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> GetAllPlayerScores(MixEnum mix,
        ChartType chartType,
        DifficultyLevel difficulty, SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        var intLevel = (int)difficulty;
        var chartTypeString = chartType.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await (from cm in database.ChartMix
                join c in database.Chart on cm.ChartId equals c.Id
                join pba in Records(database, season) on c.Id equals pba.ChartId
                where cm.MixId == mixId && pba.MixId == mixId && cm.Level == intLevel && c.Type == chartTypeString &&
                      !cm.IsGhost
                select pba).ToArrayAsync(cancellationToken))
            .Select(pb => (pb.UserId,
                new RecordedPhoenixScore(pb.ChartId, pb.Score, PhoenixPlateHelperMethods.TryParse(pb.Plate),
                    pb.IsBroken, pb.RecordedDate, Judgements: JudgementsOf(pb))));
    }

    public Task<IEnumerable<(Guid userId, RecordedPhoenixScore record)>> GetAllPlayerScores(MixEnum mix,
        ChartType chartType,
        DifficultyLevel difficulty, CancellationToken cancellationToken = default)
    {
        return GetAllPlayerScores(mix, chartType, difficulty, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<ChartScoreAggregate>> GetMeaningfulScoresCount(MixEnum mix, ChartType chartType,
        DifficultyLevel difficulty,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        var intLevel = (int)difficulty;
        var chartTypeString = chartType.ToString();
        var cohort = (await _playerStats.GetPlayersByCompetitiveRange(mix, chartType, intLevel, .5, cancellationToken))
            .ToHashSet();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await (from cm in database.ChartMix
                join c in database.Chart on cm.ChartId equals c.Id
                join pr in Records(database, season) on cm.ChartId equals pr.ChartId
                where cm.MixId == mixId && pr.MixId == mixId && cm.Level == intLevel && c.Type == chartTypeString
                      && !cm.IsGhost && cohort.Contains(pr.UserId)
                select pr).ToArrayAsync(cancellationToken))
            .GroupBy(c => c.ChartId).Select(g => new ChartScoreAggregate(g.Key, g.Count()));
    }

    public Task<IEnumerable<ChartScoreAggregate>> GetMeaningfulScoresCount(MixEnum mix, ChartType chartType,
        DifficultyLevel difficulty,
        CancellationToken cancellationToken = default)
    {
        return GetMeaningfulScoresCount(mix, chartType, difficulty, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<UserPhoenixScore>> GetPhoenixScores(MixEnum mix, IEnumerable<Guid> userIds,
        Guid chartId,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var userIdArray = userIds.Distinct().ToArray();
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await (from pba in Records(database, season)
                join u in database.User on pba.UserId equals u.Id
                where pba.ChartId == chartId && pba.MixId == mixId && pba.Score != null &&
                      userIdArray.Contains(pba.UserId)
                select new UserPhoenixScore(pba.UserId, pba.ChartId, u.IsPublic ? u.Name : "Anonymous",
                    pba.Score!.Value,
                    PhoenixPlateHelperMethods.TryParse(pba.Plate), pba.IsBroken, u.IsPublic, pba.RecordedDate))
            .ToArrayAsync(cancellationToken);
    }

    public Task<IEnumerable<UserPhoenixScore>> GetPhoenixScores(MixEnum mix, IEnumerable<Guid> userIds,
        Guid chartId,
        CancellationToken cancellationToken = default)
    {
        return GetPhoenixScores(mix, userIds, chartId, SeasonId.AllTime, cancellationToken);
    }

    public async Task<int> GetClearCount(MixEnum mix, Guid userId, ChartType chartType, DifficultyLevel level,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var chartIds = (await _charts.GetCharts(mix, level, chartType, null, cancellationToken))
            .Select(c => c.Id).Distinct().ToHashSet();
        return (await GetCachedScores(mix, userId, season, cancellationToken)).Count(c =>
            chartIds.Contains(c.Key) && !c.Value.IsBroken);
    }

    public Task<int> GetClearCount(MixEnum mix, Guid userId, ChartType chartType, DifficultyLevel level,
        CancellationToken cancellationToken = default)
    {
        return GetClearCount(mix, userId, chartType, level, SeasonId.AllTime, cancellationToken);
    }

    public async Task<IEnumerable<UserChartAggregate>> Handle(GetPlayerChartAggregatesQuery request,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var playerQuery = from u in database.User select u;
        if (request.CommunityName != null)
        {
            var memberIds = (await _mediator.Send(
                    new GetCommunityMembersQuery(request.CommunityName.Value), cancellationToken))
                .ToArray();
            playerQuery = playerQuery.Where(u => memberIds.Contains(u.Id));
        }
        else
        {
            playerQuery = playerQuery.Where(p => p.IsPublic);
        }

        var chartQuery = from c in database.Chart select c;
        if (request.MaxLevel != null)
        {
            var levelInt = request.MaxLevel.Value;
            chartQuery = chartQuery.Where(c => c.Level <= levelInt);
        }

        if (request.MinLevel != null)
        {
            var levelInt = request.MinLevel.Value;
            chartQuery = chartQuery.Where(c => c.Level >= levelInt);
        }

        if (request.ChartType != null)
        {
            var typeString = request.ChartType.Value.ToString();
            chartQuery = chartQuery.Where(c => c.Type == typeString);
        }

        if (request.ChartMix != null)
        {
            var mixId = MixIds.For(request.ChartMix.Value);
            chartQuery = chartQuery.Where(c => c.OriginalMixId == mixId);
        }

        var recordMixId = MixIds.For(request.Mix);
        return await (from p in playerQuery
            join pr in database.Set<PhoenixRecordEntity>() on p.Id equals pr.UserId
            join c in chartQuery on pr.ChartId equals c.Id
            join prs in database.Set<PhoenixRecordStatsEntity>() on new { pr.ChartId, pr.UserId, pr.MixId } equals new
                { prs.ChartId, prs.UserId, prs.MixId }
            where pr.MixId == recordMixId
            group new { pr, prs } by pr.UserId
            into g
            select new UserChartAggregate(g.Key, g.Count(e => !e.pr.IsBroken), g.Count(),
                (int)g.Average(e => e.pr.Score ?? 0),
                g.Sum(e => e.prs.Pumbility), g.Sum(e => e.prs.PumbilityPlus))).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MixScoreCount>> GetMixesWithScores(Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var phoenix = await database.Set<PhoenixRecordEntity>()
            .Where(p => p.UserId == userId)
            .GroupBy(p => p.MixId)
            .Select(g => new { MixId = g.Key, Count = g.Count() })
            .ToArrayAsync(cancellationToken);
        var legacy = await database.Set<BestAttemptEntity>()
            .Where(b => b.UserId == userId)
            .GroupBy(b => b.MixId)
            .Select(g => new { MixId = g.Key, Count = g.Count() })
            .ToArrayAsync(cancellationToken);
        var counts = phoenix.Concat(legacy)
            .GroupBy(x => x.MixId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Count));

        var mixes = await database.Set<MixEntity>()
            .OrderBy(m => m.SortOrder)
            .Select(m => new { m.Id, m.IsPrimary })
            .ToArrayAsync(cancellationToken);
        return mixes
            .Where(m => MixIds.IsKnown(m.Id))
            .Select(m => new MixScoreCount(MixIds.ToEnum(m.Id), counts.GetValueOrDefault(m.Id), m.IsPrimary))
            .ToArray();
    }

    public async Task<RecordDates?> GetRecordDates(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<PhoenixRecordEntity>()
            .Where(p => p.UserId == userId)
            .Select(p => p.RecordedDate)
            .Concat(database.Set<BestAttemptEntity>().Where(b => b.UserId == userId).Select(b => b.RecordedDate))
            .GroupBy(_ => 1)
            .Select(dates => new RecordDates(dates.Min(), dates.Max()))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task DeleteRecord(MixEnum mix, Guid userId, Guid chartId,
        SeasonId season, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await Records(database, season)
            .Where(p => p.UserId == userId && p.ChartId == chartId && p.MixId == mixId)
            .ExecuteDeleteAsync(cancellationToken);
        if (season.IsAllTime)
            await database.Set<PhoenixRecordStatsEntity>()
                .Where(p => p.UserId == userId && p.ChartId == chartId && p.MixId == mixId)
                .ExecuteDeleteAsync(cancellationToken);
        _cache.Remove(ScoreCache(userId, mix, season));
        if (season.IsAllTime) _peers.Evict(userId, mix);
    }

    public Task DeleteRecord(MixEnum mix, Guid userId, Guid chartId,
        CancellationToken cancellationToken = default)
    {
        return DeleteRecord(mix, userId, chartId, SeasonId.AllTime, cancellationToken);
    }

    public async Task<int> CountBrokenRecords(MixEnum mix, Guid userId,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
            .CountAsync(p => p.UserId == userId && p.MixId == mixId && p.IsBroken
                             && p.Source == ScoreJournalEntry.OfficialImportSource, cancellationToken);
    }

    public async Task<int> DeleteBrokenRecords(MixEnum mix, Guid userId,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var chartIds = await database.Set<PhoenixRecordEntity>()
            .Where(p => p.UserId == userId && p.MixId == mixId && p.IsBroken
                        && p.Source == ScoreJournalEntry.OfficialImportSource)
            .Select(p => p.ChartId)
            .ToArrayAsync(cancellationToken);
        var removedAny = await database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
            .AnyAsync(p => p.UserId == userId && p.MixId == mixId && p.IsBroken
                           && p.Source == ScoreJournalEntry.OfficialImportSource, cancellationToken);
        if (!removedAny) return 0;
        var removed = await database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
            .Where(p => p.UserId == userId && p.MixId == mixId && p.IsBroken
                        && p.Source == ScoreJournalEntry.OfficialImportSource)
            .ExecuteDeleteAsync(cancellationToken);
        if (chartIds.Length > 0)
            await database.Set<PhoenixRecordStatsEntity>()
                .Where(p => p.UserId == userId && p.MixId == mixId && chartIds.Contains(p.ChartId))
                .ExecuteDeleteAsync(cancellationToken);
        _cache.Remove(ScoreCache(userId, mix, SeasonId.AllTime));
        _peers.Evict(userId, mix);
        return removed;
    }

    async Task<IReadOnlyList<Guid>> IScoreReader.GetUsersWithRecords(MixEnum mix, SeasonId season,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await Records(database, season)
            .Where(p => p.MixId == mixId)
            .Select(p => p.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    public async Task DeleteAllForUser(Guid userId, MixEnum? mix = null,
        CancellationToken cancellationToken = default)
    {
        var mixId = mix == null ? (Guid?)null : MixIds.For(mix.Value);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
            .Where(p => p.UserId == userId && (mixId == null || p.MixId == mixId))
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<PhoenixRecordStatsEntity>()
            .Where(p => p.UserId == userId && (mixId == null || p.MixId == mixId))
            .ExecuteDeleteAsync(cancellationToken);
        foreach (var cached in Enum.GetValues<MixEnum>())
            _cache.Remove(ScoreCache(userId, cached, SeasonId.AllTime));
        _peers.Evict(userId, mix);
    }
}
