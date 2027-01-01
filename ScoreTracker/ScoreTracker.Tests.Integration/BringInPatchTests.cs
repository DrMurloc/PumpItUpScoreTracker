using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Contracts;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.OfficialMirror.Wiring;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class BringInPatchTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly string[] Written = ["Chart", "ChartMix", "ChartVideo", "MixVersion", "PatchSong", "Song", "SongMix", "SongNameLanguage"];

    private static readonly string[] Notice =
    [
        "Date Created : 2027-01-27", "1. New Songs (4 songs)", "1) Title : Skyfall", "BPM : 175", "Category : XROSS", "Step charts : S11, S17, D20", "2) Title : Gumdrop", "BPM : 175", "Category : K-POP", "Step charts : S3, D20",
        "3) Title : Bamboo", "BPM : 175", "Category : WORLD MUSIC", "Step charts : S7, S14, S17, D22", "4) Title : Undefined", "BPM : 175", "Category : ORIGINAL", "Step charts : S12, CO-OP x2", "2. STEAM LINK - Rise Charts Added (1 Songs)", "- Bamboo"
    ];

    private static readonly Dictionary<string, string> Korean = new() { ["Skyfall"] = "스카이폴", ["Gumdrop"] = "검드롭", ["Bamboo"] = "뱀부", ["Undefined"] = "언디파인드", ["Onslaught"] = "온슬롯" };

    private readonly Dictionary<string, Guid> _rise = [];

    private string _gumdropsStepArtist = "SUNNY";

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        var seed = new TestDataSeeder(fixture.DbContextFactory);
        await seed.EnsurePhoenixMixAsync();
        await seed.EnsureMixAsync(MixIds.For(MixEnum.Rise));
        var lastIn = await seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.04.0", new DateOnly(2026, 12, 23));
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var bamboo = Song("Bamboo", "EXAMPLE (예시)", "뱀부");
        foreach (var level in new[] { 7, 13, 17 }) _rise[$"S{level}"] = Chart(bamboo, MixIds.For(MixEnum.Rise), "Single", level);
        foreach (var level in new[] { 12, 18 }) _rise[$"HD{level}"] = Chart(bamboo, MixIds.For(MixEnum.Rise), "HalfDouble", level);
        Chart(Song("Onslaught", "USAO", "온슬롯"), MixIds.Phoenix2, "Double", 27);
        await database.SaveChangesAsync();
        var player = await seed.SeedUserAsync();
        await database.Database.ExecuteSqlAsync($"INSERT scores.PhoenixRecord (Id, UserId, ChartId, MixId, RecordedDate, Score, IsBroken) VALUES (NEWID(), {player}, {_rise["S13"]}, {MixIds.For(MixEnum.Rise)}, SYSDATETIMEOFFSET(), 991234, 0)");

        Guid Song(string name, string artist, string korean)
        {
            var id = Guid.NewGuid();
            database.Song.Add(new SongEntity { Id = id, Name = name, Artist = artist, ImagePath = "https://piuimages.arroweclip.se/songs/there.png" });
            database.Set<SongNameLanguageEntity>().Add(new SongNameLanguageEntity { EnglishSongName = name, CultureCode = "ko-KR", SongName = korean });
            return id;
        }

        Guid Chart(Guid song, Guid mix, string type, int level)
        {
            var id = Guid.NewGuid();
            database.Chart.Add(new ChartEntity { Id = id, SongId = song, OriginalMixId = mix, Level = level, Type = type });
            database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = id, MixId = mix, Level = level, AddedInVersionId = mix == MixIds.Phoenix2 ? lastIn : null });
            return id;
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<TheSite> OpenTheSite()
    {
        var site = await TheSite.WithItsBus(fixture);
        (site.Get<IOptions<PiuGameConfiguration>>().Value.ServiceUsername, site.Get<IOptions<PiuGameConfiguration>>().Value.ServicePassword) = ("service", "secret");
        var (piuGame, language) = (Mock.Get(site.Get<IPiuGameApi>()), "en");
        piuGame.Setup(p => p.GetSessionId(MixEnum.Phoenix2, "service", "secret", It.IsAny<CancellationToken>())).ReturnsAsync(() => (new HttpClient(), "sid"));
        piuGame.Setup(p => p.SetLanguage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Callback((MixEnum _, HttpClient _, string asked, CancellationToken _) => language = asked == "kr" ? "ko" : asked).Returns(Task.CompletedTask);
        piuGame.Setup(p => p.GetUpdateNotices(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>())).ReturnsAsync([(370, "PIU PHOENIX 2 v1.05.0 update Notice"), (362, "PIU PHOENIX 2 v1.04.0 update Notice")]);
        piuGame.Setup(p => p.GetUpdateNotice(MixEnum.Phoenix2, It.IsAny<HttpClient>(), 370, It.IsAny<CancellationToken>())).ReturnsAsync(Notice);
        piuGame.Setup(p => p.Get20AboveSongs(MixEnum.Phoenix2, 1, It.IsAny<CancellationToken>(), It.IsAny<HttpClient>(), It.IsAny<string>())).ReturnsAsync((MixEnum _, int _, CancellationToken _, HttpClient _, string filter) => new PiuGameGetSongsResult
        {
            Language = language, IsEnd = true, Results = filter switch { "20" => [Board("Skyfall", "Double", 20), Board("Gumdrop", "Double", 20)], "22" => [Board("Bamboo", "Double", 22)], "coop" => [Board("Undefined", "CoOp", 2)], _ => [Board("Onslaught", "Double", 27)] }
        });
        piuGame.Setup(p => p.GetSongPage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, HttpClient _, string board, CancellationToken _) => new PiuGameGetSongPageResult { Language = language, SongName = language == "ko" ? Korean[board] : board });
        var youTube = Mock.Get(site.Get<IOfficialChannelClient>());
        youTube.SetupGet(y => y.HasKey).Returns(true);
        youTube.Setup(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        [
            Video("sky1", "Skyfall (스카이폴) S11, S17"), Video("sky2", "Skyfall (스카이폴) D20"), Video("gum1", "Gumdrop (검드롭) S3", "119"), Video("gum2", "Gumdrop (검드롭) D20", "119", _gumdropsStepArtist),
            Video("bam1", "Bamboo (뱀부) S7, S14"), Video("bam2", "Bamboo (뱀부) S17"), Video("bam3", "Bamboo (뱀부) D22"), Video("und1", "Undefined (언디파인드) S12"), Video("ons1", "Onslaught (온슬롯) D27")
        ]);
        youTube.Setup(y => y.GetVideo("typed", It.IsAny<CancellationToken>())).ReturnsAsync(new ChannelVideo("typed", "Undefined Co-op", "", TimeSpan.FromSeconds(99)) { Channel = "네브시스터NEVSISTER" });
        var model = Mock.Get(site.Get<ILanguageModelClient>());
        model.SetupGet(m => m.IsConfigured).Returns(true);
        model.Setup(m => m.Complete(It.IsAny<LanguageModelRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync(new LanguageModelResponse("""{"q1":{"reason":"The notice repeats the line above.","answer":"2"}}""", "claude-opus-5-6", new LanguageModelUsage(1, 1)));
        Mock.Get(site.Get<IFileUploadClient>()).Setup(f => f.CopyFromSource(It.IsAny<Uri>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((Uri _, string path, CancellationToken _) => new Uri($"https://piuimages.arroweclip.se/{path}"));
        return site;

        static PiuGameGetSongsResult.SongDto Board(string song, string type, int level) => new() { Id = song, Name = song, Type = type, Difficulty = level, Jacket = "https://piugame.com/data/song_img2/aaaa.png" };

        static ChannelVideo Video(string id, string title, string bpm = "175", string stepArtist = "SUNNY") => new(id, $"[PUMP IT UP - PHOENIX 2] {title}", $"Artist : Example\nBPM : {bpm}\nStep Artist : {stepArtist}", TimeSpan.FromSeconds(120));
    }

    private static async Task<NewPatchRecord> PressAsync(TheSite site, int presses = 1)
    {
        site.Now = site.Now.AddMinutes(1);
        await Task.WhenAll(Enumerable.Range(0, presses).Select(_ => site.Get<IBus>().Publish(new BringInPatchCommand("1.05.0"))));
        var patch = await site.Send(new GetNewPatchQuery());
        for (var i = 0; i < 300 && !(patch.Gathering is { IsOver: true } gathering && gathering.BeganAt == site.Now); i++)
        {
            await Task.Delay(100);
            patch = await site.Send(new GetNewPatchQuery());
        }

        return patch;
    }

    private async Task<string[]> OnPhoenix2()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var rows = await (from place in database.ChartMix
            join chart in database.Chart on place.ChartId equals chart.Id
            join song in database.Song on chart.SongId equals song.Id
            join version in database.Set<MixVersionEntity>() on place.AddedInVersionId equals version.Id into versions
            from version in versions.DefaultIfEmpty()
            join video in database.Set<ChartVideoEntity>() on chart.Id equals video.ChartId into videos
            from video in videos.DefaultIfEmpty()
            where place.MixId == MixIds.Phoenix2 && song.Name != "Onslaught"
            select new { song.Name, chart.Type, place.Level, place.IsGhost, IsOfRise = chart.OriginalMixId != MixIds.Phoenix2, Version = (string?)version.Name, chart.StepArtist, Video = (string?)video.VideoUrl, video.Side }).ToArrayAsync();
        return rows.Select(row => $"{row.Name} {row.Type}{row.Level}{(row.IsOfRise ? " of RISE" : "")}{(row.IsGhost ? " ghost" : "")} {row.Version ?? "-"} {row.StepArtist ?? "-"} {row.Video?.Split('/')[^1] ?? "-"} {row.Side ?? "-"}").Order(StringComparer.Ordinal).ToArray();
    }

    private async Task<string[]> Songs()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var rows = await (from song in database.Song
            join korean in database.Set<SongNameLanguageEntity>() on song.Name equals korean.EnglishSongName
            join channel in database.Set<SongMixEntity>() on song.Id equals channel.SongId into channels
            from channel in channels.DefaultIfEmpty()
            where song.Name != "Onslaught"
            select new { song.Name, Korean = korean.SongName, song.Artist, song.MinBpm, song.MaxBpm, song.Duration, song.ImagePath, Channel = (string?)channel.Channel }).ToArrayAsync();
        return rows.Select(row => $"{row.Name} {row.Korean} {row.Artist} {row.MinBpm:0}~{row.MaxBpm:0} {row.Duration.TotalSeconds} {row.ImagePath.Split('/')[^1]} {row.Channel}").Order(StringComparer.Ordinal).ToArray();
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task AnImportThatReadsAndAPlanShareOneAccountAndNeverItsLanguage()
    {
        await using var site = await OpenTheSite();

        using (await site.Get<AccountLanguage>().KeepEnglish(CancellationToken.None))
            Assert.StartsWith("The weekly import is reading", (await PressAsync(site)).Gathering!.StoppedBy);

        Assert.Null((await PressAsync(site)).Gathering!.StoppedBy);
        Assert.True(site.Get<AccountLanguage>().KeepEnglish(CancellationToken.None).IsCompletedSuccessfully);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "PATCH-011")]
    [Trait("Verifies", "PATCH-012")]
    public async Task OnePressBringsInEverySongThatIsReadyAndTouchesNothingElse()
    {
        await using var site = await OpenTheSite();
        var (before, whenAsked) = (await EveryTable.Of(fixture), (IReadOnlyDictionary<string, string>?)null);
        Mock.Get(site.Get<ILanguageModelClient>()).Setup(m => m.Complete(It.IsAny<LanguageModelRequest>(), It.IsAny<CancellationToken>())).Returns(async () =>
        {
            whenAsked = await EveryTable.Of(fixture, "[scores].[PatchSong]");
            return new LanguageModelResponse("""{"q1":{"reason":"The notice repeats the line above.","answer":"2"}}""", "claude-opus-5-6", new LanguageModelUsage(1, 1));
        });

        var patch = await PressAsync(site);

        Assert.Null(patch.Gathering!.StoppedBy);
        Assert.Equal((new CatalogInNumbers(3, 1, 0, 0), new SettledInNumbers(1, 1), new AddedInNumbers(3, 9, 2, 1)), (patch.Gathering.Catalog, patch.Gathering.Settled, patch.Gathering.Added));
        Assert.Equal(before.Where(table => table.Key != "[scores].[PatchSong]"), whenAsked!);
        Assert.Equal(
        [
            "Bamboo 뱀부 EXAMPLE (예시) 175~175 120 there.png WorldMusic", "Gumdrop 검드롭 Example 119~119 120 Gumdrop.png KPop", "Skyfall 스카이폴 Example 175~175 120 Skyfall.png Xross"
        ], await Songs());
        Assert.Equal(
        [
            "Bamboo Double22 1.05.0 SUNNY bam3 -", "Bamboo HalfDouble12 of RISE ghost - - - -", "Bamboo HalfDouble18 of RISE ghost - - - -", "Bamboo Single14 of RISE 1.05.0 SUNNY bam1 Right", "Bamboo Single17 of RISE 1.05.0 SUNNY bam2 -", "Bamboo Single7 of RISE 1.05.0 SUNNY bam1 Left",
            "Gumdrop Double20 1.05.0 SUNNY gum2 -", "Gumdrop Single3 1.05.0 SUNNY gum1 -", "Skyfall Double20 1.05.0 SUNNY sky2 -", "Skyfall Single11 1.05.0 SUNNY sky1 Left", "Skyfall Single17 1.05.0 SUNNY sky1 Right"
        ], await OnPhoenix2());
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
            Assert.Equal(new[] { _rise["S7"], _rise["S13"], _rise["S17"], _rise["HD12"], _rise["HD18"] }.Order(), (await database.ChartMix.Where(place => place.MixId == MixIds.Phoenix2 && _rise.Values.Contains(place.ChartId)).Select(place => place.ChartId).ToArrayAsync()).Order());
        var after = await EveryTable.Of(fixture);
        Assert.Equal(Written.Select(table => $"[scores].[{table}]"), after.Where(table => before[table.Key] != table.Value).Select(table => table.Key).Order());
        Assert.Empty(Mock.Get(site.Get<IBotClient>()).Invocations);
        Assert.Empty(Mock.Get(site.Get<IWebhookDeliveryClient>()).Invocations);
        Assert.Contains((await site.Send(new GetChartsQuery(MixEnum.Phoenix2))), chart => chart.Song.Name == "Skyfall");
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "PATCH-010")]
    public async Task AfterARestartWhatIsInStaysAsItIsAndWhatWasCutOffGoesIn()
    {
        await using (var site = await OpenTheSite()) await PressAsync(site, 2);
        var whole = await OnPhoenix2();
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
            await database.Database.ExecuteSqlRawAsync("""
                                                       DELETE v FROM scores.ChartVideo v JOIN scores.Chart c ON c.Id = v.ChartId JOIN scores.Song s ON s.Id = c.SongId WHERE s.Name = 'Gumdrop';
                                                       DELETE m FROM scores.ChartMix m JOIN scores.Chart c ON c.Id = m.ChartId JOIN scores.Song s ON s.Id = c.SongId WHERE s.Name = 'Gumdrop';
                                                       DELETE c FROM scores.Chart c JOIN scores.Song s ON s.Id = c.SongId WHERE s.Name = 'Gumdrop';
                                                       DELETE m FROM scores.SongMix m JOIN scores.Song s ON s.Id = m.SongId WHERE s.Name = 'Gumdrop';
                                                       DELETE scores.SongNameLanguage WHERE EnglishSongName = 'Gumdrop';
                                                       DELETE scores.Song WHERE Name = 'Gumdrop';
                                                       UPDATE scores.PatchSong SET State = 'Ready' WHERE Place = 2;
                                                       """);
        await using var again = await OpenTheSite();
        var opened = await again.Send(new GetNewPatchQuery());
        Assert.Equal([("Skyfall", true), ("Gumdrop", false), ("Bamboo", true), ("Undefined", false), ("Bamboo", true)], opened.Plan!.Songs.Select(song => (song.Name, song.IsAdded)));
        Assert.Equal((null, "Undefined"), (opened.Gathering, opened.Waiting.Single().Song.Name));
        Assert.Equal([("1.05.0", 2)], (await again.Send(new GetChartsUpkeepQuery())).Waiting);
        var before = await EveryTable.Of(fixture);

        var patch = await PressAsync(again);

        Assert.Equal(new AddedInNumbers(1, 2, 0, 1), patch.Gathering!.Added);
        Assert.Equal(whole, await OnPhoenix2());
        Assert.Equal("119", patch.Plan!.Songs[1].Settled.Single().Choice);
        Mock.Get(again.Get<ILanguageModelClient>()).Verify(m => m.Complete(It.IsAny<LanguageModelRequest>(), It.IsAny<CancellationToken>()), Times.Never);
        var (inBetween, after) = (before["[scores].[Chart]"], await EveryTable.Of(fixture));
        Assert.All(System.Text.Json.JsonDocument.Parse(inBetween).RootElement.EnumerateArray(), row => Assert.Contains(row.GetRawText(), after["[scores].[Chart]"]));

        await PressAsync(again);
        Assert.Equal(after.Where(table => table.Key != "[scores].[PatchSong]"), await EveryTable.Of(fixture, "[scores].[PatchSong]"));
    }

    [Theory]
    [Trait("Verifies", "PATCH-010")]
    [InlineData("typed", "typed 네브시스터NEVSISTER")]
    [InlineData("", "-")]
    public async Task ASongThatWaitsIsAddedWithTheVideoOrWithoutOne(string typed, string video)
    {
        await using (var site = await OpenTheSite()) await PressAsync(site);
        await using var again = await OpenTheSite();
        var waiting = (await again.Send(new GetNewPatchQuery())).Waiting.Single();

        Assert.Equal(["video of CO-OP x2"], (await again.Send(new AddPatchSongCommand("1.05.0", waiting.Song, new Dictionary<string, string> { ["video of CO-OP x2"] = "nobodys" }))).Wrong);
        var answer = await again.Send(new AddPatchSongCommand("1.05.0", waiting.Song, new Dictionary<string, string> { ["video of CO-OP x2"] = typed }));

        Assert.True(answer.IsIn, answer.Why);
        Assert.Equal(["Undefined CoOp2 1.05.0", "Undefined Single12 1.05.0"], (await OnPhoenix2()).Where(chart => chart.StartsWith("Undefined")).Select(chart => string.Join(' ', chart.Split(' ').Take(3))));
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync())
            Assert.Equal(video, await (from chart in database.Chart where chart.Type == "CoOp" join each in database.Set<ChartVideoEntity>() on chart.Id equals each.ChartId select each).SingleOrDefaultAsync() is { } there ? $"{there.VideoUrl.Split('/')[^1]} {there.ChannelName}" : "-");
        Assert.Empty((await again.Send(new GetNewPatchQuery())).Waiting);
        var before = await EveryTable.Of(fixture);
        Assert.False((await again.Send(new AddPatchSongCommand("1.05.0", waiting.Song, new Dictionary<string, string>()))).IsIn);
        Assert.Equal(before, await EveryTable.Of(fixture));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASongThatFailsAtItsLastChartLeavesNothingBehindAndStopsNoneAfterIt()
    {
        _gumdropsStepArtist = new string('s', 129);
        await using var site = await OpenTheSite();

        var patch = await PressAsync(site);

        Assert.Equal(new AddedInNumbers(2, 7, 2, 2), patch.Gathering!.Added);
        Assert.Contains("truncated", Assert.IsType<NotWritten>(Assert.Single(patch.Waiting.Single(waiting => waiting.Song.Name == "Gumdrop").Song.Disagreements)).Why);
        Assert.DoesNotContain(await EveryTable.Of(fixture, "[scores].[PatchSong]"), table => table.Value.Contains("Gumdrop") || table.Value.Contains("gum1"));
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-009")]
    public async Task ASongSomebodyAddedMeanwhileIsNotAddedASecondTime()
    {
        await using var site = await OpenTheSite();
        Mock.Get(site.Get<IFileUploadClient>()).Setup(f => f.CopyFromSource(It.IsAny<Uri>(), "songs/Skyfall.png", It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await site.Send(new AddSongCommand(MixEnum.Phoenix2, "1.05.0", null, new SongToAdd("Gumdrop", "검드롭", "Somebody", SongType.Arcade, 119, TimeSpan.FromSeconds(99), new Uri("https://piuimages.arroweclip.se/songs/mine.png"), [new ChartToAdd(ChartType.Single, 3), new ChartToAdd(ChartType.Double, 20)])));
            return new Uri("https://piuimages.arroweclip.se/songs/Skyfall.png");
        });

        var patch = await PressAsync(site);

        Assert.True(patch.Plan!.Songs[1].IsAdded);
        Assert.Equal(["Gumdrop 검드롭 Somebody 119~119 99 mine.png "], (await Songs()).Where(song => song.StartsWith("Gumdrop")));
        Assert.Equal(2, (await OnPhoenix2()).Count(chart => chart.StartsWith("Gumdrop")));
    }
}
