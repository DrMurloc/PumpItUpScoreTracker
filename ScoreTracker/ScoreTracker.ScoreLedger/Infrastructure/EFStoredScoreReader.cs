using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFStoredScoreReader(IDbContextFactory<ChartAttemptDbContext> factory, IChartRepository charts)
    : IStoredScoreReader
{
    private const int PlayersThatMakeAChartCount = 3;
    private const int NoScore = 0;
    private const int SecondsForAWholeMix = 180;

    public async Task<StoredScores> GetStoredScores(MixEnum mix, Guid userId, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        var ordinary = (await charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);

        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var journal = database.Set<ScoreEventJournalEntity>().AsNoTracking()
            .Where(e => e.UserId == userId && e.MixId == mixId);
        var olderPasses = journal.Where(o => !o.IsBroken && o.OccurredAt < PlayPolicy.JudgmentsKeptSince);
        var rows = await (from e in journal
                where e.OccurredAt >= PlayPolicy.JudgmentsKeptSince
                join s in database.Set<ScoreSessionEntity>() on e.SessionId equals (Guid?)s.Id into sessions
                from s in sessions.DefaultIfEmpty()
                select new
                {
                    Entry = e,
                    StartedAt = (DateTimeOffset?)s.StartedAt,
                    OlderPass = olderPasses.Where(o => o.ChartId == e.ChartId).Max(o => (int?)(o.Score ?? NoScore))
                })
            .ToArrayAsync(cancellationToken);
        var records = await (from r in database.Set<PhoenixRecordEntity>()
                join player in database.User on r.UserId equals player.Id
                where r.UserId == userId && r.MixId == mixId
                select new { r.ChartId, r.Score, r.Plate, r.IsBroken, r.RecordedDate, player.IsPublic })
            .ToArrayAsync(cancellationToken);

        return PlayPolicy.Classify(
            records.Select(r => new RecordedPhoenixScore(r.ChartId, r.Score,
                PhoenixPlateHelperMethods.TryParse(r.Plate), r.IsBroken, r.RecordedDate)),
            rows.Select(r => new KeptRow(EFScoreJournalRepository.Map(r.Entry), r.StartedAt, r.OlderPass != null,
                r.OlderPass > NoScore ? r.OlderPass : null)),
            ordinary, records.Any(r => r.IsPublic));
    }

    public async Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        database.Database.SetCommandTimeout(SecondsForAWholeMix);
        return await database.Set<PhoenixRecordEntity>()
            .Where(r => r.MixId == mixId)
            .Select(r => r.UserId)
            .Union(database.Set<ScoreEventJournalEntity>()
                .Where(e => e.MixId == mixId && e.OccurredAt >= PlayPolicy.JudgmentsKeptSince)
                .Select(e => e.UserId))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChartFirsts>> GetChartFirsts(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var scores = ScoresOnItsCharts(database, mixId);
        var thatCount = scores.Where(s => s.IsPublic)
            .GroupBy(s => s.ChartId)
            .Where(chart => chart.Count() >= PlayersThatMakeAChartCount)
            .Select(chart => new { ChartId = chart.Key, BestPass = chart.Max(s => s.IsBroken ? 0 : s.Score) });

        return await (from score in scores
                join chart in thatCount on score.ChartId equals chart.ChartId into counted
                from chart in counted.DefaultIfEmpty()
                group new { score, chart } by score.UserId
                into player
                select new ChartFirsts(player.Key,
                    player.Count(p => !p.score.IsBroken && p.score.Score >= p.chart.BestPass),
                    player.Count(), thatCount.Count()))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChartPlacement>> GetBestPlacements(MixEnum mix,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var scores = ScoresOnItsCharts(database, mixId);
        var placed = from score in scores
            where !score.IsBroken
            select new
            {
                score.UserId, score.ChartId, score.Level, score.RecordedDate,
                Better = scores.Count(other => other.ChartId == score.ChartId && other.UserId != score.UserId
                    && other.IsPublic && !other.IsBroken && other.Score > score.Score),
                Others = scores.Count(other => other.ChartId == score.ChartId && other.UserId != score.UserId
                    && other.IsPublic)
            };
        return await (from userId in scores.Select(score => score.UserId).Distinct()
                from best in placed.Where(p => p.UserId == userId)
                    .OrderBy(p => p.Better).ThenByDescending(p => p.Others)
                    .ThenByDescending(p => p.Level).ThenByDescending(p => p.RecordedDate)
                    .Take(1)
                select new ChartPlacement(best.UserId, best.ChartId, best.Better + 1, best.Others + 1))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> GetPublicPasses(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        database.Database.SetCommandTimeout(SecondsForAWholeMix);
        return await (from record in database.Set<PhoenixRecordEntity>()
                join player in database.User on record.UserId equals player.Id
                where record.MixId == mixId && !record.IsBroken && player.IsPublic
                group record by record.ChartId)
            .Select(chart => new { ChartId = chart.Key, Passes = chart.Count() })
            .ToDictionaryAsync(chart => chart.ChartId, chart => chart.Passes, cancellationToken);
    }

    private static IQueryable<ScoreOnAChart> ScoresOnItsCharts(ChartAttemptDbContext database, Guid mixId)
    {
        return from record in database.Set<PhoenixRecordEntity>()
            join chart in database.ChartMix on new { record.ChartId, record.MixId } equals new { chart.ChartId, chart.MixId }
            join player in database.User on record.UserId equals player.Id
            where record.MixId == mixId && record.Score != null && !chart.IsGhost
            select new ScoreOnAChart
            {
                UserId = record.UserId, ChartId = record.ChartId, Score = record.Score, IsBroken = record.IsBroken,
                RecordedDate = record.RecordedDate, Level = chart.Level, IsPublic = player.IsPublic
            };
    }

    private sealed class ScoreOnAChart
    {
        public Guid UserId { get; init; }
        public Guid ChartId { get; init; }
        public int? Score { get; init; }
        public bool IsBroken { get; init; }
        public DateTimeOffset RecordedDate { get; init; }
        public int Level { get; init; }
        public bool IsPublic { get; init; }
    }
}
