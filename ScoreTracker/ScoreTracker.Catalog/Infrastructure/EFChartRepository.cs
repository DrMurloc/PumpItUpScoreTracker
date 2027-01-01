using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.Pql;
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
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFChartRepository(IMemoryCache cache, IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
        _cache = cache;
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

    public async Task<Guid> CreateSong(Name name, Name koreanName, Uri imageUrl, SongType type, TimeSpan duration,
        Name songArtist,
        Bpm bpm,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var newSong = new SongEntity
        {
            Id = Guid.NewGuid(),
            ImagePath = imageUrl.ToString(),
            Name = name,
            Type = type.ToString(),
            Duration = duration,
            Artist = songArtist,
            MinBpm = bpm.Min,
            MaxBpm = bpm.Max
        };
        await database.Song.AddAsync(newSong, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await database.Set<SongNameLanguageEntity>().AddAsync(new SongNameLanguageEntity
        {
            CultureCode = "ko-KR",
            EnglishSongName = name.ToString(),
            SongName = koreanName.ToString()
        }, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        return newSong.Id;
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
            await database.Set<ChartVideoEntity>().AddAsync(new ChartVideoEntity
            {
                ChartId = id,
                ChannelName = channelName,
                VideoUrl = videoUrl.ToString()
            }, cancellationToken);
        }
        else
        {
            entity.VideoUrl = videoUrl.ToString();
            entity.ChannelName = channelName;
            if (isAnotherVideo) entity.SongStartsAt = null;
        }

        await database.SaveChangesAsync(cancellationToken);

        if (isAnotherVideo)
            await ApplyVideoRegistration(database, id, oldUrl, videoUrl.ToString(), cancellationToken);
    }

    private static async Task ApplyVideoRegistration(ChartAttemptDbContext database, Guid chartId,
        string? oldUrl, string newUrl, CancellationToken cancellationToken)
    {
        var songId = await database.Chart.Where(c => c.Id == chartId).Select(c => (Guid?)c.SongId)
            .FirstOrDefaultAsync(cancellationToken);
        if (songId == null) return;

        if (oldUrl != null)
        {
            var stranded = await (from v in database.Set<ChartVideoEntity>()
                join c in database.Chart on v.ChartId equals c.Id
                where v.VideoUrl == oldUrl && c.SongId == songId && v.ChartId != chartId && v.Side != null
                select v).ToArrayAsync(cancellationToken);
            foreach (var row in stranded) row.Side = null;
        }

        var groupRows = await (from v in database.Set<ChartVideoEntity>()
            join c in database.Chart on v.ChartId equals c.Id
            where v.VideoUrl == newUrl
            select new { Video = v, c.SongId, c.Type, c.Level }).ToArrayAsync(cancellationToken);
        var edited = groupRows.Single(r => r.Video.ChartId == chartId);
        edited.Video.Side = null;

        var songGroup = groupRows.Where(r => r.SongId == songId).ToArray();
        var levels = await PairLevels(database,
            songGroup.Select(r => (r.Video.ChartId, r.Level)).ToArray(), cancellationToken);
        var sides = VideoSideAssigner.DecideSides(
            songGroup.Select(r => new VideoChart(r.Video.ChartId, Enum.Parse<ChartType>(r.Type),
                levels[r.Video.ChartId])).ToArray(),
            groupRows.Length);
        foreach (var row in songGroup)
            if (sides.TryGetValue(row.Video.ChartId, out var side))
                row.Video.Side = side.ToString();

        await database.SaveChangesAsync(cancellationToken);
    }

    private static async Task<IReadOnlyDictionary<Guid, int>> PairLevels(ChartAttemptDbContext database,
        IReadOnlyCollection<(Guid ChartId, int BaseLevel)> charts, CancellationToken cancellationToken)
    {
        var result = charts.ToDictionary(c => c.ChartId, c => c.BaseLevel);
        if (charts.Count != 2) return result;
        var ids = charts.Select(c => c.ChartId).ToArray();
        var mixLevels = await database.ChartMix
            .Where(cm => ids.Contains(cm.ChartId))
            .Select(cm => new { cm.ChartId, cm.MixId, cm.Level })
            .ToArrayAsync(cancellationToken);
        foreach (var mixId in new[] { MixIds.Phoenix2, MixIds.Phoenix, MixIds.XX })
        {
            var onMix = mixLevels.Where(m => m.MixId == mixId).ToArray();
            if (onMix.Select(m => m.ChartId).Distinct().Count() != 2) continue;
            foreach (var m in onMix) result[m.ChartId] = m.Level;
            return result;
        }

        return result;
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

        var cache = await GetAllCharts(mix, cancellationToken);
        if (cache.TryGetValue(chartId, out var chart))
            cache[chartId] = chart with { Id = chartId, NoteCount = noteCount };
        _cache.Remove(MixLevelsCacheKey);
        _cache.Remove(PqlMix.CacheKey(mix));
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
        foreach (var mix in Enum.GetValues<MixEnum>())
        {
            _cache.Remove(ChartCacheKey(MixIds.For(mix), SeasonId.AllTime));
            _cache.Remove(PqlMix.CacheKey(mix));
        }

        _cache.Remove($"{nameof(EFChartRepository)}_{nameof(GetChartVideoInformation)}");
        _cache.Remove(MixLevelsCacheKey);
    }

    public async Task<IReadOnlySet<Guid>> GetKnownIds(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Chart.Where(c => ids.Contains(c.Id)).Select(c => c.Id).ToHashSetAsync(cancellationToken);
    }

    public async Task<Guid> CreateChart(MixEnum mix, Guid songId, ChartType type, DifficultyLevel level,
        Name channelName, Uri videoUrl, Name stepArtist, Guid? addedInVersionId = null,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var newChart = new ChartEntity
        {
            Id = Guid.NewGuid(),
            Level = level,
            SongId = songId,
            Type = type.ToString(),
            StepArtist = stepArtist,
            OriginalMixId = MixIds.For(mix),
            PlayerCount = type == ChartType.CoOp ? (int)level : 1
        };
        var newChartMix = new ChartMixEntity
        {
            ChartId = newChart.Id,
            Id = Guid.NewGuid(),
            Level = level,
            MixId = MixIds.For(mix),
            AddedInVersionId = addedInVersionId
        };
        var newChartVideo = new ChartVideoEntity
        {
            ChartId = newChart.Id,
            ChannelName = channelName,
            VideoUrl = videoUrl.ToString()
        };
        await database.Chart.AddAsync(newChart, cancellationToken);
        await database.ChartMix.AddAsync(newChartMix, cancellationToken);
        await database.Set<ChartVideoEntity>().AddAsync(newChartVideo, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await ApplyVideoRegistration(database, newChart.Id, null, newChartVideo.VideoUrl, cancellationToken);
        return newChart.Id;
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

    public async Task<IReadOnlyList<(Guid ChartId, MixEnum Mix, int Level, int? NoteCount, VersionStamp? AddedIn)>>
        GetChartMixLevels(CancellationToken cancellationToken = default)
    {
        return (await _cache.GetOrCreateAsync(MixLevelsCacheKey, async entry =>
        {
            entry.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromDays(14);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var rows = await (from cm in database.ChartMix
                    join v in database.Set<MixVersionEntity>() on cm.AddedInVersionId equals v.Id into versions
                    from v in versions.DefaultIfEmpty()
                    select new
                    {
                        cm.ChartId, cm.MixId, cm.Level, cm.NoteCount,
                        VersionName = v == null ? null : v.Name,
                        VersionDate = v == null ? null : v.ReleaseDate,
                        VersionOrder = v == null ? (int?)null : v.SortOrder
                    })
                .ToArrayAsync(cancellationToken);
            return (IReadOnlyList<(Guid, MixEnum, int, int?, VersionStamp?)>)rows
                .Select(r =>
                {
                    var mix = MixIds.ToEnum(r.MixId);
                    return (r.ChartId, mix, r.Level, r.NoteCount,
                        r.VersionName == null
                            ? null
                            : new VersionStamp(mix, r.VersionName, r.VersionDate, r.VersionOrder!.Value));
                })
                .ToArray();
        }))!;
    }

    internal static string ChartCacheKey(Guid mixId, SeasonId season)
    {
        return CacheKeys.Viewer(nameof(EFChartRepository), mixId, season, nameof(GetAllCharts));
    }

    private const string MixLevelsCacheKey = $"{nameof(EFChartRepository)}__ChartMixLevels";

    private Task<IDictionary<Guid, Chart>> GetAllCharts(MixEnum mix, CancellationToken cancellationToken)
    {
        return GetAllCharts(mix, SeasonId.AllTime, cancellationToken);
    }

    private async Task<IDictionary<Guid, Chart>> GetAllCharts(MixEnum mix, SeasonId season,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        if (!season.IsAllTime)
            return await _cache.GetOrCreateAsync<IDictionary<Guid, Chart>>(ChartCacheKey(mixId, season), async entry =>
            {
                entry.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromHours(1);
                var printed = await GetAllCharts(mix, SeasonId.AllTime, cancellationToken);
                await using var database = await _factory.CreateDbContextAsync(cancellationToken);
                var value = season.Value;
                var ratings = await database.Set<ChartSeasonEntity>()
                    .Where(r => r.SeasonId == value && r.MixId == mixId)
                    .ToDictionaryAsync(r => r.ChartId, r => r.Level, cancellationToken);
                return printed.ToDictionary(p => p.Key,
                    p => ratings.TryGetValue(p.Key, out var rating)
                        ? p.Value with { Level = DifficultyLevel.From(rating) }
                        : p.Value);
            }) ?? new Dictionary<Guid, Chart>();

        return await _cache.GetOrCreateAsync<IDictionary<Guid, Chart>>(ChartCacheKey(mixId, season), async entry =>
        {
            entry.AbsoluteExpiration = DateTimeOffset.Now + TimeSpan.FromDays(14);
            await using var database = await _factory.CreateDbContextAsync(cancellationToken);
            var firstHome = MixIds.For(ChartHome.DefaultMix);
            var rows = await (from cm in database.ChartMix
                    join c in database.Chart on cm.ChartId equals c.Id
                    join s in database.Song on c.SongId equals s.Id
                    join v in database.Set<MixVersionEntity>() on cm.AddedInVersionId equals v.Id into versions
                    from v in versions.DefaultIfEmpty()
                    join om in database.ChartMix on new { cm.ChartId, MixId = c.OriginalMixId } equals new { om.ChartId, om.MixId } into origins
                    from om in origins.DefaultIfEmpty()
                    join dv in database.Set<MixVersionEntity>() on om.AddedInVersionId equals dv.Id into debuts
                    from dv in debuts.DefaultIfEmpty()
                    join hm in database.ChartMix on new { cm.ChartId, MixId = firstHome } equals new { hm.ChartId, hm.MixId } into homes
                    from hm in homes.DefaultIfEmpty()
                    let home = hm ?? om
                    join sm in database.Set<SongMixEntity>() on new { cm.MixId, c.SongId } equals new { sm.MixId, sm.SongId } into songMixes
                    from sm in songMixes.DefaultIfEmpty()
                    where cm.MixId == mixId
                    select new
                    {
                        c.Id,
                        c.OriginalMixId,
                        SongName = s.Name,
                        SongType = s.Type,
                        s.ImagePath,
                        s.Duration,
                        s.Artist,
                        s.MinBpm,
                        s.MaxBpm,
                        ChartType = c.Type,
                        cm.Level,
                        c.StepArtist,
                        cm.NoteCount,
                        cm.LegacySlot,
                        cm.IsGhost,
                        c.PlayerCount,
                        VersionName = v == null ? null : v.Name,
                        VersionDate = v == null ? null : v.ReleaseDate,
                        VersionOrder = v == null ? (int?)null : v.SortOrder,
                        DebutVersionName = dv == null ? null : dv.Name,
                        DebutVersionDate = dv == null ? null : dv.ReleaseDate,
                        DebutVersionOrder = dv == null ? (int?)null : dv.SortOrder,
                        HomeMixId = home == null ? (Guid?)null : home.MixId,
                        HomeLevel = home == null ? (int?)null : home.Level,
                        HomeSlot = home == null ? null : home.LegacySlot,
                        Channel = sm == null ? null : sm.Channel
                    })
                .ToListAsync(cancellationToken);
            return rows.ToDictionary(r => r.Id, r => new Chart(r.Id, MixIds.ToEnum(r.OriginalMixId),
                new Song(r.SongName, Enum.Parse<SongType>(r.SongType), new Uri(r.ImagePath), r.Duration,
                    r.Artist ?? "Unknown",
                    Bpm.From(r.MinBpm, r.MaxBpm),
                    ChannelHelperMethods.TryParse(r.Channel, out var channel) ? channel : null),
                Enum.Parse<ChartType>(r.ChartType),
                r.Level, mix, r.StepArtist, r.NoteCount,
                LegacySlotHelperMethods.ToNullableLegacySlot(r.LegacySlot),
                r.PlayerCount,
                r.VersionName == null ? null : new VersionStamp(mix, r.VersionName, r.VersionDate, r.VersionOrder!.Value),
                r.DebutVersionName == null
                    ? null
                    : new VersionStamp(MixIds.ToEnum(r.OriginalMixId), r.DebutVersionName, r.DebutVersionDate,
                        r.DebutVersionOrder!.Value),
                r.IsGhost,
                r.HomeMixId == null
                    ? null
                    : new ChartHome(MixIds.ToEnum(r.HomeMixId.Value), r.HomeLevel!.Value, LegacySlotHelperMethods.ToNullableLegacySlot(r.HomeSlot))));
        });
    }
}
