using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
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
public sealed class GatherPatchTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static readonly string[] Notice =
    [
        "Date Created : 2027-01-27", "1. New Songs (2 songs)", "1) Title : Skyfall", "BPM : 175", "Category : XROSS", "Step charts : S17, D20", "2) Title : Bamboo", "BPM : 175", "Category : WORLD MUSIC", "Step charts : S7, S13, S17, D22"
    ];

    private readonly Dictionary<int, Guid> _rise = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        var seed = new TestDataSeeder(fixture.DbContextFactory);
        await seed.EnsurePhoenixMixAsync();
        await seed.EnsureMixAsync(MixIds.For(MixEnum.Rise));
        var lastIn = await seed.SeedMixVersionAsync(TestDataSeeder.Phoenix2MixId, "1.04.0", new DateOnly(2026, 12, 23));
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var bamboo = Song("Bamboo", "RISH feat.Choko", "뱀부");
        foreach (var level in new[] { 7, 13, 17 }) _rise[level] = Chart(bamboo, MixIds.For(MixEnum.Rise), "Single", level);
        Chart(bamboo, MixIds.Phoenix2, "HalfDouble", 18, true);
        Chart(Song("Onslaught", "USAO", "온슬롯"), MixIds.Phoenix2, "Double", 27);
        await database.SaveChangesAsync();

        Guid Song(string name, string artist, string korean)
        {
            var id = Guid.NewGuid();
            database.Song.Add(new SongEntity { Id = id, Name = name, Artist = artist, ImagePath = "https://example.invalid/song.png" });
            database.Set<SongNameLanguageEntity>().Add(new SongNameLanguageEntity { EnglishSongName = name, CultureCode = "ko-KR", SongName = korean });
            return id;
        }

        Guid Chart(Guid song, Guid mix, string type, int level, bool isGhost = false)
        {
            var id = Guid.NewGuid();
            database.Chart.Add(new ChartEntity { Id = id, SongId = song, OriginalMixId = mix, Level = level, Type = type });
            database.ChartMix.Add(new ChartMixEntity { Id = Guid.NewGuid(), ChartId = id, MixId = mix, Level = level, IsGhost = isGhost, AddedInVersionId = mix == MixIds.Phoenix2 ? lastIn : null });
            return id;
        }
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static void GivenTheOutside(TheSite site)
    {
        (site.Get<IOptions<PiuGameConfiguration>>().Value.ServiceUsername, site.Get<IOptions<PiuGameConfiguration>>().Value.ServicePassword) = ("service", "secret");
        var (piuGame, language) = (Mock.Get(site.Get<IPiuGameApi>()), "en");
        piuGame.Setup(p => p.GetSessionId(MixEnum.Phoenix2, "service", "secret", It.IsAny<CancellationToken>())).ReturnsAsync(() => (new HttpClient(), "sid"));
        piuGame.Setup(p => p.SetLanguage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Callback((MixEnum _, HttpClient _, string asked, CancellationToken _) => language = asked == "kr" ? "ko" : asked).Returns(Task.CompletedTask);
        piuGame.Setup(p => p.GetUpdateNotices(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<CancellationToken>())).ReturnsAsync([(370, "PIU PHOENIX 2 v1.05.0 update Notice"), (362, "PIU PHOENIX 2 v1.04.0 update Notice")]);
        piuGame.Setup(p => p.GetUpdateNotice(MixEnum.Phoenix2, It.IsAny<HttpClient>(), 370, It.IsAny<CancellationToken>())).ReturnsAsync(Notice);
        piuGame.Setup(p => p.Get20AboveSongs(MixEnum.Phoenix2, 1, It.IsAny<CancellationToken>(), It.IsAny<HttpClient>(), It.IsAny<string>())).ReturnsAsync((MixEnum _, int _, CancellationToken _, HttpClient _, string filter) => new PiuGameGetSongsResult
        {
            Language = language, IsEnd = true, Results = filter switch { "20" => [Board("Skyfall", 20)], "22" => [Board("Bamboo", 22)], _ => [Board("Onslaught", 27)] }
        });
        piuGame.Setup(p => p.GetSongPage(MixEnum.Phoenix2, It.IsAny<HttpClient>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, HttpClient _, string board, CancellationToken _) => new PiuGameGetSongPageResult { Language = language, SongName = board == "Skyfall" ? "스카이폴" : "뱀부" });
        var youTube = Mock.Get(site.Get<IOfficialChannelClient>());
        youTube.SetupGet(y => y.HasKey).Returns(true);
        youTube.Setup(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync([Video("Skyfall (스카이폴) S17, D20"), Video("Bamboo (뱀부) S7, S13"), Video("Bamboo (뱀부) S17"), Video("Bamboo (뱀부) D22"), Video("Onslaught (온슬롯) D27")]);

        static PiuGameGetSongsResult.SongDto Board(string song, int level) => new() { Id = song, Name = song, Type = "Double", Difficulty = level, Jacket = "https://piugame.com/data/song_img2/aaaa.png" };

        static ChannelVideo Video(string title) => new(title, $"[PUMP IT UP - PHOENIX 2] {title}", "Artist : Example\nBPM : 175\nStep Artist : SUNNY", TimeSpan.FromSeconds(120));
    }

    private async Task<IReadOnlyDictionary<string, string>> EveryTable()
    {
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        var tables = await database.Database.SqlQueryRaw<string>("SELECT QUOTENAME(s.name) + '.' + QUOTENAME(t.name) AS [Value] FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name <> 'dbo'").ToArrayAsync();
        var held = new Dictionary<string, string>();
        foreach (var table in tables) held[table] = (await database.Database.SqlQueryRaw<string>($"SELECT ISNULL((SELECT * FROM {table} FOR JSON PATH), '') AS [Value]").ToArrayAsync()).Single();
        return held;
    }

    private static async Task<NewPatchRecord> GatherAsync(TheSite site)
    {
        site.Now = site.Now.AddMinutes(1);
        await site.Get<IBus>().Publish(new GatherPatchCommand());
        var patch = await site.Send(new GetNewPatchQuery());
        for (var i = 0; i < 300 && !(patch.Gathering is { IsOver: true } gathering && gathering.BeganAt == site.Now); i++)
        {
            await Task.Delay(100);
            patch = await site.Send(new GetNewPatchQuery());
        }

        return patch;
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task AnImportThatReadsAndAPlanShareOneAccountAndNeverItsLanguage()
    {
        await using var site = await TheSite.WithItsBus(fixture);
        GivenTheOutside(site);

        using (await site.Get<AccountLanguage>().KeepEnglish(CancellationToken.None))
            Assert.StartsWith("The weekly import is reading", (await GatherAsync(site)).Gathering!.StoppedBy);

        Assert.Null((await GatherAsync(site)).Gathering!.StoppedBy);
        Assert.True(site.Get<AccountLanguage>().KeepEnglish(CancellationToken.None).IsCompletedSuccessfully);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    [Trait("Verifies", "PATCH-006")]
    public async Task AWholeGatheringIsThereOverTheBusAndChangesNoTable()
    {
        await using var site = await TheSite.WithItsBus(fixture);
        GivenTheOutside(site);
        var before = await EveryTable();

        var patch = await GatherAsync(site);

        Assert.Null(patch.Gathering!.StoppedBy);
        Assert.Equal(("1.05.0", 0), (patch.Plan!.Version, patch.Plan.Disagreements));
        Assert.Equal(new PatchInBrief("1.04.0", new DateOnly(2026, 12, 23), 1, 1), patch.LastIn);
        Assert.Equal([("Skyfall", "스카이폴", PatchStanding.New, "0"), ("Bamboo", "뱀부", PatchStanding.Joins, "3")], patch.Plan.Songs.Select(song => (song.Name, song.KoreanName!, song.Standing, $"{song.Charts.Count(chart => chart.Joins != null)}")));
        Assert.Equal([_rise[7], _rise[13], _rise[17], null], patch.Plan.Songs[1].Charts.Select(chart => chart.Joins));
        var after = await EveryTable();
        Assert.NotEmpty(before["[scores].[Song]"]);
        Assert.Equal(before, after);
    }
}
