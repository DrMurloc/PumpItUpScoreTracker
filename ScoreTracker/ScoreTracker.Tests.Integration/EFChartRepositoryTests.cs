using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Data.Persistence;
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

    private EFChartRepository BuildRepository() => CatalogOn.Charts(_fixture.DbContextFactory);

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
    [Trait("Verifies", "GHOST-001")]
    public async Task AChartIsAGhostOnTheMixThatSaysSoAndNoOther()
    {
        var chartId = await _seed.SeedPhoenixChartAsync(level: 20);
        await _seed.AddToMixAsync(chartId, MixIds.For(MixEnum.Rise), 20, isGhost: true);
        var repository = BuildRepository();

        var onPhoenix = await repository.GetChart(MixEnum.Phoenix, chartId);
        var onRise = await repository.GetChart(MixEnum.Rise, chartId);

        Assert.False(onPhoenix.IsGhost);
        Assert.True(onRise.IsGhost);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    public async Task AChartsHomeIsPhoenixOrTheMixItCameOutOnOrTheNewestWhicheverMixItIsReadOn()
    {
        var writer = BuildRepository();
        foreach (var mix in new[] { MixEnum.Prex3, MixEnum.Phoenix }) await _seed.EnsureMixAsync(MixIds.For(mix));
        var song = await CreateSongAsync(writer, "Csikos Post");
        var (stayed, left, gone) = (await CameOutOnPrex3(6), await CameOutOnPrex3(9), await CameOutOnPrex3(7));
        await _seed.AddToMixAsync(stayed, MixIds.For(MixEnum.Phoenix), 8);
        foreach (var chart in new[] { stayed, left, gone }) await _seed.AddToMixAsync(chart, MixIds.For(MixEnum.Infinity), 10);
        await _seed.AddToMixAsync(gone, MixIds.For(MixEnum.Exceed2), 8);
        await using (var database = await _fixture.DbContextFactory.CreateDbContextAsync())
        {
            await database.ChartMix.Where(row => row.ChartId == left && row.Level == 9)
                .ExecuteUpdateAsync(row => row.SetProperty(each => each.LegacySlot, nameof(LegacySlot.Crazy)));
            await database.ChartMix.Where(row => row.ChartId == gone && row.Level == 7).ExecuteDeleteAsync();
        }

        var charts = (await BuildRepository().GetCharts(MixEnum.Infinity)).ToDictionary(chart => chart.Id);

        Assert.Equal(new ChartHome(MixEnum.Phoenix, 8), charts[stayed].Home);
        Assert.Equal(new ChartHome(MixEnum.Prex3, 9, LegacySlot.Crazy), charts[left].Home);
        Assert.Equal(new ChartHome(MixEnum.Infinity, 10), charts[gone].Home);

        Task<Guid> CameOutOnPrex3(int level) => writer.CreateChart(MixEnum.Prex3, song, ChartType.Single, level,
            "PUMP IT UP Official", new Uri($"https://www.youtube.com/embed/{level}"), "BanYa");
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
        await _seed.SeedPhoenixChartAsync();
        await _seed.SeedPhoenixChartAsync();
        await _seed.SeedChartAsync();

        var names = (await BuildRepository().GetSongNames(MixEnum.Phoenix)).ToList();

        Assert.Equal(2, names.Count);
    }

    [Fact]
    [Trait("Verifies", "BULKADD-011")]
    public async Task CreateSongPersistsTheKoreanCultureNameRow()
    {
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

    private async Task<(Guid Lower, Guid Higher)> CreatePairWithSongStartsAsync(EFChartRepository writer,
        Uri shared, decimal lowerStart, decimal higherStart)
    {
        await _seed.EnsurePhoenixMixAsync();
        var songId = await CreateSongAsync(writer, "Uh-Heung");
        var lower = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 17,
            "NEVSISTER", shared, "EXC");
        var higher = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 22,
            "NEVSISTER", shared, "EXC");

        await using var ctx = await _fixture.DbContextFactory.CreateDbContextAsync();
        await ctx.Database.ExecuteSqlAsync($"""
            UPDATE scores.ChartVideo
            SET SongStartsAt = CASE ChartId WHEN {lower} THEN {lowerStart} ELSE {higherStart} END
            WHERE ChartId IN ({lower}, {higher})
            """);
        return (lower, higher);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-012")]
    public async Task ChartsOnOneVideoEachHaveTheirOwnSongStartEvenBeforeTheVideoBegins()
    {
        var (lower, higher) = await CreatePairWithSongStartsAsync(BuildRepository(),
            new Uri("https://www.youtube.com/embed/nnnnnnnnnnn"), -0.35m, 0.65m);

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);

        Assert.Equal(-0.35m, videos[lower].SongStartsAt);
        Assert.Equal(0.65m, videos[higher].SongStartsAt);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-012")]
    public async Task AnotherVideoEmptiesTheSongStartOfThatChartAlone()
    {
        var writer = BuildRepository();
        var (lower, higher) = await CreatePairWithSongStartsAsync(writer,
            new Uri("https://www.youtube.com/embed/ooooooooooo"), 12.40m, 13.40m);

        await writer.SetChartVideo(higher, new Uri("https://www.youtube.com/embed/ppppppppppp"), "NEVSISTER");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { lower, higher }))
            .ToDictionary(v => v.ChartId);
        Assert.Equal(12.40m, videos[lower].SongStartsAt);
        Assert.Null(videos[higher].SongStartsAt);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-012")]
    public async Task TheSameVideoSavedAgainKeepsTheSongStart()
    {
        var writer = BuildRepository();
        var shared = new Uri("https://www.youtube.com/embed/qqqqqqqqqqq");
        var (_, higher) = await CreatePairWithSongStartsAsync(writer, shared, 12.40m, 13.40m);

        await writer.SetChartVideo(higher, shared, "FIXED CHANNEL");

        var video = Assert.Single(await BuildRepository().GetChartVideoInformation(new[] { higher }));
        Assert.Equal(13.40m, video.SongStartsAt);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-012")]
    public async Task AChartsFirstVideoComesWithoutASongStart()
    {
        var writer = BuildRepository();
        var updated = await _seed.SeedPhoenixChartAsync();
        var songId = await CreateSongAsync(writer, "Amphitryon");
        var added = await writer.CreateChart(MixEnum.Phoenix, songId, ChartType.Single, 7,
            "NEVSISTER", new Uri("https://www.youtube.com/embed/rrrrrrrrrrr"), "EXC");

        await writer.SetChartVideo(updated, new Uri("https://www.youtube.com/embed/sssssssssss"), "NEVSISTER");

        var videos = (await BuildRepository().GetChartVideoInformation(new[] { updated, added })).ToArray();
        Assert.Equal(2, videos.Length);
        Assert.All(videos, v => Assert.Null(v.SongStartsAt));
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
        var writer = BuildRepository();
        await writer.SetSongCultureName("TRICKL4SH 220", "ko-KR", "오래된 번역");
        await writer.SetSongCultureName("TRICKL4SH 220", "ko-KR", "트릭크래쉬 220");

        var koreanToEnglish = await BuildRepository().GetEnglishLookup("ko-KR", CancellationToken.None);
        var englishToKorean = await BuildRepository().GetSongNames("ko-KR", CancellationToken.None);

        Assert.False(koreanToEnglish.ContainsKey("오래된 번역"));
        Assert.Equal("TRICKL4SH 220", (string)koreanToEnglish["트릭크래쉬 220"]);
        Assert.Equal("트릭크래쉬 220", (string)englishToKorean["TRICKL4SH 220"]);
    }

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

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task EveryMixAndItsVersionsAreReadOnceWithFiveStatements()
    {
        var chartId = await _seed.SeedPhoenixChartAsync();
        foreach (var mix in new[] { MixEnum.XX, MixEnum.Rise }) await _seed.AddToMixAsync(chartId, MixIds.For(mix), 15);
        var watch = new ReadWatch();
        var database = watch.On(_fixture);
        var keeper = CatalogOn.Keeper(database);
        var charts = CatalogOn.Charts(database, keeper);

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.XX, MixEnum.Rise }) Assert.Single(await charts.GetCharts(mix));
        foreach (var mix in Enum.GetValues<MixEnum>()) Assert.Empty(await new EFMixVersionRepository(database, keeper).GetVersions(mix));
        Assert.Equal(3, (await charts.GetCatalog()).Find(chartId)!.On.Count);

        Assert.Equal(5, watch.Reads.Count);
    }

    [Fact]
    public async Task AChartIsHeldOnEveryMixItWasOnOldestFirstAsItStoodThere()
    {
        var version = await _seed.SeedMixVersionAsync(TestDataSeeder.PhoenixMixId, "2.06.0", new DateOnly(2024, 12, 26), 160);
        var chartId = await _seed.SeedPhoenixChartAsync(18, addedInVersionId: version);
        await _seed.AddToMixAsync(chartId, MixIds.For(MixEnum.Phoenix2), 20, isGhost: true);
        await _seed.AddToMixAsync(chartId, MixIds.For(MixEnum.Infinity), 17);
        await _seed.AddToMixAsync(chartId, MixIds.For(MixEnum.Prime), 16);

        var chart = (await BuildRepository().GetCatalog()).Find(chartId)!;

        Assert.Equal([(MixEnum.Infinity, 17), (MixEnum.Prime, 16), (MixEnum.Phoenix, 18), (MixEnum.Phoenix2, 20)],
            chart.On.Select(on => (on.Mix, (int)on.Level)));
        Assert.Equal(new VersionStamp(MixEnum.Phoenix, "2.06.0", new DateOnly(2024, 12, 26), 160), chart.In(MixEnum.Phoenix)!.AddedIn);
        Assert.Equal([true], chart.On.Where(on => on.AddedIn == null && on.IsGhost).Select(on => on.Mix == MixEnum.Phoenix2));
    }

    [Fact]
    public async Task TwoSongsOfOneNameAreTwoSongsEachWithItsOwnCharts()
    {
        await _seed.EnsurePhoenixMixAsync();
        var writer = BuildRepository();
        var (kara, sidSound) = (await CreateSongAsync(writer, "Step"), await CreateSongAsync(writer, "STEP"));
        foreach (var (song, level) in new[] { (kara, 9), (sidSound, 18), (sidSound, 20) })
            await writer.CreateChart(MixEnum.Phoenix, song, ChartType.Single, level, "Channel", new Uri($"https://example.invalid/{level}"), "EXC");

        var songs = (await BuildRepository().GetCatalog()).Songs.ToDictionary(song => song.Id);

        Assert.Equal([9], LevelsOf(kara));
        Assert.Equal([18, 20], LevelsOf(sidSound));

        IEnumerable<int> LevelsOf(Guid song) => songs[song].Charts.SelectMany(chart => chart.On).Select(on => (int)on.Level).Order();
    }

    [Fact]
    [Trait("Verifies", "CATALOG-001")]
    public async Task RowsOfAMixTheSiteDoesntKnowYetTakeNothingFromTheOthers()
    {
        var (toCome, onBoth) = (Guid.NewGuid(), await _seed.SeedPhoenixChartAsync(18));
        await _seed.SeedMixVersionAsync(toCome, "1.00.0");
        await _seed.AddToMixAsync(onBoth, toCome, 19);
        await _seed.AddToMixAsync(await _seed.SeedChartAsync(), toCome, 21);

        var catalog = await BuildRepository().GetCatalog();

        Assert.Equal(MixEnum.Phoenix, Assert.Single(Assert.Single(catalog.Charts).On).Mix);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-018")]
    public async Task OfTheIdsAskedAboutThoseOfChartsAreKnownOnAnyMix()
    {
        var (phoenix, elsewhere) = (await _seed.SeedPhoenixChartAsync(), await _seed.SeedChartAsync());

        Assert.Equal(new HashSet<Guid> { phoenix, elsewhere }, await BuildRepository().GetKnownIds([phoenix, Guid.NewGuid(), elsewhere]));
    }
}
