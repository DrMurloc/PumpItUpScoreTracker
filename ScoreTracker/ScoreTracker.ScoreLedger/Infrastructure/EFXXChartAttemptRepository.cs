using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ScoreLedger.Infrastructure;

internal sealed class EFXXChartAttemptRepository : IXXChartAttemptRepository
{
    private readonly IMemoryCache _cache;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFXXChartAttemptRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
    {
        _factory = factory;
        _cache = cache;
    }

    internal static string BestsCache(Guid userId, MixEnum mix)
    {
        return CacheKeys.Viewer(nameof(EFXXChartAttemptRepository), mix, SeasonId.AllTime, userId);
    }

    public async Task<XXChartAttempt?> GetBestAttempt(Guid userId, Chart chart,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var chartId = chart.Id;
        var mixId = MixIds.For(chart.Mix);
        var row = await (
            from ba in database.Set<BestAttemptEntity>()
            where ba.ChartId == chartId && ba.UserId == userId && ba.MixId == mixId
            select new { ba.LetterGrade, ba.IsBroken, ba.Score, ba.RecordedDate }
        ).FirstOrDefaultAsync(cancellationToken);

        return row == null ? null : Attempt(row.LetterGrade, row.IsBroken, row.Score, row.RecordedDate);
    }

    private static XXChartAttempt? Attempt(string letterGrade, bool isBroken, int? score,
        DateTimeOffset recordedOn)
    {
        return Enum.TryParse<XXLetterGrade>(letterGrade, out var grade)
            ? new XXChartAttempt(grade, isBroken, score, recordedOn)
            : null;
    }

    public async Task RemoveBestAttempt(Guid userId, Chart chart, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var chartId = chart.Id;
        var mixId = MixIds.For(chart.Mix);

        var previousBest = await database.Set<BestAttemptEntity>()
            .Where(ba => ba.ChartId == chartId && ba.UserId == userId && ba.MixId == mixId)
            .SingleOrDefaultAsync(cancellationToken);

        if (previousBest != null)
        {
            database.Set<BestAttemptEntity>().Remove(previousBest);
            await database.SaveChangesAsync(cancellationToken);
            _cache.Remove(BestsCache(userId, chart.Mix));
        }
    }


    public async Task SetBestAttempt(Guid userId, Chart chart, XXChartAttempt attempt, DateTimeOffset recordedOn,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var chartId = chart.Id;
        var mixId = MixIds.For(chart.Mix);

        var previousBest = await database.Set<BestAttemptEntity>()
            .Where(ba => ba.ChartId == chartId && ba.UserId == userId && ba.MixId == mixId)
            .SingleOrDefaultAsync(cancellationToken);
        if (previousBest == null)
        {
            var entity = new BestAttemptEntity
            {
                ChartId = chartId,
                Id = Guid.NewGuid(),
                IsBroken = attempt.IsBroken,
                LetterGrade = attempt.LetterGrade.ToString(),
                RecordedDate = recordedOn,
                UserId = userId,
                MixId = mixId,
                Score = attempt.Score
            };
            await database.Set<BestAttemptEntity>().AddAsync(entity, cancellationToken);
        }
        else
        {
            previousBest.LetterGrade = attempt.LetterGrade.ToString();
            previousBest.RecordedDate = recordedOn;
            previousBest.IsBroken = attempt.IsBroken;
            previousBest.Score = attempt.Score;
        }

        await database.SaveChangesAsync(cancellationToken);
        _cache.Remove(BestsCache(userId, chart.Mix));
    }

    public async Task<IEnumerable<BestXXChartAttempt>> GetBestAttempts(Guid userId, IEnumerable<Chart> charts,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var result = (from ce in charts
                join s in database.Song on (string)ce.Song.Name equals s.Name
                join c in database.Chart on new
                        { SongId = s.Id, Level = (int)ce.Level, ChartType = ce.Type.ToString() } equals
                    new { c.SongId, c.Level, ChartType = c.Type }
                join _ in database.Set<BestAttemptEntity>() on
                    new { UserId = userId, ChartId = c.Id, MixId = MixIds.For(ce.Mix) } equals new
                        { _.UserId, _.ChartId, _.MixId } into gi
                from ba in gi.DefaultIfEmpty()
                select new BestXXChartAttempt(
                    new Chart(c.Id, ce.Mix,
                        new Song(s.Name, Enum.Parse<SongType>(s.Type), new Uri(s.ImagePath), s.Duration,
                            s.Artist ?? "Unknown",
                            Bpm.From(s.MinBpm, s.MaxBpm)),
                        Enum.Parse<ChartType>(c.Type), c.Level, MixEnum.XX, c.StepArtist, null),
                    ba == null ? null : Attempt(ba.LetterGrade, ba.IsBroken, ba.Score, ba.RecordedDate)))
            .ToArray();
        return result;
    }

    public async Task<IEnumerable<BestXXChartAttempt>> GetBestAttempts(Guid userId, MixEnum mix,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        return await (
                from s in database.Song
                join c in database.Chart on s.Id equals c.SongId
                join _ in database.Set<BestAttemptEntity>() on
                    new { UserId = userId, ChartId = c.Id, MixId = mixId } equals new
                        { _.UserId, _.ChartId, _.MixId } into gi
                from ba in gi.DefaultIfEmpty()
                select new BestXXChartAttempt(
                    new Chart(c.Id, MixIds.ToEnum(c.OriginalMixId),
                        new Song(s.Name, Enum.Parse<SongType>(s.Type), new Uri(s.ImagePath), s.Duration,
                            s.Artist ?? "Unknown",
                            Bpm.From(s.MinBpm, s.MaxBpm)),
                        Enum.Parse<ChartType>(c.Type), c.Level, mix, c.StepArtist, null),
                    ba == null ? null : Attempt(ba.LetterGrade, ba.IsBroken, ba.Score, ba.RecordedDate)))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<Guid, XXChartAttempt>>> GetBests(Guid userId,
        IReadOnlyCollection<MixEnum> mixes, CancellationToken cancellationToken = default)
    {
        var all = new Dictionary<MixEnum, IReadOnlyDictionary<Guid, XXChartAttempt>>();
        foreach (var mix in mixes)
            if (_cache.TryGetValue(BestsCache(userId, mix), out IReadOnlyDictionary<Guid, XXChartAttempt>? kept))
                all[mix] = kept!;
        var missing = mixes.Except(all.Keys).ToArray();
        if (missing.Length == 0) return all;

        var mixIds = missing.Select(MixIds.For).ToArray();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = (await database.Set<BestAttemptEntity>()
                .Where(b => b.UserId == userId && mixIds.Contains(b.MixId))
                .Select(b => new { b.MixId, b.ChartId, b.LetterGrade, b.IsBroken, b.Score, b.RecordedDate })
                .ToArrayAsync(cancellationToken))
            .ToLookup(row => row.MixId);
        foreach (var mix in missing)
        {
            var bests = new Dictionary<Guid, XXChartAttempt>();
            foreach (var row in rows[MixIds.For(mix)])
                if (Attempt(row.LetterGrade, row.IsBroken, row.Score, row.RecordedDate) is { } best)
                    bests[row.ChartId] = best;
            all[mix] = _cache.Set(BestsCache(userId, mix), bests.AsReadOnly(), TimeSpan.FromHours(1));
        }

        return all;
    }

    public async Task DeleteAllForUser(Guid userId, MixEnum? mix = null,
        CancellationToken cancellationToken = default)
    {
        var mixId = mix == null ? (Guid?)null : MixIds.For(mix.Value);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<BestAttemptEntity>()
            .Where(b => b.UserId == userId && (mixId == null || b.MixId == mixId))
            .ExecuteDeleteAsync(cancellationToken);
        foreach (var kept in Enum.GetValues<MixEnum>()) _cache.Remove(BestsCache(userId, kept));
    }
}
