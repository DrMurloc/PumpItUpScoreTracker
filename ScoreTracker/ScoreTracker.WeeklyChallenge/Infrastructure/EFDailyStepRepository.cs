using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.WeeklyChallenge.Infrastructure
{
    internal sealed class EFDailyStepRepository
        (IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
        : IDailyStepRepository, IDailyStepReader
    {
        private static string CurrentChartKey(MixEnum mix)
        {
            return CacheKeys.Mix(nameof(EFDailyStepRepository), mix, "CurrentChart");
        }

        private async Task<DailyStepBoard[]> GetBoards(MixEnum mix, CancellationToken cancellationToken)
        {
            var boards = await cache.GetOrCreateAsync(CurrentChartKey(mix), async o =>
            {
                o.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                await using var database = await factory.CreateDbContextAsync(cancellationToken);
                var mixId = MixIds.For(mix);
                return await database.Set<DailyStepChartEntity>().Where(e => e.MixId == mixId)
                    .Select(e => new DailyStepBoard(e.ChartId, e.ForDate, e.IsLimbo, e.ExpirationDate))
                    .ToArrayAsync(cancellationToken);
            });
            return boards ?? Array.Empty<DailyStepBoard>();
        }

        public async Task<DailyStepBoard?> GetCurrentChart(MixEnum mix, CancellationToken cancellationToken)
        {
            return (await GetBoards(mix, cancellationToken)).FirstOrDefault();
        }

        async Task<IEnumerable<Guid>> IDailyStepReader.GetCurrentChartIds(MixEnum mix,
            CancellationToken cancellationToken)
        {
            return (await GetBoards(mix, cancellationToken)).Select(b => b.ChartId).ToArray();
        }

        async Task<IReadOnlyList<LimboDay>> IDailyStepReader.GetLimboDays(MixEnum mix,
            CancellationToken cancellationToken)
        {
            var mixId = MixIds.For(mix);
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var finished = await database.Set<UserDailyStepPlacingEntity>()
                .Where(p => p.MixId == mixId && p.IsLimbo)
                .Select(p => new { p.ChartId, p.ForDate })
                .Distinct()
                .ToArrayAsync(cancellationToken);
            return finished.Select(day => new LimboDay(day.ChartId, day.ForDate))
                .Concat((await GetBoards(mix, cancellationToken)).Where(board => board.IsLimbo)
                    .Select(board => new LimboDay(board.ChartId, board.ForDate)))
                .ToArray();
        }

        public async Task RegisterDailyChart(MixEnum mix, DailyStepBoard board, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            await database.Set<DailyStepChartEntity>().AddAsync(new DailyStepChartEntity
            {
                ChartId = board.ChartId,
                MixId = MixIds.For(mix),
                ForDate = board.ForDate,
                IsLimbo = board.IsLimbo,
                ExpirationDate = board.ExpirationDate
            }, cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
            cache.Remove(CurrentChartKey(mix));
        }

        public async Task ClearBoard(MixEnum mix, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var mixId = MixIds.For(mix);
            var entries = await database.Set<DailyStepEntryEntity>().Where(e => e.MixId == mixId)
                .ToArrayAsync(cancellationToken);
            var charts = await database.Set<DailyStepChartEntity>().Where(e => e.MixId == mixId)
                .ToArrayAsync(cancellationToken);
            database.Set<DailyStepEntryEntity>().RemoveRange(entries);
            database.Set<DailyStepChartEntity>().RemoveRange(charts);
            await database.SaveChangesAsync(cancellationToken);
            cache.Remove(CurrentChartKey(mix));
        }

        public async Task<IEnumerable<DailyStepEntry>> GetEntries(MixEnum mix, Guid? chartId,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var mixId = MixIds.For(mix);
            var query = database.Set<DailyStepEntryEntity>().Where(e => e.MixId == mixId);
            if (chartId != null) query = query.Where(e => e.ChartId == chartId);

            return (await query.ToArrayAsync(cancellationToken)).Select(e => new DailyStepEntry(e.UserId,
                e.ChartId, e.Score, PlateColumn.Read(e.Plate), e.IsBroken, e.CompetitiveLevel, e.Source));
        }

        public async Task SaveEntry(MixEnum mix, DailyStepEntry entry, CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var mixId = MixIds.For(mix);
            var entity = await database.Set<DailyStepEntryEntity>().FirstOrDefaultAsync(
                e => e.UserId == entry.UserId && e.ChartId == entry.ChartId && e.MixId == mixId, cancellationToken);
            if (entity == null)
            {
                await database.Set<DailyStepEntryEntity>().AddAsync(new DailyStepEntryEntity
                {
                    ChartId = entry.ChartId,
                    MixId = mixId,
                    IsBroken = entry.IsBroken,
                    Plate = PlateColumn.Write(entry.Plate),
                    Score = entry.Score,
                    UserId = entry.UserId,
                    CompetitiveLevel = entry.CompetitiveLevel,
                    Source = entry.Source
                }, cancellationToken);
            }
            else
            {
                entity.Plate = PlateColumn.Write(entry.Plate);
                entity.Score = entry.Score;
                entity.CompetitiveLevel = entry.CompetitiveLevel;
                entity.IsBroken = entry.IsBroken;
                entity.Source = entry.Source;
            }

            await database.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<DailyStepHistoryRecord>> GetUserHistory(MixEnum mix, Guid userId, int take,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var mixId = MixIds.For(mix);
            var mine = await database.Set<UserDailyStepPlacingEntity>()
                .Where(e => e.MixId == mixId && e.UserId == userId)
                .OrderByDescending(e => e.ForDate)
                .Take(take)
                .ToArrayAsync(cancellationToken);
            if (mine.Length == 0) return Array.Empty<DailyStepHistoryRecord>();

            var dates = mine.Select(e => e.ForDate).Distinct().ToArray();
            var totals = await database.Set<UserDailyStepPlacingEntity>()
                .Where(e => e.MixId == mixId && dates.Contains(e.ForDate))
                .GroupBy(e => e.ForDate)
                .Select(g => new { ForDate = g.Key, Count = g.Count() })
                .ToDictionaryAsync(g => g.ForDate, g => g.Count, cancellationToken);

            return mine.Select(e => new DailyStepHistoryRecord(e.ForDate, e.ChartId, e.IsLimbo, e.Place,
                totals.GetValueOrDefault(e.ForDate, 1), e.Score, PlateColumn.Read(e.Plate), e.IsBroken));
        }

        public async Task WriteHistories(MixEnum mix, IEnumerable<DailyStepPlacing> placings,
            CancellationToken cancellationToken)
        {
            await using var database = await factory.CreateDbContextAsync(cancellationToken);
            var mixId = MixIds.For(mix);
            await database.Set<UserDailyStepPlacingEntity>().AddRangeAsync(placings.Select(p =>
                new UserDailyStepPlacingEntity
                {
                    UserId = p.UserId,
                    ChartId = p.ChartId,
                    MixId = mixId,
                    ForDate = p.ForDate,
                    IsLimbo = p.IsLimbo,
                    Place = p.Place,
                    Score = p.Score,
                    Plate = PlateColumn.Write(p.Plate),
                    IsBroken = p.IsBroken,
                    CompetitiveLevel = p.CompetitiveLevel,
                    Source = p.Source
                }), cancellationToken);
            await database.SaveChangesAsync(cancellationToken);
        }
    }
}
