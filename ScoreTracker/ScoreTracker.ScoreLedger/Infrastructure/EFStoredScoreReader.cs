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
    internal const int RecordsAtOnce = 10_000;
    internal const int RowsOfAPlayerAtOnce = 300;

    private readonly Dictionary<(MixEnum Mix, DateTimeOffset Moment, Guid? UserId), IReadOnlyList<ScoreJournalEntry>>
        _lastDatedBefore = new();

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

    public async IAsyncEnumerable<ScoreJournalEntry> GetPlays(IReadOnlyCollection<MixEnum> mixes,
        DateTimeOffset from, DateTimeOffset until, Guid? userId = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var lastDated = new Dictionary<(Guid, MixEnum), ScoreJournalEntry>();
        await foreach (var play in ReadPlays(userId, mixes, from, until, cancellationToken))
            if (play.OccurredAt >= from) yield return play;
            else KeepTheLastDated(lastDated, play);

        foreach (var mix in mixes)
            _lastDatedBefore[(mix, from, userId)] = lastDated.Values.Where(play => play.Mix == mix).ToArray();
    }

    public async IAsyncEnumerable<KeptRecord> GetRecords(Guid? userId = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var records = userId is { } player
            ? Theirs<PhoenixRecordEntity>(player, _ => true, AsKept, cancellationToken)
            : EverybodysRecords(cancellationToken);
        await foreach (var r in records.WithCancellation(cancellationToken))
            yield return new KeptRecord(r.UserId, MixIds.ToEnum(r.MixId), r.ChartId, r.Score,
                PhoenixPlateHelperMethods.TryParse(r.Plate), r.IsBroken, r.RecordedDate) { Source = r.Source };

        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var olderMixes = database.Set<BestAttemptEntity>().AsQueryable();
        if (userId != null) olderMixes = olderMixes.Where(r => r.UserId == userId);

        await foreach (var r in olderMixes
                           .Select(r => new { r.UserId, r.MixId, r.ChartId, r.Score, r.IsBroken, r.RecordedDate })
                           .AsAsyncEnumerable().WithCancellation(cancellationToken))
            yield return new KeptRecord(r.UserId, MixIds.ToEnum(r.MixId), r.ChartId, r.Score, null, r.IsBroken,
                r.RecordedDate);
    }

    public async IAsyncEnumerable<EarlierPass> GetPassesBefore(MixEnum mix, DateTimeOffset moment, Guid? userId = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        var passes = userId is { } player
            ? TheirPassesBefore(player, mixId, moment, cancellationToken)
            : EverybodysPassesBefore(mixId, moment, cancellationToken);
        await foreach (var pass in passes.WithCancellation(cancellationToken)) yield return pass;
    }

    public async Task<int> CountPlays(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ScoreEventJournalEntity>().CountAsync(e => e.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<ScoreJournalEntry>> GetLastDatedPlaysBefore(MixEnum mix, DateTimeOffset moment,
        Guid? userId = null, CancellationToken cancellationToken = default)
    {
        if (_lastDatedBefore.Remove((mix, moment, userId), out var readWithThePlays)) return readWithThePlays;

        var lastDated = new Dictionary<(Guid, MixEnum), ScoreJournalEntry>();
        await foreach (var play in ReadPlays(userId, new[] { mix }, moment, moment, cancellationToken))
            KeepTheLastDated(lastDated, play);
        return lastDated.Values.ToArray();
    }

    public async Task<IReadOnlyList<OfficialImportRun>> GetOfficialImports(MixEnum mix, Guid? userId = null,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var imports = database.Set<ScoreSessionEntity>()
            .Where(s => s.MixId == mixId && s.Source == ScoreJournalEntry.OfficialImportSource);
        if (userId != null) imports = imports.Where(s => s.UserId == userId);
        return await imports.Select(s => new OfficialImportRun(s.UserId, s.StartedAt)).ToArrayAsync(cancellationToken);
    }

    private async IAsyncEnumerable<ScoreJournalEntry> ReadPlays(Guid? userId, IReadOnlyCollection<MixEnum> mixes,
        DateTimeOffset from, DateTimeOffset until, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var mixIds = mixes.Select(MixIds.For).ToArray();
        Expression<Func<ScoreEventJournalEntity, bool>> untilThen =
            e => mixIds.Contains(e.MixId) && e.OccurredAt < until;
        IQueryable<ScoreEventJournalEntity> SinceOrWithADate(IQueryable<ScoreEventJournalEntity> journal) =>
            AsKept(journal.Where(e => e.OccurredAt >= from || e.Source == ScoreJournalEntry.OfficialImportSource
                                                           || e.Source.StartsWith(ScoreJournalEntry.PlaysApiSourcePrefix)));

        var plays = userId is { } player
            ? Theirs(player, untilThen, SinceOrWithADate, cancellationToken)
            : factory.ReadInSlices<ScoreEventJournalEntity, ScoreEventJournalEntity>(e => e.Id,
                journal => SinceOrWithADate(journal.Where(untilThen)), cancellationToken: cancellationToken);
        await foreach (var play in plays.WithCancellation(cancellationToken))
            yield return EFScoreJournalRepository.Map(play);
    }

    private static void KeepTheLastDated(Dictionary<(Guid, MixEnum), ScoreJournalEntry> lastDated,
        ScoreJournalEntry play)
    {
        if (!play.HasADate) return;

        if (!lastDated.TryGetValue((play.UserId, play.Mix), out var kept) || play.OccurredAt > kept.OccurredAt
            || (play.OccurredAt == kept.OccurredAt && play.ChartId.CompareTo(kept.ChartId) < 0))
            lastDated[(play.UserId, play.Mix)] = play;
    }

    private async IAsyncEnumerable<TRow> Theirs<TRow>(Guid userId, Expression<Func<TRow, bool>> which,
        Func<IQueryable<TRow>, IQueryable<TRow>> read, [EnumeratorCancellation] CancellationToken cancellationToken)
        where TRow : class, IJudgedRow
    {
        Guid[] ids;
        await using (var database = await factory.CreateDbContextAsync(cancellationToken))
        {
            ids = await database.Set<TRow>().Where(r => r.UserId == userId).Where(which).Select(r => r.Id)
                .ToArrayAsync(cancellationToken);
        }

        foreach (var few in ids.Chunk(RowsOfAPlayerAtOnce))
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

    private async IAsyncEnumerable<EarlierPass> TheirPassesBefore(Guid userId, Guid mixId, DateTimeOffset moment,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using (var database = await factory.CreateDbContextAsync(cancellationToken))
        {
            if (!await database.Set<ScoreEventJournalEntity>().AnyAsync(e =>
                    e.UserId == userId && e.MixId == mixId && e.OccurredAt >= moment, cancellationToken)) yield break;
        }

        var best = new Dictionary<Guid, int?>();
        await foreach (var pass in Theirs<ScoreEventJournalEntity>(userId,
                           e => e.MixId == mixId && e.OccurredAt < moment,
                           journal => AsKept(journal.Where(e => !e.IsBroken)), cancellationToken))
            if (!best.TryGetValue(pass.ChartId, out var kept) || kept == null || pass.Score > kept)
                best[pass.ChartId] = pass.Score;

        foreach (var (chartId, score) in best) yield return new EarlierPass(userId, chartId, score);
    }

    private async IAsyncEnumerable<EarlierPass> EverybodysPassesBefore(Guid mixId, DateTimeOffset moment,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var playersSince = new HashSet<Guid>();
        await foreach (var player in factory.ReadInSlices(e => e.ChartId,
                           (IQueryable<ScoreEventJournalEntity> journal) => journal
                               .Where(e => e.MixId == mixId && e.OccurredAt >= moment)
                               .Select(e => e.UserId).Distinct(), cancellationToken: cancellationToken))
            playersSince.Add(player);

        await foreach (var pass in factory.ReadInSlices(e => e.ChartId,
                           (IQueryable<ScoreEventJournalEntity> journal) => journal
                               .Where(e => e.MixId == mixId && !e.IsBroken && e.OccurredAt < moment
                                           && playersSince.Contains(e.UserId))
                               .GroupBy(e => new { e.UserId, e.ChartId })
                               .Select(e => new EarlierPass(e.Key.UserId, e.Key.ChartId, e.Max(p => p.Score))),
                           cancellationToken: cancellationToken))
            yield return pass;
    }

    private async IAsyncEnumerable<PhoenixRecordEntity> EverybodysRecords(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        Guid? readTo = Guid.Empty;
        while (readTo is { } after)
        {
            var started = Stopwatch.GetTimestamp();
            var records = 0;
            await using (var database = await factory.CreateDbContextAsync(cancellationToken))
            {
                await foreach (var record in AsKept(database.Set<PhoenixRecordEntity>().IgnoreQueryFilters()
                                       .Where(r => r.Id > after).OrderBy(r => r.Id).Take(RecordsAtOnce))
                                   .AsAsyncEnumerable().WithCancellation(cancellationToken))
                {
                    records++;
                    readTo = record.Id;
                    if (record.SeasonId == SeasonId.AllTime) yield return record;
                }
            }

            if (records < RecordsAtOnce) readTo = null;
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

    private static IQueryable<ScoreEventJournalEntity> AsKept(IQueryable<ScoreEventJournalEntity> plays)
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
