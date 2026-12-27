using System.Diagnostics;
using System.Linq.Expressions;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFStoredScoreReader(IDbContextFactory<ChartAttemptDbContext> factory, IChartRepository charts)
    : IStoredScoreReader
{
    private const int PlayersThatMakeAChartCount = 3;
    private const int NoScore = 0;
    private const int SecondsForAWholeMix = 180;
    internal const int RowsAtOnce = 300;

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

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset?>> GetLastSaves(IReadOnlyCollection<MixEnum> mixes,
        CancellationToken cancellationToken = default)
    {
        var mixIds = mixes.Select(MixIds.For).ToArray();
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.User
            .Where(player => database.Set<PhoenixRecordEntity>().Where(r => r.UserId == player.Id && mixIds.Contains(r.MixId))
                                 .Select(r => (Guid?)r.Id).FirstOrDefault() != null
                             || database.Set<ScoreEventJournalEntity>().Where(e => e.UserId == player.Id && mixIds.Contains(e.MixId))
                                 .Select(e => (Guid?)e.Id).FirstOrDefault() != null)
            .Select(player => new
            {
                player.Id,
                LastSave = database.Set<ScoreSessionEntity>().Where(s => s.UserId == player.Id)
                    .Max(s => (DateTimeOffset?)s.LastActivityAt)
            })
            .ToDictionaryAsync(player => player.Id, player => player.LastSave, cancellationToken);
    }

    public async IAsyncEnumerable<ScoreJournalEntry> GetPlaysAndTheLastDatedOnesBefore(IReadOnlyCollection<Guid> userIds,
        IReadOnlyCollection<MixEnum> mixes, DateTimeOffset from, DateTimeOffset until,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var mixIds = mixes.Select(MixIds.For).ToArray();
        var lastDated = new Dictionary<(Guid, MixEnum), ScoreJournalEntry>();
        await foreach (var row in Theirs<ScoreEventJournalEntity>(userIds, e => mixIds.Contains(e.MixId) && e.OccurredAt < until,
                           journal => AsKept(journal.Where(e => e.OccurredAt >= from
                                                                || e.Source == ScoreJournalEntry.OfficialImportSource
                                                                || e.Source.StartsWith(ScoreJournalEntry.PlaysApiSourcePrefix))),
                           cancellationToken))
        {
            var play = EFScoreJournalRepository.Map(row);
            if (play.OccurredAt >= from) yield return play;
            else KeepTheLastDated(lastDated, play);
        }

        foreach (var play in lastDated.Values) yield return play;
    }

    public async IAsyncEnumerable<KeptRecord> GetRecords(IReadOnlyCollection<Guid> userIds,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await foreach (var r in Theirs<PhoenixRecordEntity>(userIds, _ => true, AsKept, cancellationToken))
            yield return new KeptRecord(r.UserId, MixIds.ToEnum(r.MixId), r.ChartId, r.Score,
                PhoenixPlateHelperMethods.TryParse(r.Plate), r.IsBroken, r.RecordedDate) { Source = r.Source };

        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await foreach (var r in database.Set<BestAttemptEntity>().Where(r => userIds.Contains(r.UserId))
                           .Select(r => new { r.UserId, r.MixId, r.ChartId, r.Score, r.IsBroken, r.RecordedDate })
                           .AsAsyncEnumerable().WithCancellation(cancellationToken))
            yield return new KeptRecord(r.UserId, MixIds.ToEnum(r.MixId), r.ChartId, r.Score, null, r.IsBroken,
                r.RecordedDate);
    }

    public async IAsyncEnumerable<EarlierPass> GetPassesBefore(IReadOnlyCollection<Guid> userIds, MixEnum mix,
        DateTimeOffset moment, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        Guid[] playersSince;
        await using (var database = await factory.CreateDbContextAsync(cancellationToken))
        {
            playersSince = await database.Set<ScoreEventJournalEntity>()
                .Where(e => userIds.Contains(e.UserId) && e.MixId == mixId && e.OccurredAt >= moment)
                .Select(e => e.UserId).Distinct().ToArrayAsync(cancellationToken);
        }

        if (playersSince.Length == 0) yield break;

        var best = new Dictionary<(Guid UserId, Guid ChartId), int?>();
        await foreach (var pass in Theirs<ScoreEventJournalEntity>(playersSince, e => e.MixId == mixId && e.OccurredAt < moment,
                           journal => AsKept(journal.Where(e => !e.IsBroken)), cancellationToken))
            if (!best.TryGetValue((pass.UserId, pass.ChartId), out var kept) || kept == null || pass.Score > kept)
                best[(pass.UserId, pass.ChartId)] = pass.Score;

        foreach (var ((userId, chartId), score) in best) yield return new EarlierPass(userId, chartId, score);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountPlays(IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>().Where(e => userIds.Contains(e.UserId)).GroupBy(e => e.UserId)
            .Select(player => new { player.Key, Plays = player.Count() })
            .ToDictionaryAsync(player => player.Key, player => player.Plays, cancellationToken);
    }

    public async Task<IReadOnlyList<OfficialImportRun>> GetOfficialImports(IReadOnlyCollection<Guid> userIds, MixEnum mix,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreSessionEntity>()
            .Where(s => userIds.Contains(s.UserId) && s.MixId == mixId && s.Source == ScoreJournalEntry.OfficialImportSource)
            .Select(s => new OfficialImportRun(s.UserId, s.StartedAt)).ToArrayAsync(cancellationToken);
    }

    private static void KeepTheLastDated(Dictionary<(Guid, MixEnum), ScoreJournalEntry> lastDated,
        ScoreJournalEntry play)
    {
        if (!play.HasADate) return;

        if (!lastDated.TryGetValue((play.UserId, play.Mix), out var kept) || play.OccurredAt > kept.OccurredAt
            || (play.OccurredAt == kept.OccurredAt && play.ChartId.CompareTo(kept.ChartId) < 0))
            lastDated[(play.UserId, play.Mix)] = play;
    }

    private async IAsyncEnumerable<TRow> Theirs<TRow>(IReadOnlyCollection<Guid> userIds, Expression<Func<TRow, bool>> which,
        Func<IQueryable<TRow>, IQueryable<TRow>> read, [EnumeratorCancellation] CancellationToken cancellationToken)
        where TRow : class, IJudgedRow
    {
        Guid[] ids;
        await using (var database = await factory.CreateDbContextAsync(cancellationToken))
        {
            ids = await database.Set<TRow>().Where(r => userIds.Contains(r.UserId)).Where(which).Select(r => r.Id)
                .ToArrayAsync(cancellationToken);
        }

        foreach (var few in ids.Chunk(RowsAtOnce))
        {
            var started = Stopwatch.GetTimestamp();
            await using (var database = await factory.CreateDbContextAsync(cancellationToken))
            {
                await foreach (var row in read(database.Set<TRow>().AsNoTracking().Where(r => few.Contains(r.Id)))
                                   .AsAsyncEnumerable().WithCancellation(cancellationToken))
                    yield return row;
            }

            await SmallPieces.RestSince(started, cancellationToken);
        }
    }

    private static IQueryable<PhoenixRecordEntity> AsKept(IQueryable<PhoenixRecordEntity> records)
    {
        return records.AsNoTracking().Select(r => new PhoenixRecordEntity
        {
            Id = r.Id, UserId = r.UserId, MixId = r.MixId, ChartId = r.ChartId, SeasonId = r.SeasonId,
            Score = r.Score, Plate = r.Plate, IsBroken = r.IsBroken, RecordedDate = r.RecordedDate, Source = r.Source
        });
    }

    internal static IQueryable<ScoreEventJournalEntity> AsKept(IQueryable<ScoreEventJournalEntity> plays)
    {
        return plays.Select(e => new ScoreEventJournalEntity
        {
            OccurredAt = e.OccurredAt, Source = e.Source, MixId = e.MixId, UserId = e.UserId, ChartId = e.ChartId,
            Score = e.Score, Plate = e.Plate, IsBroken = e.IsBroken, IsStageBroken = e.IsStageBroken,
            IsNonLifebarBreak = e.IsNonLifebarBreak, IsWalkOff = e.IsWalkOff, PassPlate = e.PassPlate,
            PassGrade = e.PassGrade, IsBest = e.IsBest, SessionId = e.SessionId, Perfects = e.Perfects,
            Greats = e.Greats, Goods = e.Goods, Bads = e.Bads, Misses = e.Misses, MaxCombo = e.MaxCombo
        });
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
