using Microsoft.EntityFrameworkCore;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class AddSongTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly Uri Jacket = new("https://piugame.com/data/song_img2/aaaa.png");

    private readonly TestDataSeeder _seed = new(fixture.DbContextFactory);
    private TheSite _site = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise }) await _seed.EnsureMixAsync(MixIds.For(mix));
        await _seed.SeedMixVersionAsync(MixIds.Phoenix2, "1.04.0", new DateOnly(2026, 12, 23), 50);
        _site = new TheSite(fixture);
        Mock.Get(_site.Get<IFileUploadClient>()).Setup(files => files.CopyFromSource(Jacket, It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Uri _, string path, CancellationToken _) => new Uri($"https://piuimages.arroweclip.se/{path}"));
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private static SongToAdd Song(string name = "Skyfall", string korean = "스카이폴", params ChartToAdd[] charts) => new(name, korean, "PIKASONIC", SongType.Arcade, Bpm.From(174.5m, 175), TimeSpan.FromSeconds(130), Jacket, charts) { Channel = Channel.Xross };

    private static ChartToAdd Chart(ChartType type, int level, string? video, string? stepArtist = "SUNNY", string channel = "PUMP IT UP Official", Guid? joins = null)
    {
        return new ChartToAdd(type, level) { StepArtist = stepArtist, Joins = joins, Video = video == null ? null : new VideoToAdd(new Uri($"https://www.youtube.com/embed/{video}"), channel) };
    }

    private Task<SongAdded?> AddAsync(SongToAdd song, string version = "1.05.0") => _site.Send(new AddSongCommand(MixEnum.Phoenix2, version, new DateOnly(2027, 1, 27), song));

    private async Task<(Guid Song, IReadOnlyDictionary<int, Guid> Singles)> GivenOnAsync(MixEnum mix, string name, string? korean, params int[] singles)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var song = database.Song.Add(new SongEntity { Id = Guid.NewGuid(), Name = name, Artist = "RISH feat.Choko", ImagePath = "https://piuimages.arroweclip.se/songs/Bamboo.png" }).Entity;
        if (korean != null) database.Add(new SongNameLanguageEntity { EnglishSongName = name, CultureCode = "ko-KR", SongName = korean });
        var charts = new Dictionary<int, Guid>();
        foreach (var level in singles)
        {
            var chart = database.Chart.Add(new ChartEntity { Id = Guid.NewGuid(), SongId = song.Id, OriginalMixId = MixIds.For(mix), Level = level, Type = "Single" }).Entity;
            database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = chart.Id, MixId = MixIds.For(mix), Level = level, NoteCount = 100 * level });
            charts[level] = chart.Id;
        }

        await database.SaveChangesAsync();
        return (song.Id, charts);
    }

    private async Task<(Guid Id, string Said)[]> ChartsOfAsync(Guid song)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var rows = await (from place in database.ChartMix
            join chart in database.Chart on place.ChartId equals chart.Id
            join version in database.Set<MixVersionEntity>() on place.AddedInVersionId equals version.Id
            join video in database.Set<ChartVideoEntity>() on chart.Id equals video.ChartId into videos
            from video in videos.DefaultIfEmpty()
            where chart.SongId == song && place.MixId == MixIds.Phoenix2
            orderby chart.Type descending, place.Level
            select new { Chart = chart, place.Level, place.NoteCount, place.IsGhost, Version = version.Name, Video = video }).ToArrayAsync();
        return rows.Select(row => (row.Chart.Id,
            $"{row.Chart.Type}{row.Level} {row.Chart.StepArtist ?? "-"} x{row.Chart.PlayerCount} from {MixIds.ToEnum(row.Chart.OriginalMixId)}{row.Chart.Level} in {row.Version}{row.NoteCount}{(row.IsGhost ? " ghost" : "")} {row.Video?.VideoUrl[^4..] ?? "-"} {row.Video?.ChannelName ?? "-"} {row.Video?.Side ?? "-"}")).ToArray();
    }

    [Fact]
    [Trait("Verifies", "BULKADD-008")]
    [Trait("Verifies", "BULKADD-011")]
    [Trait("Verifies", "CHANNEL-004")]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "VIDEO-007")]
    public async Task ANewSongGoesInWithAllOfIt()
    {
        var added = await AddAsync(Song(charts: [Chart(ChartType.Single, 16, "one1"), Chart(ChartType.Single, 11, "one1"), Chart(ChartType.Single, 20, "two2"), Chart(ChartType.Double, 22, null, null), Chart(ChartType.CoOp, 2, "coop", "SUNNY", "네브시스터NEVSISTER")]));

        Assert.True(added!.HasItsJacketHere);
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var song = await database.Song.SingleAsync();
        Assert.Equal((added.Id, "Skyfall", "PIKASONIC", "Arcade", TimeSpan.FromSeconds(130), 174.5m, 175m, "https://piuimages.arroweclip.se/songs/Skyfall.png"), (song.Id, song.Name, song.Artist, song.Type, song.Duration, song.MinBpm, song.MaxBpm, song.ImagePath));
        var korean = await database.Set<SongNameLanguageEntity>().SingleAsync();
        Assert.Equal(("Skyfall", "ko-KR", "스카이폴"), (korean.EnglishSongName, korean.CultureCode, korean.SongName));
        var channel = await database.Set<SongMixEntity>().SingleAsync();
        Assert.Equal((song.Id, MixIds.Phoenix2, "Xross"), (channel.SongId, channel.MixId, channel.Channel));
        var version = await database.Set<MixVersionEntity>().SingleAsync(each => each.Name == "1.05.0");
        Assert.Equal((MixIds.Phoenix2, new DateOnly(2027, 1, 27), 60), (version.MixId, version.ReleaseDate!.Value, version.SortOrder));
        Assert.Equal(
        [
            "Single11 SUNNY x1 from Phoenix211 in 1.05.0 one1 PUMP IT UP Official Left", "Single16 SUNNY x1 from Phoenix216 in 1.05.0 one1 PUMP IT UP Official Right", "Single20 SUNNY x1 from Phoenix220 in 1.05.0 two2 PUMP IT UP Official -",
            "Double22 - x1 from Phoenix222 in 1.05.0 - - -", "CoOp2 SUNNY x2 from Phoenix22 in 1.05.0 coop 네브시스터NEVSISTER -"
        ], (await ChartsOfAsync(song.Id)).Select(chart => chart.Said));
    }

    [Fact]
    [Trait("Verifies", "BULKADD-010")]
    public async Task AVersionThatIsThereStaysAsItIs()
    {
        await AddAsync(Song(charts: Chart(ChartType.Single, 17, "one1")), "1.04.0");

        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(("1.04.0", new DateOnly(2026, 12, 23)), ((await database.Set<MixVersionEntity>().SingleAsync()).Name, (await database.Set<MixVersionEntity>().SingleAsync()).ReleaseDate!.Value));
    }

    [Theory]
    [Trait("Verifies", "BULKADD-017")]
    [Trait("Verifies", "PATCH-009")]
    [InlineData("its last chart", false)]
    [InlineData("its last chart", true)]
    [InlineData("its Korean name", false)]
    [InlineData("its Korean name", true)]
    [InlineData("its video", false)]
    [InlineData("its video", true)]
    public async Task ASongThatFailsLeavesNothingBehind(string at, bool joins)
    {
        var (rise, singles) = await GivenOnAsync(MixEnum.Rise, "SKYFALL", "옛 이름", 17);
        var song = Song(korean: at == "its Korean name" ? new string('가', 129) : "스카이폴", charts:
        [
            Chart(ChartType.Single, 17, "one1", joins: joins ? singles[17] : null), Chart(ChartType.Double, 20, "two2", channel: at == "its video" ? new string('c', 31) : "PUMP IT UP Official"), Chart(ChartType.Double, 23, "last", at == "its last chart" ? new string('s', 129) : "SUNNY")
        ]) with { Joins = joins ? rise : null };
        var before = await EveryTable.Of(fixture);

        await Assert.ThrowsAsync<DbUpdateException>(() => AddAsync(song));

        Assert.Equal(before, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "BULKADD-018")]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASongThatIsInStaysAsItIsAlsoWhenTwoPressesComeAtOnce()
    {
        var song = Song(charts: [Chart(ChartType.Single, 11, "one1"), Chart(ChartType.Single, 16, "one1")]);

        var both = await Task.WhenAll(AddAsync(song), AddAsync(song));
        Assert.Single(both, added => added != null);
        var before = await EveryTable.Of(fixture);

        Assert.Null(await AddAsync(song with { KoreanName = "다른 이름", Charts = [Chart(ChartType.Double, 20, "two2")] }));
        Assert.Equal(before, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASongFromRiseKeepsItsChartsAndItsScoresAndGetsOnlyWhatItLacks()
    {
        var (rise, singles) = await GivenOnAsync(MixEnum.Rise, "Reincarnate in \"A\"", "옛 이름", 4, 11, 17);
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Chart.Where(chart => chart.Id == singles[17]).ExecuteUpdateAsync(chart => chart.SetProperty(each => each.StepArtist, "refos"));
            database.Add(new ChartVideoEntity { ChartId = singles[17], VideoUrl = "https://www.youtube.com/embed/rise", ChannelName = "Somebody" });
            await database.SaveChangesAsync();
        }

        var player = await _seed.SeedUserAsync();
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
            await database.Database.ExecuteSqlAsync($"INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, RecordedDate, Score, IsBroken) VALUES (NEWID(), {player}, {singles[11]}, {MixIds.For(MixEnum.Rise)}, SYSDATETIMEOFFSET(), 991234, 0)");
        var before = await EveryTable.Of(fixture);

        var added = await AddAsync(Song("Reincarnate in “A”", "리인카네이트 인 “A”", Chart(ChartType.Single, 11, "one1", joins: singles[11]), Chart(ChartType.Single, 18, "one1", joins: singles[17]), Chart(ChartType.Single, 22, "two2"), Chart(ChartType.Double, 19, "two2")) with { Joins = rise });

        Assert.Equal(rise, added!.Id);
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            var song = await database.Song.SingleAsync();
            Assert.Equal(("Reincarnate in “A”", "RISH feat.Choko", "https://piuimages.arroweclip.se/songs/Bamboo.png", TimeSpan.FromSeconds(130), 174.5m, 175m), (song.Name, song.Artist, song.ImagePath, song.Duration, song.MinBpm, song.MaxBpm));
            var korean = await database.Set<SongNameLanguageEntity>().SingleAsync();
            Assert.Equal(("Reincarnate in “A”", "리인카네이트 인 “A”"), (korean.EnglishSongName, korean.SongName));
            Assert.Equal("Xross", (await database.Set<SongMixEntity>().SingleAsync()).Channel);
        }

        var charts = await ChartsOfAsync(rise);
        Assert.Equal(
        [
            "Single11 SUNNY x1 from Rise11 in 1.05.0 one1 PUMP IT UP Official -", "Single18 refos x1 from Rise17 in 1.05.0 rise Somebody -", "Single22 SUNNY x1 from Phoenix222 in 1.05.0 two2 PUMP IT UP Official -", "Double19 SUNNY x1 from Phoenix219 in 1.05.0 two2 PUMP IT UP Official -"
        ], charts.Select(chart => chart.Said));
        Assert.Equal([singles[11], singles[17]], charts.Take(2).Select(chart => chart.Id));
        var after = await EveryTable.Of(fixture);
        string[] written = ["Song", "SongNameLanguage", "SongMix", "Chart", "ChartMix", "ChartVideo", "MixVersion"];
        Assert.Equal(written.Select(table => $"[scores].[{table}]").Order(), after.Where(table => before[table.Key] != table.Value).Select(table => table.Key).Order());
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task WhatASongFromRiseHasAlreadyStaysAsItIs()
    {
        var (rise, singles) = await GivenOnAsync(MixEnum.Rise, "Bamboo", "뱀부", 11, 17);
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.Song.ExecuteUpdateAsync(song => song.SetProperty(each => each.Duration, TimeSpan.FromSeconds(99)).SetProperty(each => each.MinBpm, 100).SetProperty(each => each.MaxBpm, 200));
            database.Add(new SongMixEntity { SongId = rise, MixId = MixIds.Phoenix2, Channel = "WorldMusic" });
            database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = database.Chart.Add(new ChartEntity { Id = Guid.NewGuid(), SongId = rise, Type = "HalfDouble", Level = 18, OriginalMixId = MixIds.For(MixEnum.Rise) }).Entity.Id, MixId = MixIds.Phoenix2, Level = 18, IsGhost = true });
            await database.SaveChangesAsync();
        }

        await AddAsync(Song("Bamboo", "뱀부", Chart(ChartType.Single, 11, "one1", joins: singles[11]), Chart(ChartType.Single, 17, "one1", joins: singles[17])) with { Joins = rise });

        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            var song = await database.Song.SingleAsync();
            Assert.Equal((TimeSpan.FromSeconds(99), 100m, 200m, "WorldMusic"), (song.Duration, song.MinBpm, song.MaxBpm, (await database.Set<SongMixEntity>().SingleAsync()).Channel));
        }

        Assert.Equal(["Left", "Right"], (await ChartsOfAsync(rise)).Select(chart => chart.Said.Split(' ')[^1]));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task AKoreanNameAnotherSongHasStopsTheSong()
    {
        await GivenOnAsync(MixEnum.Phoenix, "Sky Is Falling", "스카이폴", 17);
        var before = await EveryTable.Of(fixture);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => AddAsync(Song(charts: Chart(ChartType.Single, 17, "one1"))));

        Assert.Equal("Its Korean name, 스카이폴, is also that of Sky Is Falling.", refused.Message);
        Assert.Equal(before, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASingleThatCannotJoinItsChartAnyMoreStopsTheSong()
    {
        var (rise, _) = await GivenOnAsync(MixEnum.Rise, "Bamboo", "뱀부", 17);
        var before = await EveryTable.Of(fixture);

        await Assert.ThrowsAsync<InvalidOperationException>(() => AddAsync(Song("Bamboo", "뱀부", Chart(ChartType.Single, 17, "one1", joins: Guid.NewGuid())) with { Joins = rise }));

        Assert.Equal(before, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASongWithTheSameChartTwiceIsRefused()
    {
        var before = await EveryTable.Of(fixture);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => AddAsync(Song(charts: [Chart(ChartType.Single, 17, "one1"), Chart(ChartType.Double, 17, "one1"), Chart(ChartType.Single, 17, "two2")])));

        Assert.Equal("It has S17 twice.", refused.Message);
        Assert.Equal(before, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    public async Task ASongNamedLikeOneOfAnOlderMixIsASecondSongAndTheirKoreanNameStandsThereOnce()
    {
        var (old, _) = await GivenOnAsync(MixEnum.Phoenix, "Conflict", "컨플릭트", 17);

        var added = await AddAsync(Song("Conflict", "컨플릭트", Chart(ChartType.Double, 24, "one1")));

        Assert.NotEqual(old, added!.Id);
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(2, await database.Song.CountAsync(song => song.Name == "Conflict"));
        Assert.Equal(1, await database.Set<SongNameLanguageEntity>().CountAsync());
    }

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    public async Task AJacketThatCannotBeCopiedStaysWhereItCameFromAndOneWhoseNameIsTakenGetsAnother()
    {
        var files = Mock.Get(_site.Get<IFileUploadClient>());
        files.Setup(each => each.DoesFileExist("songs/Skyfall.png", out It.Ref<Uri>.IsAny, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        await AddAsync(Song(charts: Chart(ChartType.Single, 17, "one1")));
        files.Setup(each => each.CopyFromSource(Jacket, "songs/Starfall.png", It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException());

        Assert.False((await AddAsync(Song("Starfall", "스타폴", Chart(ChartType.Single, 17, "two2"))))!.HasItsJacketHere);

        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal(["https://piuimages.arroweclip.se/songs/Skyfall-p2.png", Jacket.ToString()], await database.Song.OrderBy(song => song.Name).Select(song => song.ImagePath).ToArrayAsync());
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASongThatIsPartlyInGetsOnlyTheChartsItLacks()
    {
        var song = (await AddAsync(Song(charts: [Chart(ChartType.Single, 11, "one1"), Chart(ChartType.Single, 17, null, null)])))!.Id;
        var (before, charts) = (await EveryTable.Of(fixture), await ChartsOfAsync(song));
        var late = Song("Skyfall", "다른 이름", Chart(ChartType.Single, 17, "late"), Chart(ChartType.Double, 20, "late")) with { Joins = song, IsPartlyIn = true, Channel = Channel.KPop };

        Assert.Equal(song, (await AddAsync(late))!.Id);

        var now = await ChartsOfAsync(song);
        Assert.Equal("Double20 SUNNY x1 from Phoenix220 in 1.05.0 late PUMP IT UP Official -", Assert.Single(now.Except(charts)).Said);
        var after = await EveryTable.Of(fixture);
        Assert.Equal(["[scores].[Chart]", "[scores].[ChartMix]", "[scores].[ChartVideo]"], after.Where(table => before[table.Key] != table.Value).Select(table => table.Key).Order());
        Assert.Null(await AddAsync(late));
        Assert.Equal(after, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "PATCH-012")]
    public async Task AHalfDoubleIsAGhostOnceAndNeverInPlaceOfAChart()
    {
        var (_, singles) = await GivenOnAsync(MixEnum.Rise, "Bamboo", "뱀부", 12, 18);
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = singles[18], MixId = MixIds.Phoenix2, Level = 18 });
            await database.SaveChangesAsync();
        }

        var songs = _site.Get<ICatalogSongRepository>();
        var added = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => songs.AddGhosts(MixEnum.Phoenix2, [(singles[12], 12), (singles[18], 18)], CancellationToken.None)));

        Assert.Equal([0, 0, 0, 1], added.Order());
        await using var after = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal([(12, true), (18, false)], (await after.ChartMix.Where(place => place.MixId == MixIds.Phoenix2).OrderBy(place => place.Level).ToArrayAsync()).Select(place => (place.Level, place.IsGhost)));
    }

    private async Task GivenGhostsAsync(Guid song, params int[] halfDoubles)
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        foreach (var level in halfDoubles)
        {
            var chart = database.Chart.Add(new ChartEntity { Id = Guid.NewGuid(), SongId = song, OriginalMixId = MixIds.For(MixEnum.Rise), Level = level, Type = "HalfDouble" }).Entity;
            foreach (var mix in new[] { MixEnum.Rise, MixEnum.Phoenix2 }) database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = chart.Id, MixId = MixIds.For(mix), Level = level, IsGhost = mix == MixEnum.Phoenix2 });
        }

        await database.SaveChangesAsync();
    }

    [Theory]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "PATCH-010")]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Rise)]
    public async Task ANewSongGoesInBesideOneOfThatNameWithOnlyGhosts(MixEnum mix)
    {
        var (there, _) = await GivenOnAsync(mix, "Conflict", "컨플릭트", 17);
        await GivenGhostsAsync(there, 18, 21);
        var before = await RowsOf(there);
        var song = Song("Conflict", "컨플릭트", Chart(ChartType.Single, 17, "one1"), Chart(ChartType.Double, 24, "two2"));

        var added = await AddAsync(song);

        Assert.NotNull(added);
        Assert.NotEqual(there, added.Id);
        Assert.Equal(["Single17 SUNNY x1 from Phoenix217 in 1.05.0 one1 PUMP IT UP Official -", "Double24 SUNNY x1 from Phoenix224 in 1.05.0 two2 PUMP IT UP Official -"], (await ChartsOfAsync(added.Id)).Select(chart => chart.Said));
        Assert.Equal(before, await RowsOf(there));
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
        {
            Assert.Equal("컨플릭트", (await database.Set<SongNameLanguageEntity>().SingleAsync()).SongName);
            Assert.Equal(added.Id, (await database.Set<SongMixEntity>().SingleAsync()).SongId);
        }

        var after = await EveryTable.Of(fixture);
        Assert.Null(await AddAsync(song));
        Assert.Equal(after, await EveryTable.Of(fixture));

        async Task<string[]> RowsOf(Guid id)
        {
            await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
            var rows = await (from place in database.ChartMix join chart in database.Chart on place.ChartId equals chart.Id join each in database.Song on chart.SongId equals each.Id where each.Id == id orderby place.Id select new { Song = each, Chart = chart, Place = place }).ToArrayAsync();
            return rows.Select(row => System.Text.Json.JsonSerializer.Serialize(row)).ToArray();
        }
    }

    [Fact]
    [Trait("Verifies", "BULKADD-008")]
    public async Task ASongTakesSevenStatementsWithOneChartOrWithTen()
    {
        await _site.Send(new AddSongCommand(MixEnum.Phoenix2, "1.05.0", null, Song(charts: Chart(ChartType.Single, 1, "one1"))));

        var few = await _site.Statements(() => AddAsync(Song("Starfall", "스타폴", Chart(ChartType.Single, 2, "two2"))));
        var many = await _site.Statements(() => AddAsync(Song("Moonfall", "문폴", Enumerable.Range(3, 10).Select(level => Chart(ChartType.Single, level, $"m{level:000}")).ToArray())));

        Assert.Equal((7, 7), (few.Count, many.Count));
    }
}
