using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFChartRepository : IChartRepository
{
    private readonly IMemoryCache _cache;
    private readonly ChartCatalogKeeper _catalog;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFChartRepository(IMemoryCache cache, IDbContextFactory<ChartAttemptDbContext> factory,
        ChartCatalogKeeper catalog)
    {
        _factory = factory;
        _cache = cache;
        _catalog = catalog;
    }

    public Task<ChartCatalog> GetCatalog(CancellationToken cancellationToken = default)
    {
        return _catalog.Get(cancellationToken);
    }

    public async Task<IEnumerable<Name>> GetSongNames(MixEnum mix, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        return (await (from cm in database.ChartMix
            join c in database.Chart on cm.ChartId equals c.Id
            join s in database.Song on c.SongId equals s.Id
            where cm.MixId == mixId
            select s.Name).Distinct().ToArrayAsync(cancellationToken)).Select(Name.From);
    }

    public async Task<Chart> GetChart(MixEnum mix, Guid chartId, CancellationToken cancellationToken = default)
    {
        var charts = await GetAllCharts(mix, cancellationToken);
        return charts[chartId];
    }


    public async Task<IEnumerable<Chart>> GetChartsForSong(MixEnum mix, Name songName,
        CancellationToken cancellationToken = default)
    {
        var charts = await GetAllCharts(mix, cancellationToken);
        return charts.Values.Where(c => c.Song.Name == songName);
    }


    public Task<IEnumerable<Chart>> GetCoOpCharts(MixEnum mix, CancellationToken cancellationToken = default)
    {
        return GetCharts(mix, type: ChartType.CoOp, cancellationToken: cancellationToken);
    }

    private const string VideoCacheKey = $"{nameof(EFChartRepository)}_{nameof(GetChartVideoInformation)}";

    public async Task<IEnumerable<ChartVideoInformation>> GetChartVideoInformation(
        IEnumerable<Guid>? chartIds = default, CancellationToken cancellationToken = default)
    {
        if (!_cache.TryGetValue<IDictionary<Guid, ChartVideoInformation>>(VideoCacheKey, out var chartVideos)
            || chartVideos == null)
        {
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await database.Set<ChartVideoEntity>()
                .Select(v => new { v.ChartId, v.VideoUrl, v.ChannelName, v.Side, v.SongStartsAt })
                .ToArrayAsync(cancellationToken);
            var chartsOnUrl = rows.GroupBy(r => r.VideoUrl, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
            chartVideos = rows.ToDictionary(r => r.ChartId, r =>
            {
                var side = r.Side != null && Enum.TryParse<VideoSide>(r.Side, true, out var parsed)
                    ? parsed
                    : default(VideoSide?);
                var partner = side != null && chartsOnUrl[r.VideoUrl].Length == 2
                    ? chartsOnUrl[r.VideoUrl].Single(o => o.ChartId != r.ChartId).ChartId
                    : default(Guid?);
                return new ChartVideoInformation(r.ChartId, new Uri(r.VideoUrl), r.ChannelName, side, partner,
                    r.SongStartsAt);
            });

            if (chartVideos.Count > 0)
                _cache.Set(VideoCacheKey, chartVideos, new MemoryCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(14)
                });
        }

        return chartIds != null
            ? chartIds.Where(id => chartVideos.ContainsKey(id)).Select(id => chartVideos[id])
            : chartVideos.Values;
    }

    public async Task SetChartVideo(Guid id, Uri videoUrl, Name channelName,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<ChartVideoEntity>().FirstOrDefaultAsync(c => c.ChartId == id, cancellationToken);
        var oldUrl = entity?.VideoUrl;
        var isAnotherVideo = !string.Equals(oldUrl, videoUrl.ToString(), StringComparison.Ordinal);
        if (entity == null)
        {
            entity = new ChartVideoEntity
            {
                ChartId = id,
                ChannelName = channelName,
                VideoUrl = videoUrl.ToString()
            };
            await database.Set<ChartVideoEntity>().AddAsync(entity, cancellationToken);
        }
        else
        {
            entity.VideoUrl = videoUrl.ToString();
            entity.ChannelName = channelName;
            if (isAnotherVideo) entity.SongStartsAt = null;
        }

        await database.SaveChangesAsync(cancellationToken);

        if (isAnotherVideo) await Register(database, entity, oldUrl, cancellationToken);
    }

    private static async Task Register(ChartAttemptDbContext database, ChartVideoEntity video, string? oldUrl, CancellationToken cancellationToken)
    {
        var songId = await database.Chart.Where(c => c.Id == video.ChartId).Select(c => (Guid?)c.SongId)
            .FirstOrDefaultAsync(cancellationToken);
        if (songId == null) return;

        if (oldUrl != null)
        {
            var stranded = await (from v in database.Set<ChartVideoEntity>()
                join c in database.Chart on v.ChartId equals c.Id
                where v.VideoUrl == oldUrl && c.SongId == songId && v.ChartId != video.ChartId && v.Side != null
                select v).ToArrayAsync(cancellationToken);
            foreach (var row in stranded) row.Side = null;
        }

        await VideoRegistration.Register(database, songId.Value, [video], cancellationToken);
    }

    public async Task UpdateSong(Name songName, Bpm bpm, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var nameString = songName.ToString();
        var song = await database.Song.SingleAsync(s => s.Name == nameString, cancellationToken);
        song.MinBpm = bpm.Min;
        song.MaxBpm = bpm.Max;
        await database.SaveChangesAsync(cancellationToken);
        ClearCache();
    }

    public async Task UpdateChart(Guid chartId, Name stepArtist,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var chart = await database.Chart.SingleAsync(c => c.Id == chartId, cancellationToken);
        chart.StepArtist = stepArtist;


        await database.SaveChangesAsync(cancellationToken);

        ClearCache();
    }

    public async Task UpdateNoteCount(MixEnum mix, Guid chartId, int noteCount,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        var entity =
            await database.ChartMix.FirstOrDefaultAsync(c => c.ChartId == chartId && c.MixId == mixId,
                cancellationToken);
        if (entity == null) return;
        entity.NoteCount = noteCount;
        await database.SaveChangesAsync(cancellationToken);

        _catalog.Learn(mix, chartId, noteCount);
    }


    public async Task SetSongCultureName(Name englishSongName, Name cultureCode, Name songName,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var englishString = englishSongName.ToString();
        var cultureString = cultureCode.ToString();
        var entity = await database.Set<SongNameLanguageEntity>().FirstOrDefaultAsync(
            n => n.CultureCode == cultureString && n.EnglishSongName == englishString, cancellationToken);
        if (entity == null)
            await database.Set<SongNameLanguageEntity>().AddAsync(new SongNameLanguageEntity
            {
                CultureCode = cultureCode,
                EnglishSongName = englishSongName,
                SongName = songName
            }, cancellationToken);
        else
            entity.SongName = songName;
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateChartLetterDifficulties(IEnumerable<ChartLetterGradeDifficulty> difficulties,
        CancellationToken cancellationToken = default)
    {
        var models = difficulties.ToArray();
        var chartIds = models.Select(c => c.ChartId).Distinct().ToArray();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);

        var entities = (await database.ChartLetterDifficulty.Where(c => chartIds.Contains(c.ChartId))
                .ToArrayAsync(cancellationToken))
            .ToDictionary(e => (e.ChartId, Enum.Parse<ParagonLevel>(e.LetterGrade)));
        var toAdd = new List<ChartLetterDifficultyEntity>();
        foreach (var model in models)
        foreach (var letter in model.Percentiles.Keys)
            if (entities.ContainsKey((model.ChartId, letter)))
            {
                entities[(model.ChartId, letter)].Percentile = model.Percentiles[letter];
                entities[(model.ChartId, letter)].WeightedSum = model.WeightedSum[letter];
            }
            else
            {
                toAdd.Add(new ChartLetterDifficultyEntity
                {
                    ChartId = model.ChartId,
                    LetterGrade = letter.ToString(),
                    Percentile = model.Percentiles[letter],
                    WeightedSum = model.WeightedSum[letter]
                });
            }

        await database.AddRangeAsync(toAdd, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IEnumerable<ChartLetterGradeDifficulty>> GetChartLetterGradeDifficulties(
        IEnumerable<Guid>? chartIds = null, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var charts = database.ChartLetterDifficulty.AsQueryable();
        if (chartIds != null) charts = charts.Where(c => chartIds.Contains(c.ChartId));

        return (await charts.ToArrayAsync(cancellationToken))
            .GroupBy(e => e.ChartId)
            .ToDictionary(e => e.Key, e => e.ToArray())
            .Select(kv => new ChartLetterGradeDifficulty(kv.Key,
                kv.Value.ToDictionary(e => Enum.Parse<ParagonLevel>(e.LetterGrade), e => e.Percentile),
                kv.Value.ToDictionary(e => Enum.Parse<ParagonLevel>(e.LetterGrade), e => e.WeightedSum)))
            .ToArray();
    }

    public async Task<IDictionary<Name, Name>> GetEnglishLookup(Name cultureCode, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync($"{nameof(EFChartRepository)}__SongNames__{cultureCode}__Reverse",
            async o =>
            {
                o.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromHours(24);
                return (await GetSongNames(cultureCode, cancellationToken)).ToDictionary(kv => kv.Value, kv => kv.Key);
            });
    }

    public async Task<IDictionary<Name, Name>> GetSongNames(Name cultureCode,
        CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync($"{nameof(EFChartRepository)}__SongNames__{cultureCode}", async o =>
        {
            o.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromHours(24);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var cultureString = cultureCode.ToString();
            return (await database.Set<SongNameLanguageEntity>().Where(s => s.CultureCode == cultureString)
                    .ToArrayAsync(cancellationToken)).Select(e => (Name.From(e.EnglishSongName), Name.From(e.SongName)))
                .ToDictionary(e => e.Item1, e => e.Item2);
        });
    }

    public async Task UpdateSongImage(Name songName, Uri newImage, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var nameString = songName.ToString();
        var song = await database.Song.SingleAsync(s => s.Name == nameString, cancellationToken);
        song.ImagePath = newImage.ToString();
        await database.SaveChangesAsync(cancellationToken);
        ClearCache();
    }


    public void ClearCache()
    {
        _catalog.Forget();
        _cache.Remove(VideoCacheKey);
    }

    public async Task<IReadOnlySet<Guid>> GetKnownIds(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Chart.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToHashSetAsync(cancellationToken);
    }

    public async Task<IEnumerable<Chart>> GetCharts(MixEnum mix, DifficultyLevel? level = null,
        ChartType? type = null,
        IEnumerable<Guid>? chartIds = null,
        CancellationToken cancellationToken = default)
    {
        var charts = await GetChartsWithGhosts(mix, level, type, cancellationToken);
        if (chartIds == null) return charts.Where(c => !c.IsGhost);

        var chartIdsArray = chartIds.ToArray();
        return charts.Where(c => chartIdsArray.Contains(c.Id));
    }

    public async Task<IEnumerable<Chart>> GetChartsWithGhosts(MixEnum mix, DifficultyLevel? level = null,
        ChartType? type = null, CancellationToken cancellationToken = default)
    {
        var result =
            (await GetAllCharts(mix, cancellationToken)).Values.AsEnumerable();
        if (level != null)
        {
            var levelInt = (int)level.Value;
            result = result.Where(c => c.Level == levelInt);
        }

        if (type != null)
        {
            var typeString = type.Value.ToString();
            result = result.Where(c => c.Type.ToString() == typeString);
        }

        return result;
    }

    public async Task<IEnumerable<Chart>> GetCharts(MixEnum mix, SeasonId season, DifficultyLevel? level = null,
        ChartType? type = null, IEnumerable<Guid>? chartIds = null, CancellationToken cancellationToken = default)
    {
        var printed = await GetCharts(mix, level, type, chartIds, cancellationToken);
        if (season.IsAllTime) return printed;
        var rated = await GetAllCharts(mix, season, cancellationToken);
        return printed.Select(c => rated.TryGetValue(c.Id, out var chart) ? chart : c).ToArray();
    }

    private async Task<IReadOnlyDictionary<Guid, Chart>> GetAllCharts(MixEnum mix, CancellationToken cancellationToken)
    {
        return (await GetCatalog(cancellationToken)).In(mix);
    }

    private async Task<IReadOnlyDictionary<Guid, Chart>> GetAllCharts(MixEnum mix, SeasonId season,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        return (await _cache.GetOrCreateAsync(CacheKeys.Viewer(nameof(EFChartRepository), mixId, season, nameof(GetAllCharts)), async entry =>
        {
            entry.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromHours(1);
            var printed = await GetAllCharts(mix, cancellationToken);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var value = season.Value;
            var ratings = await database.Set<ChartSeasonEntity>()
                .Where(r => r.SeasonId == value && r.MixId == mixId)
                .ToDictionaryAsync(r => r.ChartId, r => r.Level, cancellationToken);
            return (IReadOnlyDictionary<Guid, Chart>)printed.ToDictionary(p => p.Key,
                p => ratings.TryGetValue(p.Key, out var rating)
                    ? p.Value with { Level = DifficultyLevel.From(rating) }
                    : p.Value);
        }))!;
    }
}
