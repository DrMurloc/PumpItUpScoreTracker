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

    public async Task<StoredScores> GetStoredScores(MixEnum mix, Guid userId, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        var ordinary = (await charts.GetCharts(mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);

        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var journal = database.Set<ScoreEventJournalEntity>().AsNoTracking()
            .Where(e => e.UserId == userId && e.MixId == mixId);
        var rows = await (from e in journal
                where e.OccurredAt >= PlayPolicy.JudgmentsKeptSince
                join s in database.Set<ScoreSessionEntity>() on e.SessionId equals (Guid?)s.Id into sessions
                from s in sessions.DefaultIfEmpty()
                select new
                {
                    Entry = e,
                    StartedAt = (DateTimeOffset?)s.StartedAt,
                    HasOlderPass = journal.Any(o => o.ChartId == e.ChartId && !o.IsBroken
                                                    && o.OccurredAt < PlayPolicy.JudgmentsKeptSince)
                })
            .ToArrayAsync(cancellationToken);
        var records = await database.Set<PhoenixRecordEntity>()
            .Where(r => r.UserId == userId && r.MixId == mixId)
            .Select(r => new { r.ChartId, r.Score, r.Plate, r.IsBroken, r.RecordedDate })
            .ToArrayAsync(cancellationToken);

        return PlayPolicy.Classify(
            records.Select(r => new RecordedPhoenixScore(r.ChartId, r.Score,
                PhoenixPlateHelperMethods.TryParse(r.Plate), r.IsBroken, r.RecordedDate)),
            rows.Select(r => new KeptRow(EFScoreJournalRepository.Map(r.Entry), r.StartedAt, r.HasOlderPass)),
            ordinary);
    }

    public async Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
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
        var scores = from record in database.Set<PhoenixRecordEntity>()
            join chart in database.ChartMix on new { record.ChartId, record.MixId } equals new { chart.ChartId, chart.MixId }
            join player in database.User on record.UserId equals player.Id
            where record.MixId == mixId && record.Score != null && !chart.IsGhost
            select new { record.UserId, record.ChartId, record.Score, record.IsBroken, player.IsPublic };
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
}
