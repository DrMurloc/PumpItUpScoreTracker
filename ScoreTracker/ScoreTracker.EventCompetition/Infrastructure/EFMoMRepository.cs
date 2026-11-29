using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Domain;
using ScoreTracker.EventCompetition.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Infrastructure;

internal sealed class EFMoMRepository : IMoMRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;
    private readonly IMemoryCache _memoryCache;
    private readonly IDateTimeOffsetAccessor _dateTime;

    public EFMoMRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache memoryCache,
        IDateTimeOffsetAccessor dateTime)
    {
        _factory = factory;
        _memoryCache = memoryCache;
        _dateTime = dateTime;
    }

    public async Task<MoMSeason?> GetSeason(int year, int quarter, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<MoMSeasonEntity>()
            .FirstOrDefaultAsync(s => s.Year == year && s.Quarter == (byte)quarter, cancellationToken);
        return entity == null
            ? null
            : new MoMSeason(entity.Id, entity.Year, entity.Quarter, entity.Name,
                entity.StartsAt, entity.EndsAt, entity.CreatedAt);
    }

    public async Task CreateSeason(MoMSeason season, IReadOnlyList<MoMBoardSeed> boards,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<MoMSeasonEntity>().AddAsync(new MoMSeasonEntity
        {
            Id = season.Id,
            Year = season.Year,
            Quarter = season.Quarter,
            Name = season.Name,
            StartsAt = season.StartsAt,
            EndsAt = season.EndsAt,
            CreatedAt = season.CreatedAt
        }, cancellationToken);

        AddSeeds(database, season.Id, boards, new HashSet<(Guid, Guid)>());

        await database.SaveChangesAsync(cancellationToken);
        _memoryCache.Remove(EFTournamentRepository.TourneyCacheKey);
    }

    public async Task<IReadOnlyList<MoMBoardKey>> GetBoardKeys(Guid seasonId, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var boards = await database.Set<MoMBoardEntity>()
            .Where(b => b.SeasonId == seasonId)
            .Select(b => new { b.MixId, b.ChartType })
            .ToArrayAsync(cancellationToken);
        return boards.Select(b => new MoMBoardKey(MixIds.ToEnum(b.MixId), (ChartType)b.ChartType)).ToArray();
    }

    public async Task AddBoards(Guid seasonId, IReadOnlyList<MoMBoardSeed> boards, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixIds = boards.Select(b => MixIds.For(b.Mix)).Distinct().ToArray();
        var held = await database.Set<MoMChartLevelEntity>()
            .Where(l => l.SeasonId == seasonId && mixIds.Contains(l.MixId))
            .Select(l => new { l.MixId, l.ChartId })
            .ToArrayAsync(cancellationToken);
        AddSeeds(database, seasonId, boards, held.Select(h => (h.MixId, h.ChartId)).ToHashSet());
        await database.SaveChangesAsync(cancellationToken);
        _memoryCache.Remove(EFTournamentRepository.TourneyCacheKey);
    }

    private static void AddSeeds(ChartAttemptDbContext database, Guid seasonId,
        IEnumerable<MoMBoardSeed> boards, HashSet<(Guid MixId, Guid ChartId)> taken)
    {
        foreach (var seed in boards)
        {
            var mixId = MixIds.For(seed.Mix);
            database.Set<MoMBoardEntity>().Add(new MoMBoardEntity
            {
                Id = seed.Id,
                SeasonId = seasonId,
                MixId = mixId,
                ChartType = (byte)seed.ChartType,
                ScoringConfig = JsonSerializer.Serialize(
                    TournamentConfigurationJsonEntity.From(seed.Configuration))
            });

            foreach (var (chartId, level) in seed.SnapshotDeltas)
            {
                if (!taken.Add((mixId, chartId))) continue;

                database.Set<MoMChartLevelEntity>().Add(new MoMChartLevelEntity
                {
                    SeasonId = seasonId,
                    MixId = mixId,
                    ChartId = chartId,
                    Level = level
                });
            }
        }
    }

    public async Task<Guid?> GetDraftId(Guid boardId, Guid userId, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<MoMSessionEntity>()
            .Where(s => s.BoardId == boardId && s.UserId == userId && s.PublishedAt == null)
            .OrderByDescending(s => s.CreatedAt)
            .Select(s => (Guid?)s.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task SaveSession(Guid sessionId, TournamentSession session, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<MoMSessionEntity>()
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

        var board = await database.Set<MoMBoardEntity>()
            .SingleAsync(b => b.Id == session.TournamentId, cancellationToken);
        var mix = MixIds.ToEnum(board.MixId);
        var snapshot = await database.Set<MoMChartLevelEntity>()
            .Where(l => l.SeasonId == board.SeasonId && l.MixId == board.MixId)
            .ToDictionaryAsync(l => l.ChartId, l => l.Level, cancellationToken);

        var now = _dateTime.Now;
        if (entity == null)
        {
            entity = new MoMSessionEntity
            {
                Id = sessionId,
                BoardId = session.TournamentId,
                UserId = session.UsersId,
                CreatedAt = now,
                PublishedAt = null
            };
            await database.Set<MoMSessionEntity>().AddAsync(entity, cancellationToken);
        }

        entity.UpdatedAt = now;
        entity.TotalScore = session.TotalScore;
        entity.ChartsPlayed = session.Entries.Count;
        entity.RestTime = session.CurrentRestTime.Ticks;
        entity.AverageDifficulty = session.Entries.Count == 0
            ? 0
            : session.Entries.Average(e =>
                snapshot.TryGetValue(e.Chart.Id, out var balanced) ? balanced : (int)e.Chart.Level + 0.5);
        entity.AverageGrade = session.Entries.Count == 0
            ? 0
            : session.Entries.Average(e => (int)e.Score.LetterGradeFor(mix));
        entity.LowestLevel = (byte)(session.Entries.Count == 0 ? 0 : session.Entries.Min(e => (int)e.Chart.Level));
        entity.HighestLevel = (byte)(session.Entries.Count == 0 ? 0 : session.Entries.Max(e => (int)e.Chart.Level));
        entity.VideoUrl = session.VideoUrl?.ToString();

        var existingCharts = await database.Set<MoMSessionChartEntity>()
            .Where(c => c.SessionId == sessionId).ToArrayAsync(cancellationToken);
        database.Set<MoMSessionChartEntity>().RemoveRange(existingCharts);
        await database.Set<MoMSessionChartEntity>().AddRangeAsync(session.Entries.Select(
            (e, ordinal) => new MoMSessionChartEntity
            {
                SessionId = sessionId,
                Ordinal = ordinal,
                ChartId = e.Chart.Id,
                Score = e.Score,
                Plate = e.Plate.ToString(),
                IsBroken = e.IsBroken,
                SessionScore = e.SessionScore,
                BonusPoints = e.BonusPoints,
                PlayedAt = e.PlayedAt
            }), cancellationToken);

        await database.SaveChangesAsync(cancellationToken);
        Evict();
    }

    public async Task PublishSession(Guid sessionId, DateTimeOffset publishedAt,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<MoMSessionEntity>()
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (entity is not { PublishedAt: null }) return;

        entity.PublishedAt = publishedAt;
        entity.UpdatedAt = publishedAt;
        await database.SaveChangesAsync(cancellationToken);
        Evict();
    }

    public async Task DeleteSession(Guid sessionId, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<MoMSessionEntity>()
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        if (entity == null) return;

        database.Set<MoMSessionEntity>().Remove(entity);
        await database.SaveChangesAsync(cancellationToken);
        Evict();
    }

    private void Evict()
    {
        _memoryCache.Remove(EFTournamentRepository.TourneyCacheKey);
    }

    public async Task PruneEndedEmptySeasons(DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var seasonsWithSessions = database.Set<MoMSessionEntity>()
            .Join(database.Set<MoMBoardEntity>(), s => s.BoardId, b => b.Id, (s, b) => b.SeasonId)
            .Distinct();
        var pruned = await database.Set<MoMSeasonEntity>()
            .Where(s => s.EndsAt < now && !seasonsWithSessions.Contains(s.Id))
            .ExecuteDeleteAsync(cancellationToken);
        if (pruned > 0) _memoryCache.Remove(EFTournamentRepository.TourneyCacheKey);
    }
}
