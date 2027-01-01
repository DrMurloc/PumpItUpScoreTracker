using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CsvHelper;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Api;

public sealed class ChartsExportControllerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IFeatureToggleReader> _toggles = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();
    private SearchChartsQuery? _lastQuery;

    public ChartsExportControllerTests()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ChartSearchResultPage>, CancellationToken>((q, _) => _lastQuery = (SearchChartsQuery)q)
            .ReturnsAsync(new ChartSearchResultPage(new[] { MakeResult() }, 1));
    }

    private static ChartSearchResult MakeResult(Guid? chartId = null, string songName = "=SUM(A1), \"Danger\"",
        Bpm? bpm = null, MixEnum mix = MixEnum.Phoenix)
    {
        var chart = new Chart(chartId ?? Guid.NewGuid(), MixEnum.Phoenix,
            new Song(songName, SongType.Arcade, new Uri("https://piu.test/a.png"),
                TimeSpan.FromSeconds(125), "BanYa", bpm ?? Bpm.From(160, 160)),
            ChartType.Double, 19, mix, null, 700);
        return new ChartSearchResult(chart, MixEnum.XX,
            Array.Empty<ChartBadge>(), 10.5m, TierListCategory.Hard, null, null, 19.6, null, 40, 1,
            new ChartSearchMyState(950000, PhoenixLetterGrade.AAA, null, null, null, false,
                true, DateTimeOffset.Parse("2026-06-01T00:00:00Z")));
    }

    private ChartsExportController BuildController(string queryString)
    {
        var controller = new ChartsExportController(_mediator.Object, _currentUser.Object, _uiSettings.Object,
            new ChartListAddressReader(_mediator.Object, Mock.Of<IDateTimeOffsetAccessor>()),
            new FeatureGate(_toggles.Object, _currentUser.Object))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        controller.Request.QueryString = new QueryString(queryString);
        return controller;
    }

    private void SignIn()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/a.png"), null));
    }

    private List<GetChartListQuery> SeedList(params ChartSearchResult[] charts)
    {
        _toggles.Setup(t => t.IsOnFor(FeatureToggle.EveryMix, It.IsAny<User?>())).Returns(true);
        var asked = new List<GetChartListQuery>();
        _mediator.Setup(m => m.Send(Capture.In(asked), It.IsAny<CancellationToken>())).ReturnsAsync(new ChartListPage(charts, charts.Length, 1));
        return asked;
    }

    private static string Content(IActionResult result)
    {
        var bytes = Assert.IsType<FileContentResult>(result).FileContents;
        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true);
        return reader.ReadToEnd();
    }

    [Fact]
    [Trait("Verifies", "EXPORT-005")]
    public async Task TheFilteredSetExportsUnpagedWithStableHeaders()
    {
        var result = await BuildController("?LevelMin=19&Columns=Song,Level,Mix").Export(CancellationToken.None);

        var csv = Content(result);
        Assert.StartsWith("Song,Level,Mix", csv);
        Assert.Null(_lastQuery!.Page);
        Assert.Equal(19, _lastQuery.LevelMin);
    }

    [Theory]
    [InlineData("?Mix=Phoenix2&Text=slam&Filter=level%20%3E%3D%20S18&Sort=BPM~back&Page=2&Columns=Song", "slam",
        "level >= S18", ChartSearchSort.Bpm, true)]
    [InlineData("?Mix=Phoenix2&Song=slam&LevelMin=18&State=Unplayed&Sort=Name&Columns=Song", "slam",
        "level >= 18 and played = false", ChartSearchSort.Name, false)]
    [InlineData("?Mix=Phoenix2&Text=slam&Filter=level%20%3E%3D%20S18&Sort=Yours%20first~back&Columns=Song", "slam",
        "level >= S18", ChartSearchSort.YoursFirst, true)]
    [Trait("Verifies", "EXPORT-005")]
    public async Task WithEveryMixOnTheFileHoldsWhatTheListShowsForTheSameAddress(string query, string text,
        string filter, ChartSearchSort sort, bool isTurnedRound)
    {
        SignIn();
        _toggles.Setup(t => t.IsOnFor(FeatureToggle.EveryMix, It.IsAny<User?>())).Returns(true);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var asked = new List<GetChartListQuery>();
        _mediator.Setup(m => m.Send(Capture.In(asked), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartListPage([MakeResult(songName: "Slam"), MakeResult(songName: "1950")], 2, 1));

        var csv = Content(await BuildController(query).Export(CancellationToken.None));

        Assert.Equal(["Song", "Slam", "1950"], csv.TrimEnd().Split('\n').Select(line => line.TrimEnd()));
        var only = Assert.Single(asked);
        Assert.Equal([MixEnum.Phoenix2], only.Mixes);
        Assert.Equal((text, filter, sort, isTurnedRound, null), (only.Text, only.Filter, only.Sort, only.IsTurnedRound, only.Page));
        Assert.Null(_lastQuery);
    }

    [Theory]
    [Trait("Verifies", "EXPORT-005")]
    [Trait("Verifies", "EXPORT-006")]
    [Trait("Verifies", "EXPORT-012")]
    [InlineData("?Mix=Phoenix2&Mixes=All", 33, ChartSearchSort.MixesItStoodOn, "charts_all-mixes.csv")]
    [InlineData("?Mix=Rise&Mixes=nx-new-xenesis..fiesta-2", 6, ChartSearchSort.Level, "charts_nx-new-xenesis_to_fiesta-2.csv")]
    [InlineData("?Mix=Phoenix2&Mixes=nx-new-xenesis,nx2-next-xenesis", 2, ChartSearchSort.Level, "charts_nx-new-xenesis_to_nx2-next-xenesis.csv")]
    [InlineData("?Mix=Phoenix2&Mixes=fiesta,prime,rise", 3, ChartSearchSort.Level, "charts_3-mixes.csv")]
    [InlineData("?Mixes=xx", 1, ChartSearchSort.Level, "charts_xx.csv")]
    [InlineData("?Mix=Rise&Mixes=pong", 1, ChartSearchSort.Level, "charts_rise.csv")]
    [InlineData("?Mix=Phoenix2&Mixes=All&You=1", 33, ChartSearchSort.YoursFirst, "charts_all-mixes.csv")]
    [InlineData("?Mix=Phoenix2&Mixes=All&You=1&Sort=Level", 33, ChartSearchSort.Level, "charts_all-mixes.csv")]
    public async Task AFileIsForTheMixesItsAddressNamesInTheListsOrder(string query, int mixes, ChartSearchSort sort, string file)
    {
        SignIn();
        var asked = SeedList(MakeResult());

        var result = await BuildController(query).Export(CancellationToken.None);

        var only = Assert.Single(asked);
        Assert.Equal((mixes, sort, false), (only.Mixes.Count, only.Sort, only.IsTurnedRound));
        Assert.Equal(file, Assert.IsType<FileContentResult>(result).FileDownloadName);
    }

    [Theory]
    [Trait("Verifies", "EXPORT-005")]
    [InlineData("?Mix=Phoenix2&Sort=My%20grade~back", ChartSearchSort.Level)]
    [InlineData("?Mixes=All&You=1", ChartSearchSort.MixesItStoodOn)]
    public async Task AVisitorsFileRunsTheWayTheirListDoesWithoutASortAboutThem(string query, ChartSearchSort sort)
    {
        var asked = SeedList(MakeResult());

        await BuildController(query).Export(CancellationToken.None);

        Assert.Equal((sort, false), (Assert.Single(asked).Sort, asked[0].IsTurnedRound));
    }

    [Fact]
    [Trait("Verifies", "EXPORT-006")]
    [Trait("Verifies", "EXPORT-007")]
    [Trait("Verifies", "EXPORT-009")]
    public async Task OverSeveralMixesAColumnOneOfThemCarriesIsBlankWhereTheRowsMixDoesnt()
    {
        SignIn();
        var (onPhoenix2, onRise) = (MakeResult(songName: "Slam", mix: MixEnum.Phoenix2), MakeResult(songName: "1948", mix: MixEnum.Rise));
        var onXx = MakeResult(songName: "Pick", mix: MixEnum.XX) with { My = new ChartSearchMyState(null, null, null, XXLetterGrade.SS, null, false, true, null) };
        SeedList(onPhoenix2, onRise, onXx);
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerChartPlayCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [onPhoenix2.Chart.Id] = 7, [onRise.Chart.Id] = 9 });

        var csv = Content(await BuildController("?Mixes=All&Columns=Song,Level,Mix,MyPhoenixScore,MyLegacyGrade,MyPlayCount").Export(CancellationToken.None))
            .TrimEnd().Split('\n').Select(line => line.TrimEnd()).ToArray();

        Assert.Equal(["Song,Level,Mix,MyPhoenixScore,MyLegacyGrade,MyPlayCount", "Slam,19,Phoenix 2,950000,,7", "1948,19,Rise,950000,,", "Pick,19,XX,,SS,"], csv);
        Assert.Equal("Song", Content(await BuildController("?Mixes=xx,prime&Columns=Song,MyPhoenixScore,MyPlayCount").Export(CancellationToken.None)).Split('\n')[0].TrimEnd());
    }

    [Fact]
    public async Task WithEveryMixOffTheFileIsForOneMixWhateverTheAddressNames()
    {
        var result = await BuildController("?Mix=Phoenix2&Mixes=All&Columns=Song").Export(CancellationToken.None);

        Assert.Equal((MixEnum.Phoenix2, "charts_phoenix-2.csv"), (_lastQuery!.Mix, Assert.IsType<FileContentResult>(result).FileDownloadName));
    }

    [Theory]
    [InlineData("?Columns=Song,Level", false, "Song,Level|\"'=SUM(A1), \"\"Danger\"\"\",19")]
    [InlineData("?Columns=ScoreCount", true, "ScoreCount|40")]
    [InlineData("?Columns=Level,pgcount", true, "Level,PgCount|19,1")]
    [Trait("Verifies", "EXPORT-008")]
    public async Task ScoresAreCountedOnlyForAFileThatHoldsTheCounts(string query, bool counted, string file)
    {
        var result = await BuildController(query).Export(CancellationToken.None);

        Assert.Equal(counted, _lastQuery!.IncludeScoreCounts);
        Assert.Equal(file.Split('|'), Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()));
    }

    [Theory]
    [InlineData("?Columns=Song", null, MixEnum.Phoenix)]
    [InlineData("?Columns=Song", "", MixEnum.Phoenix)]
    [InlineData("?Columns=Song", "Phoenix2", MixEnum.Phoenix2)]
    [InlineData("?Columns=Song&Mix=prime", "Phoenix2", MixEnum.Prime)]
    [Trait("Verifies", "EXPORT-006")]
    public async Task WithoutAMixTheFileIsForTheAccountsMixAndForPhoenixWhenThereIsNone(string query,
        string? savedMix, MixEnum expected)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(savedMix != null);
        _currentUser.SetupGet(c => c.User)
            .Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        _uiSettings.Setup(u => u.GetSetting(IUiSettingsAccessor.MixSettingKey, It.IsAny<CancellationToken>(), null))
            .ReturnsAsync(savedMix == "" ? null : savedMix);

        await BuildController(query).Export(CancellationToken.None);

        Assert.Equal(expected, _lastQuery!.Mix);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-011")]
    public async Task FormulaInjectionAndQuotingAreEscaped()
    {
        var result = await BuildController("?Columns=Song").Export(CancellationToken.None);

        var lines = Content(result).TrimEnd().Split('\n');
        Assert.Equal("\"'=SUM(A1), \"\"Danger\"\"\"", lines[1].TrimEnd());
    }

    [Fact]
    [Trait("Verifies", "EXPORT-012")]
    public async Task TheFileIsUtf8WithAByteOrderMark()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(
                new[] { MakeResult(songName: "Simon Says, EURODANCE!! (feat. Sara☆M)") }, 1));

        var result = await BuildController("?Columns=Song").Export(CancellationToken.None);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("text/csv; charset=utf-8", file.ContentType);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, file.FileContents.Take(3).ToArray());
        Assert.Equal("Song", Encoding.UTF8.GetString(file.FileContents, 3, 4));
        Assert.Contains("Sara☆M", Content(result));
    }

    [Fact]
    [Trait("Verifies", "EXPORT-008")]
    [Trait("Verifies", "EXPORT-011")]
    public async Task ASongNameWithACommaReadsBackAsOneField()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(new[] { MakeResult(songName: "Dizzy Dance, Street Light") }, 1));

        var result = await BuildController("?Columns=Song,Type,Level").Export(CancellationToken.None);

        using var csv = new CsvReader(new StringReader(Content(result)), CultureInfo.InvariantCulture);
        Assert.True(csv.Read());
        csv.ReadHeader();
        Assert.True(csv.Read());
        Assert.Equal(3, csv.Parser.Count);
        Assert.Equal("Dizzy Dance, Street Light", csv.GetField("Song"));
        Assert.Equal("D", csv.GetField("Type"));
        Assert.Equal("19", csv.GetField("Level"));
        Assert.False(csv.Read());
    }

    [Fact]
    [Trait("Verifies", "EXPORT-008")]
    public async Task ABpmThatChangesIsWrittenAsItsLowestAndItsHighest()
    {
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(new[] { MakeResult(bpm: Bpm.From(100, 440)) }, 1));

        var result = await BuildController("?Columns=BPM").Export(CancellationToken.None);

        Assert.Equal(new[] { "BPM", "100 ~ 440" },
            Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()));
    }

    [Fact]
    [Trait("Verifies", "EXPORT-007")]
    public async Task AnonymousCallersHaveMyColumnsSilentlyDropped()
    {
        var result = await BuildController("?Columns=Song,MyPhoenixScore").Export(CancellationToken.None);

        Assert.Equal("Song", Content(result).Split('\n')[0].TrimEnd());
    }

    [Fact]
    [Trait("Verifies", "EXPORT-009")]
    public async Task SignedInCallersExportTheirLinkedMixState()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(
            Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/a.png"), null));

        var result = await BuildController("?Columns=MyPhoenixScore").Export(CancellationToken.None);

        var lines = Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()).ToArray();
        Assert.Equal("MyPhoenixScore", lines[0]);
        Assert.Equal("950000", lines[1]);
        Assert.Equal(_lastQuery!.UserId, _currentUser.Object.User.Id);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-007")]
    public async Task ColumnsWriteInRegistryOrderRegardlessOfRequestOrder()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(
            Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/a.png"), null));

        var result = await BuildController("?Columns=Mix,Level,MyPhoenixScore")
            .Export(CancellationToken.None);

        var lines = Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()).ToArray();
        Assert.Equal(2, lines.Length);
        Assert.Equal("Level,Mix,MyPhoenixScore", lines[0]);
        Assert.Equal("19,Phoenix,950000", lines[1]);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-009")]
    public async Task PumbilityPricesTheRecordWithTheMixFormula()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(
            Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/a.png"), null));

        var result = await BuildController("?Columns=Pumbility").Export(CancellationToken.None);

        var lines = Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()).ToArray();
        Assert.Equal("Pumbility", lines[0]);
        var expected = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, true)
            .GetScore(MakeResult().Chart, 950000, PhoenixPlate.RoughGame, false);
        Assert.Equal(expected.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), lines[1]);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-009")]
    public async Task PlayCountReadsTheJournalOnPhoenix2Only()
    {
        var user = Guid.NewGuid();
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(
            user, "Tester", true, null, new Uri("https://piu.test/a.png"), null));
        var chartId = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(new[] { MakeResult(chartId, mix: MixEnum.Phoenix2) }, 1));
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerChartPlayCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [chartId] = 7 });

        var result = await BuildController("?Mix=Phoenix2&Columns=MyPlayCount").Export(CancellationToken.None);

        var lines = Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()).ToArray();
        Assert.Equal("MyPlayCount", lines[0]);
        Assert.Equal("7", lines[1]);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-007")]
    public async Task PlayCountIsNotOfferedOnPhoenixAndCostsNoRead()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(
            Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/a.png"), null));

        var result = await BuildController("?Mix=Phoenix&Columns=Song,MyPlayCount").Export(CancellationToken.None);

        Assert.Equal("Song", Content(result).Split('\n')[0].TrimEnd());
        _mediator.Verify(m => m.Send(It.IsAny<GetPlayerChartPlayCountsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-010")]
    public async Task APiuCenterBundleExpandsToItsWholeFamilyFromTheCatalog()
    {
        var chartId = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<SearchChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartSearchResultPage(new[] { MakeResult(chartId) }, 1));
        _mediator.Setup(m => m.Send(It.IsAny<GetChartMetricNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                "data_version", "nps", "difficulty_prediction", "sustain_time",
                "time_under_tension", "last_segment_is_peak", "badge_fraction:run"
            });
        _mediator.Setup(m => m.Send(It.IsAny<GetChartMetricsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyDictionary<string, decimal>>
            {
                [chartId] = new Dictionary<string, decimal>
                {
                    ["difficulty_prediction"] = 18.42m,
                    ["sustain_time"] = 61m
                }
            });

        var result = await BuildController("?Columns=Level,ChartAnalysis").Export(CancellationToken.None);

        var lines = Content(result).TrimEnd().Split('\n').Select(l => l.TrimEnd()).ToArray();
        Assert.Equal("Level,pc:difficulty_prediction,pc:last_segment_is_peak,pc:sustain_time,pc:time_under_tension",
            lines[0]);
        Assert.Equal("19,18.42,,61,", lines[1]);
    }

    [Fact]
    public async Task NoBundleMeansTheMetricMapIsNeverRead()
    {
        await BuildController("?Columns=Song").Export(CancellationToken.None);

        _mediator.Verify(m => m.Send(It.IsAny<GetChartMetricsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "EXPORT-007")]
    public async Task PumbilityIsNotOfferedOnALegacyMixWhereItHasNoFormula()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new User(
            Guid.NewGuid(), "Tester", true, null, new Uri("https://piu.test/a.png"), null));

        var result = await BuildController("?Mix=XX&Columns=Song,Pumbility").Export(CancellationToken.None);

        Assert.Equal("Song", Content(result).Split('\n')[0].TrimEnd());
    }
}
