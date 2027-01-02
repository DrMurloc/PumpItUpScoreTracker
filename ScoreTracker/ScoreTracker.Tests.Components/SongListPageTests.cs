using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartList;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;
using static ScoreTracker.Tests.Components.SongPages;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SongListPageTests : ComponentTestBase
{
    private static readonly Chart[] OfSlam = [OnPhoenix2("Slam", ChartType.Single, 18), OnPhoenix2("Slam", ChartType.Double, 22), OnPhoenix2("Slam", ChartType.Single, 9)];

    private readonly DefaultHttpContext _request = new();
    private readonly List<GetSongListQuery> _asked = [];
    private readonly List<GetMixNumbersQuery> _counted = [];
    private Func<GetSongListQuery, SongListPage> _answers = TwoSongs;
    private bool _isLive;

    public SongListPageTests()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetSongListQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<SongListPage> query, CancellationToken _) =>
        {
            _asked.Add((GetSongListQuery)query);
            return _answers((GetSongListQuery)query);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetMixNumbersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<MixNumbers> query, CancellationToken _) =>
        {
            _counted.Add((GetMixNumbersQuery)query);
            return new MixNumbers(new Dictionary<MixEnum, int> { [XX] = 31, [Phoenix2] = 2 }, null);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new PlayersCharts(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid> { OfSlam[0].Id }, new HashSet<Guid>(), new HashSet<Guid>()));
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialPopularityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Services.AddMemoryCache();
        Services.AddLogging();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        Services.AddScoped<ShellContext>();
        ComponentFactories.Add(type => !_isLive && type == typeof(LiveChartList), _ => new NotLiveYet());
        ComponentFactories.AddStub<ChartDetailsDialog>(given => $"<div data-details>{given.Get(d => d.Chart).DifficultyString} {given.Get(d => d.Mix)} {string.Join(' ', given.Get(d => d.List)!().Select(each => each.Chart.DifficultyString))}</div>");
    }

    private static Chart OnPhoenix2(string song, ChartType type, int level) => AChart(ASong(song, "Novasonic"), type, Phoenix2, null, On(Phoenix2, level)).Chart;

    private static SongListPage TwoSongs(GetSongListQuery asked) => new([new SongInAList(OfSlam[0].Song, [XX, Phoenix2], OfSlam[..2], OfSlam[2..]) { Credit = By("Novasonic") }, new SongInAList(ASong("Bee", "BanYa"), [Prex3], [OnPhoenix2("Bee", ChartType.Single, 20)], [])], 2, 1, Known)
    {
        Filter = asked.Filter ?? "", WrittenFilter = asked.Filter ?? "", EachList = new Dictionary<Listed, int> { [Listed.Charts] = 1_274, [Listed.Songs] = 2, [Listed.SongArtists] = 31, [Listed.StepArtists] = 9, [Listed.Mixes] = 33 }
    };

    private static SongListPage None(GetSongListQuery asked) => new([], 0, 1, Known) { Filter = asked.Filter ?? "", WrittenFilter = asked.Filter ?? "" };

    private IRenderedComponent<FirstChartList> First(string query = "")
    {
        SetRendererInfo(new RendererInfo("Static", false));
        _isLive = false;
        _request.Request.QueryString = new QueryString(query);
        return RenderComponent<FirstChartList>(p => p.Add(list => list.Of, Listed.Songs).AddCascadingValue<HttpContext>(_request));
    }

    private IRenderedComponent<LiveChartList> Live(string query = "")
    {
        SetRendererInfo(new RendererInfo("Server", true));
        _isLive = true;
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/Songs{query}");
        return RenderComponent<LiveChartList>(p => p.Add(list => list.Of, Listed.Songs).Add(list => list.Opens, Guid.NewGuid()));
    }

    private static string Decoded(string? address) => Uri.UnescapeDataString(address!).Replace('+', ' ');

    private static string Read(IElement element) => string.Join(' ', element.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "SONGPAGE-009")]
    public void ItsFirstAnswerIsACardForEachSongWithItsChartsAndNoneOfWhatOnlyChartsHave()
    {
        var page = First();

        Assert.Equal("Songs", Read(page.Find("h1")));
        Assert.Equal([("Slam", "/Songs/slam"), ("Bee", "/Songs/bee")], page.FindAll(".piu-songcard .name").Select(name => (Read(name), name.GetAttribute("href")!)));
        Assert.Equal(["/Charts/phoenix-2/slam/s18", "/Charts/phoenix-2/slam/d22"], page.FindAll(".piu-songcard")[0].QuerySelectorAll(".ball").Select(ball => ball.GetAttribute("href")));
        Assert.Equal(["passed", null], page.FindAll(".piu-songcard")[0].QuerySelectorAll(".ball").Select(ball => ball.GetAttribute("data-state")));
        Assert.Equal(["Novasonic", "Artist unknown"], page.FindAll(".piu-songcard .by").Select(Read));
        Assert.Equal("/Artists/novasonic", page.Find(".piu-songcard .by a").GetAttribute("href"));
        Assert.Contains("XX, 2019", Read(page.FindAll(".piu-songcard .life")[0]));
        Assert.Contains("2 songs with", Read(page.Find(".cl-search")));
        Assert.Empty(page.FindAll(".piu-quick, .cl-csv"));
        Assert.Equal((Phoenix2, SongListSort.Name, 24, 1), (_asked.Single().InView, _asked.Single().Sort, _asked.Single().PageSize, _asked.Single().Page));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartListQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-025")]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-023")]
    public void EachListLeadsToTheOtherWithWhatsAskedAndNeitherTheSortNorThePage()
    {
        var page = First("?Mixes=All&You=1&Text=slam&Filter=level > S10&Sort=First mix&Page=2");

        var tabs = page.FindAll(".cl-tabs > a");
        Assert.Equal(["Charts1,274", "Songs", "Song Artists31", "Step Artists9", "Mixes33"], tabs.Select(Read));
        Assert.Equal(["/Charts?Mixes=All&Text=slam&Filter=level > S10&You=1", "/Songs?Mixes=All&Text=slam&Filter=level > S10&You=1&Sort=First mix", "/Artists?Mixes=All&Text=slam&Filter=level > S10&You=1", "/StepArtists?Mixes=All&Text=slam&Filter=level > S10&You=1", "/Mixes?Mixes=All&Text=slam&Filter=level > S10&You=1"], tabs.Select(tab => Decoded(tab.GetAttribute("href"))));
        Assert.Equal([null, "page", null, null, null], tabs.Select(tab => tab.GetAttribute("aria-current")));
        Assert.Equal([("Charts1,274", "false"), ("Songs2", "true"), ("Song Artists31", "false"), ("Step Artists9", "false"), ("Mixes33", "false")], page.FindAll(".cl-others > a").Select(list => (Read(list), list.GetAttribute("aria-checked")!)));
        Assert.Equal((Listed.Songs, "slam", "level > S10"), (_counted.Single().Of, _counted.Single().Text, _counted.Single().Filter));
        Assert.Contains("31 songs", page.Markup);
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-001")]
    [InlineData("", "Name, A to Z", SongListSort.Name, false)]
    [InlineData("?Mixes=All&You=1", "Name, A to Z", SongListSort.Name, false)]
    [InlineData("?Sort=First mix", "First mix, newest first", SongListSort.FirstMix, false)]
    [InlineData("?Sort=Mixes it was on~back", "Mixes it was on, fewest first", SongListSort.MixesItWasOn, true)]
    [InlineData("?Sort=charts found", "Charts found, most first", SongListSort.ChartsFound, false)]
    [InlineData("?Sort=BPM~back", "BPM, slowest first", SongListSort.Bpm, true)]
    [InlineData("?Sort=Length", "Length, longest first", SongListSort.Length, false)]
    [InlineData("?Sort=Popularity", "Name, A to Z", SongListSort.Name, false)]
    public void ItHasSixSortsOfItsOwnAndOpensOnItsName(string query, string label, SongListSort sort, bool isTurnedRound)
    {
        var page = First(query);

        Assert.Equal(label, Read(page.Find(".cl-sort")));
        Assert.Equal((sort, isTurnedRound), (_asked.Single().Sort, _asked.Single().IsTurnedRound));
        Assert.Equal(["Name", "First mix", "Mixes it was on", "Charts found", "BPM", "Length"], page.FindAll(".cl-shown .by").Select(Read));
        Assert.DoesNotContain(page.FindAll(".cl-shown > a"), way => way.GetAttribute("href")!.StartsWith("/Charts"));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-001")]
    [InlineData(UiDensity.Comfortable, ".piu-songcard")]
    [InlineData(UiDensity.Compact, ".piu-songtile")]
    [InlineData(UiDensity.Table, ".piu-songrow")]
    public async Task ItsLookIsRememberedByItself(UiDensity look, string drawn)
    {
        UiSettings.Setup(s => s.GetSetting("Density__Songs", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(look.ToString());
        UiSettings.Setup(s => s.GetSetting("Density__Charts", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(nameof(UiDensity.Comfortable));

        var live = Live();
        await live.InvokeAsync(() => live.FindComponent<ChartListView>().Instance.DensityChanged.InvokeAsync(UiDensity.Compact));

        Assert.Equal(2, First().FindAll(drawn).Count);
        UiSettings.Verify(s => s.SetSetting("Density__Songs", nameof(UiDensity.Compact), It.IsAny<CancellationToken>()), Times.Once);
        UiSettings.Verify(s => s.SetSetting("Density__Charts", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "DETAILS-001")]
    [Trait("Verifies", "DETAILS-023")]
    public async Task APressOnABubbleOpensTheChartWithTheOthersOnItsCard()
    {
        var page = Live();

        var isOpen = await page.InvokeAsync(() => page.Instance.Open(OfSlam[1].Id, 0));
        var isAnotherOpen = await page.InvokeAsync(() => page.Instance.Open(OfSlam[2].Id, 0));

        Assert.Equal((true, false), (isOpen, isAnotherOpen));
        Assert.Equal("D22 Phoenix2 S18 D22", page.Find("[data-details]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "CHLIST-007")]
    public async Task WhatsTypedStandsInItsOwnAddress()
    {
        var page = Live("?Mixes=All");

        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnType.InvokeAsync("slam"));

        Assert.Equal("/Songs?Mixes=All&Text=slam", Decoded(page.Find("[data-cl-live]").GetAttribute("data-address")));
        Assert.Equal("slam", _asked[^1].Text);
        Assert.Equal(Listed.Songs, page.FindComponent<FilterDrawer>().Instance.Of);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-022")]
    public async Task WhereAQuickFilterCantGoAlongItsBarIsCountedAnewAndUntilTheListIsThereTheAddressSaysWhereTheFilterIsFrom()
    {
        _answers = asked => asked.FilterIsFrom == null ? TwoSongs(asked) : TwoSongs(asked) with { Filter = "", WrittenFilter = "", HasOtherQuickFiltersOn = true };
        var page = Live("?Mixes=prime-2&Filter=version = '2.05.0'");
        page.WaitForAssertion(() => Assert.Single(_counted));

        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnSlide.InvokeAsync(new MixLook([FirstDanceFloor], false, default)));

        Assert.Equal("/Songs?Mixes=the-1st-dance-floor", Decoded(page.Find("[data-cl-live]").GetAttribute("data-address")));
        page.WaitForAssertion(() => Assert.Equal((2, "", FirstDanceFloor), (_counted.Count, _counted[^1].Filter, _counted[^1].Mixes.Single())));

        First("?Mixes=All&Filter=passed = false&FilterFrom=phoenix-2");
        Assert.Equal(("passed = false", Phoenix2), (_asked[^1].Filter, _asked[^1].FilterIsFrom?.Single()));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-010")]
    [Trait("Verifies", "SONGPAGE-001")]
    [InlineData("?Text=adios", "Nothing is called “adios” on Phoenix 2")]
    [InlineData("?Filter=level = S29", "No song on Phoenix 2 fits")]
    [InlineData("?Mixes=All&Filter=level = S29", "No song on any mix fits")]
    [InlineData("?Mixes=xx,prime&Filter=level = S29", "No song on these mixes fits")]
    public void WhereNothingFitsItSaysThatNoSongDoesAndNamesThoseOfOtherMixes(string query, string says)
    {
        _answers = asked => asked.Mixes.Count > 2 && !query.Contains("All") ? new([new SongInAList(ASong("Adios", "Everglow"), [Prime2, XX], [AChart(ASong("Adios", "Everglow"), ChartType.Single, XX, null, On(XX, 10)).Chart], [])], 1, 1, Known) : None(asked);

        var page = Live(query);

        Assert.Equal(says, Read(page.Find(".cl-none > h2")));
        Assert.Equal(query.Contains("All") ? [] : ["1 on other mixes"], page.FindAll(".cl-none .piu-btn").Select(Read));
        Assert.Equal(query.Contains("Mixes") ? [] : ["/Songs/adios"], page.FindAll(".cl-elsewhere a").Select(song => song.GetAttribute("href")));
        Assert.StartsWith("/Songs", page.Find(".cl-none > .over").GetAttribute("href"));
    }

    private sealed class NotLiveYet : ComponentBase
    {
        [Parameter] public Guid Opens { get; set; }

        [Parameter] public Listed Of { get; set; }
    }
}
