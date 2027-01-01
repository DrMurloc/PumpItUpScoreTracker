using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetSongListHandlerTests : FilterHandlerTestBase
{
    private static readonly MixEnum[] EveryMix = Enum.GetValues<MixEnum>();

    public GetSongListHandlerTests()
    {
        Charts.Setup(c => c.GetSongNames(It.IsAny<Name>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Name, Name> { ["Bee"] = "비" });
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "CHLIST-025")]
    public async Task ASongIsListedOnceWithTheChartsThatFitAndBesideItItsOthersOnTheMix()
    {
        Seed(AChart("1948", 18), AChart("1948", 21), AChart("1948", 24), AChart("1948", 27, Phoenix), AChart("Bee", 20), AChart("Conflict", 25));

        var page = await List([Phoenix2], filter: "level between S20-S24");
        var all = await List([Phoenix2]);

        Assert.Equal(["1948: S21 S24, others S18, lit Phoenix2", "Bee: S20, others , lit Phoenix2"], page.Songs.Select(Said));
        Assert.Equal((2, 3, 2), (page.Count, page.EachList[Listed.Charts], page.EachList[Listed.Songs]));
        Assert.Equal(["1948: S18 S21 S24, others ", "Bee: S20, others ", "Conflict: S25, others "], all.Songs.Select(Said));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-001")]
    [InlineData(SongListSort.Name, "Ash Birch Cedar élan", "élan Cedar Birch Ash")]
    [InlineData(SongListSort.FirstMix, "Birch élan Cedar Ash", "Ash Cedar Birch élan")]
    [InlineData(SongListSort.MixesItWasOn, "Ash Cedar Birch élan", "Birch élan Cedar Ash")]
    [InlineData(SongListSort.ChartsFound, "Cedar Ash Birch élan", "Ash Birch élan Cedar")]
    [InlineData(SongListSort.Bpm, "élan Ash Cedar Birch", "Cedar Ash élan Birch")]
    [InlineData(SongListSort.Length, "Cedar Ash Birch élan", "Ash Cedar Birch élan")]
    public async Task EachSortRunsItsOwnWayFirstAndWhatNobodyKnowsComesLast(SongListSort sort, string first, string turned)
    {
        var ash = Lasting(90, ALife("Ash", chart => chart.WithBpm(150, 150), (Prime2, 20), (XX, 20), (Phoenix2, 20)));
        var birch = Lasting(0, ALife("Birch", null, (Phoenix2, 20)));
        var cedar = Lasting(150, ALife("Cedar", chart => chart.WithBpm(100, 120), (XX, 20), (Phoenix2, 20)));
        var elan = Lasting(0, ALife("élan", chart => chart.WithBpm(90, 200), (Phoenix2, 20)));
        SeedCatalog(Catalogs.Of(
            [new VersionStamp(Prime2, "1.00.0", new DateOnly(2016, 1, 1), 10), new VersionStamp(XX, "1.00.0", new DateOnly(2019, 1, 1), 10), new VersionStamp(Phoenix2, "1.00.0", new DateOnly(2026, 1, 1), 10)],
            [.. ash, .. birch, .. cedar, .. elan, cedar[1] with { Id = Guid.NewGuid(), Level = 5 }]));

        Assert.Equal(first, string.Join(' ', (await List([Phoenix2], sort: sort)).Songs.Select(song => song.Song.Name)));
        Assert.Equal(turned, string.Join(' ', (await List([Phoenix2], sort: sort, isTurnedRound: true)).Songs.Select(song => song.Song.Name)));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "CHLIST-025")]
    [InlineData("bee", "Bee", 1)]
    [InlineData("비", "Bee", 1)]
    [InlineData("banya", "Bee", 1)]
    [InlineData("s24", "1948", 1)]
    [InlineData("sunny", "", 1)]
    [InlineData("SLMA", "1948", 2)]
    public async Task TheSearchFindsASongByItsNamesAndItsArtistsAndNeverByWhoMadeTheSteps(string text, string songs, int charts)
    {
        Seed(AChart("Bee", 20, more: chart => chart.WithArtist("BanYa").WithStepArtist("EXC")), AChart("1948", 21, more: chart => chart.WithArtist("SLAM").WithStepArtist("SUNNY")), AChart("1948", 24, more: chart => chart.WithArtist("SLAM").WithStepArtist("EXC")));

        var page = await List([Phoenix2], text: text);

        Assert.Equal(songs, string.Join(' ', page.Songs.Select(song => song.Song.Name)));
        Assert.Equal((page.Count, charts), (page.EachList[Listed.Songs], page.EachList[Listed.Charts]));
        Assert.Equal(text == "SLMA" ? "slam" : null, page.Meant);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    public async Task OverSeveralMixesItsBubblesAreThoseOfTheMixInViewUntilSomethingIsAskedAndTheOthersStandBeside()
    {
        Seed([.. ALife("Slam", null, (XX, 17), (Phoenix2, 18)), .. ALife("Slam", null, (Prime, 12), (XX, 13)), AChart("Gone", 9, Fiesta), AChart("Gone", 11, Infinity)]);

        Assert.Equal(["Gone: S9 S11, others ", "Slam: S18, others S13"], (await List(EveryMix)).Songs.Select(Said));
        Assert.Equal(["Slam: S13, others S18, lit Prime XX"], (await List(EveryMix, filter: "level = S13")).Songs.Select(Said));
        Assert.Equal(["Slam: S18, others S13"], (await List(EveryMix, text: "slam")).Songs.Select(Said));
        Assert.Equal(["Slam: S18, others S13, lit Phoenix2 XX"], (await List(EveryMix, text: "slam s18")).Songs.Select(Said));
        Assert.Equal(["Slam: S17, others S13"], (await List([Prime, XX])).Songs.Select(Said));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    public async Task ThereAreTwentyFourToAPageAndPastTheLastOneStandsTheLast()
    {
        Seed(Enumerable.Range(1, 30).Select(at => AChart($"Song {at:00}", 20)).ToArray());

        Assert.Equal((24, 30, 1, "Song 01"), Facts(await List([Phoenix2])));
        Assert.Equal((6, 30, 2, "Song 25"), Facts(await List([Phoenix2], page: 2)));
        Assert.Equal((6, 30, 2, "Song 25"), Facts(await List([Phoenix2], page: 99)));

        static (int, int, int, string) Facts(SongListPage page) => (page.Songs.Count, page.Count, page.Number, page.Songs[0].Song.Name);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-023")]
    public async Task EveryNumberBesideTheListCountsSongs()
    {
        var (first, second) = (AChart("1948", 21), AChart("1948", 24));
        Seed(first, second, AChart("Bee", 21), AChart("Bee", 9), AChart("Bee", 11, XX), AChart("Old", 3, XX));
        SeedBests(Phoenix2, PlayerOne, new RecordedPhoenixScore(first.Id, 950_000, null, false, Morning), new RecordedPhoenixScore(second.Id, 950_000, null, false, Morning));

        var numbers = await NumbersHandler().Handle(new GetMixNumbersQuery(EveryMix, PlayerOne) { Of = Listed.Songs }, CancellationToken.None);
        var options = await OptionsHandler().Handle(new GetFilterOptionsQuery(Phoenix2, PlayerOne, "level >= S20") { Of = Listed.Songs }, CancellationToken.None);
        var help = await HelpHandler().Handle(new GetPqlHelpQuery(Phoenix2, PlayerOne, "level >= S20") { Of = Listed.Songs, OffersEveryMix = true }, CancellationToken.None);
        var page = await List([Phoenix2], text: "1948", filter: "level >= S20");

        Assert.Equal((2, 2, 1), (numbers.Charts[Phoenix2], numbers.Charts[XX], numbers.Passed![Phoenix2]));
        Assert.Equal((2, 2, 2), (options.Count, options.Folders.Single(folder => folder.Level == new FilterLevel(ChartTypeCategory.Single, 21)).Left, help.Count));
        Assert.Equal((1, 2), (Assert.Single(page.Conditions).CountWithout, page.CountWithoutText));
        Assert.Equal((3, 2), ((await OptionsHandler().Handle(new GetFilterOptionsQuery(Phoenix2, null, "level >= S20"), CancellationToken.None)).Count, (await List([Phoenix2])).Count));
    }

    private Task<SongListPage> List(IReadOnlyCollection<MixEnum> mixes, string? text = null, string? filter = null, SongListSort sort = default, bool isTurnedRound = false, int page = 1) =>
        SongListHandler().Handle(new GetSongListQuery(mixes, null, Phoenix2) { Text = text, Filter = filter, Sort = sort, IsTurnedRound = isTurnedRound, Page = page }, CancellationToken.None);

    private static string Said(SongInAList song) =>
        $"{song.Song.Name}: {string.Join(' ', song.Charts.Select(chart => chart.DifficultyString))}, others {string.Join(' ', song.Others.Select(chart => chart.DifficultyString))}{(song.Lit == null ? "" : $", lit {string.Join(' ', song.Lit.Order().Select(mix => $"{mix}").Order())}")}";

    private static Chart[] Lasting(int seconds, Chart[] charts) => charts.Select(chart => chart with { Song = chart.Song with { Duration = TimeSpan.FromSeconds(seconds) } }).ToArray();

    private static Chart[] ALife(string song, Func<ChartBuilder, ChartBuilder>? more, params (MixEnum Mix, int Level)[] on)
    {
        var chart = AChart(song, on[0].Level, on[0].Mix, more: more);
        return on.Select(each => chart with { Mix = each.Mix, Level = each.Level }).ToArray();
    }
}
