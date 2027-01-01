using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFCatalogSongRepository(IDbContextFactory<ChartAttemptDbContext> factory) : ICatalogSongRepository
{
    private const string Korean = "ko-KR";
    private const int BetweenVersions = 10;

    public async Task<SongCatalog> GetAll(CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var songs = await database.Song.Select(song => new { song.Id, song.Name, song.Artist, song.ImagePath }).ToArrayAsync(cancellationToken);
        var names = await database.Set<SongNameLanguageEntity>().Where(name => name.CultureCode == Korean).Select(name => new { name.EnglishSongName, name.SongName }).ToArrayAsync(cancellationToken);
        var charts = (await (from place in database.ChartMix
            join chart in database.Chart on place.ChartId equals chart.Id
            join version in database.Set<MixVersionEntity>() on place.AddedInVersionId equals version.Id into versions
            from version in versions.DefaultIfEmpty()
            select new { chart.SongId, chart.Id, place.MixId, chart.Type, place.Level, place.IsGhost, AddedIn = (string?)version.Name }).ToArrayAsync(cancellationToken)).ToLookup(chart => chart.SongId);
        return new SongCatalog(songs.Select(song => new CatalogSong(song.Id, song.Name, song.Artist, charts[song.Id].Where(chart => MixIds.IsKnown(chart.MixId))
                .Select(chart => new CatalogChart(chart.Id, MixIds.ToEnum(chart.MixId), new UpdateChart(Enum.Parse<ChartType>(chart.Type), chart.Level), chart.IsGhost) { AddedIn = chart.AddedIn }).ToArray())
                { Jacket = Uri.TryCreate(song.ImagePath, UriKind.Absolute, out var jacket) ? jacket : null }).ToArray(),
            names.Select(name => (name.EnglishSongName, name.SongName)).ToArray());
    }

    public async Task<Guid?> Add(MixEnum mix, string version, DateOnly? day, SongToAdd song, CancellationToken cancellationToken)
    {
        if (song.Charts.Count == 0) throw new InvalidOperationException("It has no chart.");
        if (song.Charts.GroupBy(chart => (chart.Type, chart.Level)).FirstOrDefault(same => same.Count() > 1)?.Key is { } twice) throw new InvalidOperationException($"It has {twice.Type.GetShortHand()}{twice.Level} twice.");
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await using var whole = await database.Database.BeginTransactionAsync(cancellationToken);
        await OneAtATime(database, cancellationToken);

        var (mixId, name) = (MixIds.For(mix), song.Name.ToString());
        var there = await (from place in database.ChartMix
            join chart in database.Chart on place.ChartId equals chart.Id
            join each in database.Song on chart.SongId equals each.Id
            where place.MixId == mixId && !place.IsGhost && (each.Id == song.Joins || each.Name == name)
            select new { chart.SongId, chart.Type, place.Level }).ToArrayAsync(cancellationToken);
        var charts = song.IsPartlyIn ? song.Charts.Where(chart => !there.Any(each => each.SongId == song.Joins && each.Type == chart.Type.ToString() && each.Level == chart.Level)).ToArray() : song.Charts;
        if (charts.Count == 0 || there.Length > 0 && !song.IsPartlyIn) return null;

        var id = song switch { { Joins: null } => await New(database, song, mixId, cancellationToken), { IsPartlyIn: true, Joins: { } known } => known, { Joins: { } known } => await Joined(database, known, song, mixId, cancellationToken) };
        var addedIn = await VersionOf(database, mixId, version.Trim(), day, cancellationToken);
        var videos = await AddCharts(database, id, mixId, addedIn, charts, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await VideoRegistration.Register(database, id, videos, cancellationToken);
        await whole.CommitAsync(cancellationToken);
        return id;
    }

    public async Task<int> AddGhosts(MixEnum mix, IReadOnlyCollection<(Guid Chart, int Level)> charts, CancellationToken cancellationToken)
    {
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await using var whole = await database.Database.BeginTransactionAsync(cancellationToken);
        await OneAtATime(database, cancellationToken);
        var (mixId, ids) = (MixIds.For(mix), charts.Select(chart => chart.Chart).ToArray());
        var there = await database.ChartMix.Where(place => place.MixId == mixId && ids.Contains(place.ChartId)).Select(place => place.ChartId).ToArrayAsync(cancellationToken);
        var missing = charts.Where(chart => !there.Contains(chart.Chart)).ToArray();
        database.AddRange(missing.Select(chart => new ChartMixEntity { Id = Guid.NewGuid(), ChartId = chart.Chart, MixId = mixId, Level = chart.Level, IsGhost = true }));
        await database.SaveChangesAsync(cancellationToken);
        await whole.CommitAsync(cancellationToken);
        return missing.Length;
    }

    private static Task OneAtATime(ChartAttemptDbContext database, CancellationToken cancellationToken)
    {
        return database.Database.ExecuteSqlAsync($"EXEC sp_getapplock @Resource = 'scores.Song', @LockMode = 'Exclusive'", cancellationToken);
    }

    private static async Task<Guid> New(ChartAttemptDbContext database, SongToAdd song, Guid mixId, CancellationToken cancellationToken)
    {
        var entity = new SongEntity { Id = Guid.NewGuid(), Name = song.Name, Artist = song.Artist, Type = song.Type.ToString(), Duration = song.Length, MinBpm = song.Bpm.Min, MaxBpm = song.Bpm.Max, ImagePath = song.Jacket.ToString() };
        database.Add(entity);
        if (song.Channel is { } channel) database.Add(new SongMixEntity { SongId = entity.Id, MixId = mixId, Channel = channel.ToString() });
        await WriteKoreanName(database, song, song.Name, cancellationToken);
        return entity.Id;
    }

    private static async Task<Guid> Joined(ChartAttemptDbContext database, Guid id, SongToAdd song, Guid mixId, CancellationToken cancellationToken)
    {
        var entity = await database.Song.SingleOrDefaultAsync(each => each.Id == id, cancellationToken) ?? throw new InvalidOperationException($"{song.Name} isn’t in the catalog any more.");
        if (entity.Duration == TimeSpan.Zero) entity.Duration = song.Length;
        if (entity is { MinBpm: null, MaxBpm: null }) (entity.MinBpm, entity.MaxBpm) = (song.Bpm.Min, song.Bpm.Max);
        if (song.Channel is { } channel && !await database.Set<SongMixEntity>().AnyAsync(row => row.SongId == id && row.MixId == mixId, cancellationToken)) database.Add(new SongMixEntity { SongId = id, MixId = mixId, Channel = channel.ToString() });
        await WriteKoreanName(database, song, entity.Name, cancellationToken);
        entity.Name = song.Name;
        return id;
    }

    private static async Task WriteKoreanName(ChartAttemptDbContext database, SongToAdd song, string knownAs, CancellationToken cancellationToken)
    {
        var (name, korean) = (song.Name.ToString(), song.KoreanName.ToString());
        var rows = await database.Set<SongNameLanguageEntity>().Where(row => row.EnglishSongName == knownAs || row.EnglishSongName == name || row.CultureCode == Korean && row.SongName == korean)
            .Select(row => new { Row = row, IsItsOwn = row.EnglishSongName == knownAs || row.EnglishSongName == name }).ToArrayAsync(cancellationToken);
        if (rows.Where(each => !each.IsItsOwn).Select(each => each.Row.EnglishSongName).ToArray() is { Length: > 0 } others) throw new InvalidOperationException($"Its Korean name, {korean}, is also that of {string.Join(", ", others)}.");
        foreach (var each in rows) each.Row.EnglishSongName = name;
        if (rows.FirstOrDefault(each => each.Row.CultureCode == Korean) is { } there) there.Row.SongName = korean;
        else database.Add(new SongNameLanguageEntity { EnglishSongName = name, CultureCode = Korean, SongName = korean });
    }

    private static async Task<Guid> VersionOf(ChartAttemptDbContext database, Guid mixId, string name, DateOnly? day, CancellationToken cancellationToken)
    {
        var versions = await database.Set<MixVersionEntity>().Where(version => version.MixId == mixId).Select(version => new { version.Id, version.Name, version.SortOrder }).ToArrayAsync(cancellationToken);
        if (versions.FirstOrDefault(version => version.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } known) return known.Id;
        var made = new MixVersionEntity { Id = Guid.NewGuid(), MixId = mixId, Name = name, ReleaseDate = day, SortOrder = versions.Select(version => version.SortOrder).DefaultIfEmpty().Max() + BetweenVersions };
        database.Add(made);
        return made.Id;
    }

    private static async Task<IReadOnlyCollection<ChartVideoEntity>> AddCharts(ChartAttemptDbContext database, Guid songId, Guid mixId, Guid addedIn, IReadOnlyList<ChartToAdd> charts, CancellationToken cancellationToken)
    {
        var ids = charts.Select(chart => chart.Joins).OfType<Guid>().ToArray();
        var known = ids.Length == 0 ? [] : await database.Chart.Where(chart => ids.Contains(chart.Id) && chart.SongId == songId && !database.ChartMix.Any(place => place.ChartId == chart.Id && place.MixId == mixId)).ToDictionaryAsync(chart => chart.Id, cancellationToken);
        var filmed = ids.Length == 0 ? [] : await database.Set<ChartVideoEntity>().Where(video => ids.Contains(video.ChartId)).Select(video => video.ChartId).ToArrayAsync(cancellationToken);
        var videos = new List<ChartVideoEntity>();
        foreach (var chart in charts)
        {
            var entity = chart.Joins is not { } joins ? null : known.Remove(joins, out var there) && there.Type == chart.Type.ToString() ? there : throw new InvalidOperationException($"Its {chart.Type.GetShortHand()}{chart.Level} can’t join the chart it was paired with any more.");
            if (entity == null)
            {
                entity = new ChartEntity { Id = Guid.NewGuid(), SongId = songId, Type = chart.Type.ToString(), Level = chart.Level, OriginalMixId = mixId, PlayerCount = chart.Type == ChartType.CoOp ? chart.Level : 1 };
                database.Add(entity);
            }

            entity.StepArtist ??= chart.StepArtist;
            database.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = entity.Id, MixId = mixId, Level = chart.Level, AddedInVersionId = addedIn });
            if (chart.Video is not { } video || filmed.Contains(entity.Id)) continue;
            videos.Add(new ChartVideoEntity { ChartId = entity.Id, VideoUrl = video.Address.ToString(), ChannelName = video.Channel });
        }

        database.AddRange(videos);
        return videos;
    }
}
