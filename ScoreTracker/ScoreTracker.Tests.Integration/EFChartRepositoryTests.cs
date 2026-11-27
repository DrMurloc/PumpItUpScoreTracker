using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Repositories;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class EFChartRepositoryTests : IAsyncLifetime
{
    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public EFChartRepositoryTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    // `GetAllCharts` caches the full per-mix chart set for 14 days, so writes are invisible to
    // an existing repo instance. Building a fresh repo per call guarantees a cache miss.
    private EFChartRepository BuildRepository() =>
        new(new MemoryCache(new MemoryCacheOptions()), _fixture.DbContextFactory);

    [Fact]
    [Trait("Verifies", "CATALOG-004")]
    public async Task GetChartsReturnsOnlyChartsTaggedInTheRequestedMix()
    {
        var inPhoenix = await _seed.SeedPhoenixChartAsync();
        var notInPhoenix = await _seed.SeedChartAsync();

        var charts = (await BuildRepository().GetCharts(MixEnum.Phoenix)).ToList();

        Assert.Contains(charts, c => c.Id == inPhoenix);
        Assert.DoesNotContain(charts, c => c.Id == notInPhoenix);
    }

    [Fact]
    public async Task GetChartsFiltersByLevel()
    {
        await _seed.SeedPhoenixChartAsync(level: 14);
        var l15 = await _seed.SeedPhoenixChartAsync(level: 15);
        await _seed.SeedPhoenixChartAsync(level: 16);

        var charts = (await BuildRepository().GetCharts(MixEnum.Phoenix, level: 15)).ToList();

        Assert.Single(charts);
        Assert.Equal(l15, charts[0].Id);
    }

    [Fact]
    public async Task GetChartsFiltersByChartType()
    {
        var single = await _seed.SeedPhoenixChartAsync(type: "Single");
        var doublesy = await _seed.SeedPhoenixChartAsync(type: "Double");

        var singles = (await BuildRepository().GetCharts(MixEnum.Phoenix, type: ChartType.Single)).ToList();

        Assert.Contains(singles, c => c.Id == single);
        Assert.DoesNotContain(singles, c => c.Id == doublesy);
    }

    [Fact]
    public async Task GetChartsFiltersByChartIds()
    {
        var wanted = await _seed.SeedPhoenixChartAsync();
        var unwanted = await _seed.SeedPhoenixChartAsync();

        var charts = (await BuildRepository()
            .GetCharts(MixEnum.Phoenix, chartIds: new[] { wanted })).ToList();

        Assert.Single(charts);
        Assert.Equal(wanted, charts[0].Id);
    }

    [Fact]
    public async Task GetSongNamesReturnsOneEntryPerDistinctSongInTheMix()
    {
        // Each seeded chart creates its own song, so two Phoenix charts → two song names.
        // A non-Phoenix chart should not appear.
        await _seed.SeedPhoenixChartAsync();
        await _seed.SeedPhoenixChartAsync();
        await _seed.SeedChartAsync();

        var names = (await BuildRepository().GetSongNames(MixEnum.Phoenix)).ToList();

        Assert.Equal(2, names.Count);
    }

    // --- Korean name lookup ---
    // The score-import path receives Korean song names from PIU when the scraper picks up a
    // Korean session. `OfficialSiteClient.GetMappedName` resolves them via these methods; if
    // any of them ever stops mapping Korean → English correctly, every Korean user's score
    // import silently fails to match a chart. There aren't enough Korean users in production
    // to catch regressions organically, so these tests stand in.

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    public async Task CreateSongPersistsTheKoreanCultureNameRow()
    {
        // The bulk-add and single-song admin flows both rely on CreateSong writing the ko-KR
        // row itself — if it stops persisting, every new song is invisible to Korean imports.
        await BuildRepository().CreateSong("Nacho Beach", "나쵸 비치",
            new Uri("https://piuimages.arroweclip.se/songs/NachoBeach.png"), SongType.Arcade,
            TimeSpan.FromSeconds(105), "Doin", Bpm.From(195, 195));

        var koreanToEnglish = await BuildRepository().GetEnglishLookup("ko-KR", CancellationToken.None);

        Assert.Equal("Nacho Beach", (string)koreanToEnglish["나쵸 비치"]);
    }

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    public async Task CreateChartStoresThePlayerCountForCoOpCharts()
    {
        // Co-ops store the player count in Level, and readers treat the persisted
        // PlayerCount column as authoritative (the domain fallback never fires for
        // DB-loaded charts) — a co-op left at the column default of 1 renders
        // "CoOp x1" and buckets under the wrong player count.
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await writer.CreateSong("Team Up", "팀 업",
            new Uri("https://piuimages.arroweclip.se/songs/TeamUp.png"), SongType.Arcade,
            TimeSpan.FromSeconds(100), "Doin", Bpm.From(150, 150));
        var coOpId = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.CoOp, 2,
            "PUMP IT UP Official", new Uri("https://www.youtube.com/embed/aaaaaaaaaaa"), "SUNNY");
        var singleId = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 22,
            "PUMP IT UP Official", new Uri("https://www.youtube.com/embed/bbbbbbbbbbb"), "SUNNY");

        var charts = (await BuildRepository().GetCharts(MixEnum.Phoenix)).ToDictionary(c => c.Id);

        Assert.Equal(2, charts[coOpId].PlayerCount);
        Assert.Equal(1, charts[singleId].PlayerCount);
    }

    // --- Video sides (docs/design/video-sides.md) ---
    // Sharing a URL between two of a song's singles IS the registration: the write paths
    // recompute sides themselves, so the admin flows need no pairing support of their own.

    private async Task<Guid> CreateSongAsync(EFChartRepository writer, string name)
    {
        return await writer.CreateSong(name, name,
            new Uri("https://piuimages.arroweclip.se/songs/VideoSides.png"), SongType.Arcade,
            TimeSpan.FromSeconds(100), "Doin", Bpm.From(150, 150));
    }

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    [Trait("Verifies", "VIDEO-007")]
    public async Task CreateChartRegistersSidesWhenTwoSinglesOfOneSongShareAVideo()
    {
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await CreateSongAsync(writer, "Uh-Heung");
        var shared = new Uri("https://www.youtube.com/embed/ccccccccccc");
        var lower = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 17,
            "NEVSISTER", shared, "EXC");
        var higher = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 22,
            "NEVSISTER", shared, "EXC");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);

        Assert.Equal(VideoSide.Left, videos[lower].Side);
        Assert.Equal(VideoSide.Right, videos[higher].Side);
        Assert.Equal(higher, videos[lower].PartnerChartId);
        Assert.Equal(lower, videos[higher].PartnerChartId);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-008")]
    public async Task SetChartVideoMovingOneChartOffASharedVideoClearsTheStrandedPartnerToo()
    {
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await CreateSongAsync(writer, "Uh-Heung");
        var shared = new Uri("https://www.youtube.com/embed/ccccccccccc");
        var lower = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 17,
            "NEVSISTER", shared, "EXC");
        var higher = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 22,
            "NEVSISTER", shared, "EXC");

        await writer.SetChartVideo(higher, new Uri("https://www.youtube.com/embed/ddddddddddd"),
            "NEVSISTER");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);
        Assert.Null(videos[lower].Side);
        Assert.Null(videos[higher].Side);
        Assert.Null(videos[lower].PartnerChartId);
        Assert.Null(videos[higher].PartnerChartId);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-008")]
    public async Task ChartsOfDifferentSongsSharingAVideoGetNoSides()
    {
        // The cross-song mislink shape: each song sees a solo row and the URL's total row count
        // says it is shared, so both stay sideless rather than pairing across songs.
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var shared = new Uri("https://www.youtube.com/embed/eeeeeeeeeee");
        var songA = await CreateSongAsync(writer, "PICK ME");
        var songB = await CreateSongAsync(writer, "Nekkoya");
        var chartA = await writer.CreateChart(MixEnum.Phoenix, songA, ChartType.Single, 4,
            "NEVSISTER", shared, "EXC");
        var chartB = await writer.CreateChart(MixEnum.Phoenix, songB, ChartType.Single, 6,
            "NEVSISTER", shared, "EXC");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { chartA, chartB }))
            .ToDictionary(v => v.ChartId);

        Assert.Null(videos[chartA].Side);
        Assert.Null(videos[chartB].Side);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-007")]
    public async Task AnUnrelatedRegistrationNeverTouchesHandSetSides()
    {
        // S+SP sides come from watching the video, not from levels — sides are durable data,
        // and a registration event elsewhere in the song must leave them exactly as set.
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await CreateSongAsync(writer, "Come to Me");
        var shared = new Uri("https://www.youtube.com/embed/fffffffffff");
        var single = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 4,
            "NEVSISTER", shared, "EXC");
        var performance = await writer.CreateChart(MixEnum.Phoenix, songId,
            ChartType.SinglePerformance, 3, "NEVSISTER", shared, "EXC");

        await using (var ctx = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            var rows = await ctx.Set<ScoreTracker.Catalog.Infrastructure.Entities.ChartVideoEntity>()
                .Where(v => v.ChartId == single || v.ChartId == performance)
                .ToArrayAsync();
            foreach (var row in rows)
                row.Side = row.ChartId == performance ? "Left" : "Right";
            await ctx.SaveChangesAsync();
        }

        await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Double, 20, "NEVSISTER",
            new Uri("https://www.youtube.com/embed/ggggggggggg"), "EXC");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { single, performance }))
            .ToDictionary(v => v.ChartId);
        Assert.Equal(VideoSide.Left, videos[performance].Side);
        Assert.Equal(VideoSide.Right, videos[single].Side);
        Assert.Equal(single, videos[performance].PartnerChartId);
        Assert.Equal(performance, videos[single].PartnerChartId);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-007")]
    public async Task HandFlippedSidesSurviveAnotherChartsVideoEdit()
    {
        // The four known videos that film the HIGHER level on the left are hand-flipped by the
        // audit script. An admin edit anywhere else in the song must not re-derive them back
        // to the convention — the regression this rewrite exists to prevent.
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await CreateSongAsync(writer, "Nihilism - Another Ver.-");
        var shared = new Uri("https://www.youtube.com/embed/hhhhhhhhhhh");
        var lower = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 18,
            "NEVSISTER", shared, "NIMGO");
        var higher = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 21,
            "NEVSISTER", shared, "NIMGO");
        var doubles = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Double, 22,
            "NEVSISTER", new Uri("https://www.youtube.com/embed/iiiiiiiiiii"), "NIMGO");

        await using (var ctx = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            var rows = await ctx.Set<ScoreTracker.Catalog.Infrastructure.Entities.ChartVideoEntity>()
                .Where(v => v.ChartId == lower || v.ChartId == higher)
                .ToArrayAsync();
            foreach (var row in rows)
                row.Side = row.ChartId == lower ? "Right" : "Left";
            await ctx.SaveChangesAsync();
        }

        await writer.SetChartVideo(doubles, new Uri("https://www.youtube.com/embed/jjjjjjjjjjj"),
            "NEVSISTER");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);
        Assert.Equal(VideoSide.Right, videos[lower].Side);
        Assert.Equal(VideoSide.Left, videos[higher].Side);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-007")]
    public async Task ResavingTheSameUrlIsNotARegistrationEvent()
    {
        // A channel fix keeps the URL; the video didn't change, so hand-set sides stay — even
        // on the chart being saved.
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await CreateSongAsync(writer, "The Little Prince");
        var shared = new Uri("https://www.youtube.com/embed/kkkkkkkkkkk");
        var lower = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 13,
            "NEVSISTER", shared, "FEFEMZ");
        var higher = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 16,
            "NEVSISTER", shared, "FEFEMZ");

        await using (var ctx = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            var rows = await ctx.Set<ScoreTracker.Catalog.Infrastructure.Entities.ChartVideoEntity>()
                .Where(v => v.ChartId == lower || v.ChartId == higher)
                .ToArrayAsync();
            foreach (var row in rows)
                row.Side = row.ChartId == lower ? "Right" : "Left";
            await ctx.SaveChangesAsync();
        }

        await writer.SetChartVideo(higher, shared, "FIXED CHANNEL");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);
        Assert.Equal(VideoSide.Right, videos[lower].Side);
        Assert.Equal(VideoSide.Left, videos[higher].Side);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-008")]
    public async Task SetChartVideoJoiningASoloChartsVideoFormsThePair()
    {
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var songId = await CreateSongAsync(writer, "Amphitryon");
        var pairVideo = new Uri("https://www.youtube.com/embed/lllllllllll");
        var lower = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 7,
            "NEVSISTER", pairVideo, "EXC");
        var higher = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 11,
            "NEVSISTER", new Uri("https://www.youtube.com/embed/mmmmmmmmmmm"), "EXC");

        await writer.SetChartVideo(higher, pairVideo, "NEVSISTER");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);
        Assert.Equal(VideoSide.Left, videos[lower].Side);
        Assert.Equal(VideoSide.Right, videos[higher].Side);
        Assert.Equal(higher, videos[lower].PartnerChartId);
        Assert.Equal(lower, videos[higher].PartnerChartId);
    }

    [Fact]
    public async Task SetSongCultureNameThenGetEnglishLookupResolvesKoreanToEnglish()
    {
        var writer = BuildRepository();
        await writer.SetSongCultureName("TRICKL4SH 220", "ko-KR", "트릭크래쉬 220");
        await writer.SetSongCultureName("Appassionata", "ko-KR", "열정");

        var koreanToEnglish = await BuildRepository().GetEnglishLookup("ko-KR", CancellationToken.None);

        Assert.Equal("TRICKL4SH 220", (string)koreanToEnglish["트릭크래쉬 220"]);
        Assert.Equal("Appassionata", (string)koreanToEnglish["열정"]);
    }

    [Fact]
    public async Task SetSongCultureNameThenGetSongNamesReturnsEnglishToKoreanMapping()
    {
        var writer = BuildRepository();
        await writer.SetSongCultureName("TRICKL4SH 220", "ko-KR", "트릭크래쉬 220");

        var englishToKorean = await BuildRepository().GetSongNames("ko-KR", CancellationToken.None);

        Assert.Equal("트릭크래쉬 220", (string)englishToKorean["TRICKL4SH 220"]);
    }

    [Fact]
    public async Task SetSongCultureNameUpdatesExistingMappingRatherThanDuplicating()
    {
        // If a Korean translation gets revised, calling SetSongCultureName again should overwrite
        // the existing row, not insert a duplicate (which would leak the stale name into the
        // English-lookup dict and break import for anyone with the old name cached).
        var writer = BuildRepository();
        await writer.SetSongCultureName("TRICKL4SH 220", "ko-KR", "오래된 번역");
        await writer.SetSongCultureName("TRICKL4SH 220", "ko-KR", "트릭크래쉬 220");

        var koreanToEnglish = await BuildRepository().GetEnglishLookup("ko-KR", CancellationToken.None);
        var englishToKorean = await BuildRepository().GetSongNames("ko-KR", CancellationToken.None);

        Assert.False(koreanToEnglish.ContainsKey("오래된 번역"));
        Assert.Equal("TRICKL4SH 220", (string)koreanToEnglish["트릭크래쉬 220"]);
        Assert.Equal("트릭크래쉬 220", (string)englishToKorean["TRICKL4SH 220"]);
    }

    // ── The patch a chart entered the mix in, and where it debuted (docs/design/chart-versions.md §2) ─────────────────

    [Fact]
    [Trait("Verifies", "VERSION-002")]
    public async Task GetChartsCarriesTheAddedInPatchAndItsDebutWhenTheRowPointsAtOne()
    {
        var version = await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "2.09.0", new DateOnly(2025, 5, 27), 190);
        var chartId = await _seed.SeedPhoenixChartAsync(addedInVersionId: version);

        var chart = (await BuildRepository().GetCharts(MixEnum.Phoenix)).Single(c => c.Id == chartId);

        Assert.NotNull(chart.AddedIn);
        Assert.Equal("2.09.0", chart.AddedIn!.Version);
        Assert.Equal(new DateOnly(2025, 5, 27), chart.AddedIn.ReleaseDate);
        Assert.Equal(190, chart.AddedIn.SortOrder);
        // The origin row is this very row, so the debut is the same stamp; a chart whose origin lies in
        // an older mix reads that mix's patch there instead.
        Assert.Equal(chart.IsDebut ? chart.AddedIn : null, chart.Debut);
    }

    [Fact]
    public async Task GetChartsLeavesBothStampsNullWhenThePatchIsUnknown()
    {
        var chartId = await _seed.SeedPhoenixChartAsync();

        var chart = (await BuildRepository().GetCharts(MixEnum.Phoenix)).Single(c => c.Id == chartId);

        Assert.Null(chart.AddedIn);
        Assert.Null(chart.Debut);
    }

    [Fact]
    [Trait("Verifies", "BULKADD-008")]
    [Trait("Verifies", "BULKADD-011")]
    public async Task CreateChartStampsThePatchOnTheMixRow()
    {
        var version = await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "2.12.0", new DateOnly(2025, 12, 23), 220);
        var songId = await BuildRepository().CreateSong("Heliosphere", "헬리오스피어",
            new Uri("https://example.invalid/heliosphere.png"), SongType.Arcade, TimeSpan.FromSeconds(120),
            "BlackY", Bpm.From(180, 180));

        var chartId = await BuildRepository().CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 20,
            "PUMP IT UP Official", new Uri("https://www.youtube.com/embed/abcdefghijk"), "EXC", version);

        var chart = (await BuildRepository().GetCharts(MixEnum.Phoenix)).Single(c => c.Id == chartId);
        Assert.Equal("2.12.0", chart.AddedIn?.Version);
        await using var ctx = await _fixture.DbContextFactory.CreateDbContextAsync();
        var row = await ctx.ChartMix.SingleAsync(cm => cm.ChartId == chartId);
        Assert.Equal(version, row.AddedInVersionId);
    }

    /// <summary>
    ///     The flat mix-levels read carries each row's patch beside its level, so a rerate in a
    ///     chart's History can print the patch it happened in; a row that names no patch reads none.
    /// </summary>
    [Fact]
    public async Task GetChartMixLevelsCarriesEachRowsPatch()
    {
        var version = await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "2.06.0", new DateOnly(2024, 12, 26), 160);
        var stamped = await _seed.SeedPhoenixChartAsync(addedInVersionId: version);
        var bare = await _seed.SeedPhoenixChartAsync();

        var rows = await BuildRepository().GetChartMixLevels();

        var stampedRow = rows.Single(r => r.ChartId == stamped);
        Assert.Equal(MixEnum.Phoenix, stampedRow.Mix);
        Assert.Equal("2.06.0", stampedRow.AddedIn?.Version);
        Assert.Equal(new DateOnly(2024, 12, 26), stampedRow.AddedIn?.ReleaseDate);
        Assert.Equal(160, stampedRow.AddedIn?.SortOrder);
        Assert.Null(rows.Single(r => r.ChartId == bare).AddedIn);
    }
}
