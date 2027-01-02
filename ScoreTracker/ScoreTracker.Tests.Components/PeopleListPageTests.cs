using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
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

public sealed class PeopleListPageTests : ComponentTestBase
{
    private readonly DefaultHttpContext _request = new();
    private readonly List<GetPeopleListQuery> _asked = [];
    private Func<GetPeopleListQuery, PeopleListPage> _answers = SomePeople;
    private bool _isLive;

    public PeopleListPageTests()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetPeopleListQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<PeopleListPage> query, CancellationToken _) =>
        {
            _asked.Add((GetPeopleListQuery)query);
            return _answers((GetPeopleListQuery)query);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetMixNumbersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new MixNumbers(new Dictionary<MixEnum, int> { [XX] = 31, [Phoenix2] = 2 }, null));
        Services.AddMemoryCache();
        Services.AddLogging();
        Services.AddSingleton<OpenedLists>();
        Services.AddScoped<ChartListAddressReader>();
        Services.AddScoped<ShellContext>();
        ComponentFactories.Add(type => !_isLive && type == typeof(LiveChartList), _ => new NotLiveYet());
    }

    private static PeopleListPage SomePeople(GetPeopleListQuery asked)
    {
        PersonInAList[] people = asked.Of == Listed.SongArtists
            ?
            [
                new PersonInAList("MAX", "/Artists/max", 1_050) { As = asked.Text == null ? null : "SLAM", From = 2010, To = 2026, Songs = [ASong("1950", "SLAM"), ASong("Accident", "MAX")] },
                new PersonInAList("Nato", "/Artists/nato", 2) { From = 2014, To = 2014 },
                new PersonInAList("PODA", "/Songs/4nt", 1) { OnlySong = ASong("4NT", "PODA"), From = 2026, To = 2026 }
            ]
            :
            [
                new PersonInAList("NIMGO", "/StepArtists/nimgo", 4) { From = 2014, To = 2026, Levels = new Dictionary<(ChartType, int), int> { [(ChartType.Single, 1)] = 1, [(ChartType.Single, 20)] = 2, [(ChartType.HalfDouble, 20)] = 1 } },
                new PersonInAList("MANWOL", "/Songs/beat", 1) { OnlySong = ASong("Beat", "Somebody"), From = 2016, To = 2016 }
            ];
        return new PeopleListPage(people, 300, 1, people[0].Made) { Filter = asked.Filter ?? "", WrittenFilter = asked.Filter ?? "", EachList = new Dictionary<Listed, int> { [Listed.Charts] = 1_274, [Listed.Songs] = 86, [Listed.SongArtists] = 300, [Listed.StepArtists] = 9, [Listed.Mixes] = 33 } };
    }

    private IRenderedComponent<FirstChartList> First(Listed of, string query = "")
    {
        SetRendererInfo(new RendererInfo("Static", false));
        _isLive = false;
        _request.Request.QueryString = new QueryString(query);
        return RenderComponent<FirstChartList>(p => p.Add(list => list.Of, of).AddCascadingValue<HttpContext>(_request));
    }

    private IRenderedComponent<LiveChartList> Live(Listed of, string query = "")
    {
        SetRendererInfo(new RendererInfo("Server", true));
        _isLive = true;
        Services.GetRequiredService<NavigationManager>().NavigateTo($"{(of == Listed.SongArtists ? "/Artists" : "/StepArtists")}{query}");
        return RenderComponent<LiveChartList>(p => p.Add(list => list.Of, of).Add(list => list.Opens, Guid.NewGuid()));
    }

    private static string Decoded(string? address) => Uri.UnescapeDataString(address!).Replace('+', ' ');

    private static string Read(IElement element) => string.Join(' ', element.TextContent.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "ARTIST-009")]
    public void TheFirstAnswerHasEverybodyWithTheirSongsTheirYearsAndSomeJackets()
    {
        var page = First(Listed.SongArtists);

        Assert.Equal("Song Artists", Read(page.Find("h1")));
        Assert.Equal(["MAX 2010 to 2026 1,050 songs", "Nato 2014 2 songs", "PODA 4NT 1 song"], page.FindAll(".cl-people a").Select(Read));
        Assert.Equal(["/Artists/max", "/Artists/nato", "/Songs/4nt"], page.FindAll(".cl-people a").Select(person => person.GetAttribute("href")));
        Assert.Equal(2, page.FindAll(".cl-people li")[0].QuerySelectorAll("img").Length);
        Assert.Equal(["--w:1", "--w:0.0019", "--w:0.001"], page.FindAll(".cl-people .bar").Select(bar => bar.GetAttribute("style")));
        Assert.Contains("300 song artists called", Read(page.Find(".cl-search")));
        Assert.Equal((Listed.SongArtists, PeopleListSort.Made, 48, 1), (_asked.Single().Of, _asked.Single().Sort, _asked.Single().PageSize, _asked.Single().Page));
        Assert.Equal(7, page.FindAll(".piu-pager a").Count(link => link.ClassList.Contains("no")) + page.FindAll(".piu-pager [aria-current]").Count + 1);
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    public void AStepArtistShowsTheLevelsTheyWroteFor()
    {
        var page = First(Listed.StepArtists);

        Assert.Equal("Step Artists", Read(page.Find("h1")));
        Assert.Equal(["NIMGO 2014 to 2026 4 charts", "MANWOL Beat 1 chart"], page.FindAll(".cl-people a").Select(Read));
        Assert.Equal(("M0 6.25h4v5.75h-4zM95 0.5h4v11.5h-4z", "M95 12h4v5.75h-4z"), (page.Find(".cl-levels .s").GetAttribute("d"), page.Find(".cl-levels .d").GetAttribute("d")));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [InlineData(Listed.SongArtists)]
    [InlineData(Listed.StepArtists)]
    public void TheseListsHaveNoLooksNoQuickFiltersAndNoExportAndAskNothingAboutThePlayer(Listed of)
    {
        var page = First(of);

        Assert.Empty(page.FindAll(".cl-density, .cl-shown > .how, .cl-csv, .piu-quick"));
        UiSettings.Verify(s => s.GetSetting(It.Is<string>(key => key.StartsWith("Density")), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayersChartsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "CHLIST-025")]
    [InlineData(Listed.SongArtists, "", "Songs, most first", PeopleListSort.Made, false, "Songs|Name|First song")]
    [InlineData(Listed.SongArtists, "?Sort=Songs~back", "Songs, fewest first", PeopleListSort.Made, true, "Songs|Name|First song")]
    [InlineData(Listed.SongArtists, "?Sort=first song", "First song, newest first", PeopleListSort.First, false, "Songs|Name|First song")]
    [InlineData(Listed.SongArtists, "?Sort=First chart", "Songs, most first", PeopleListSort.Made, false, "Songs|Name|First song")]
    [InlineData(Listed.StepArtists, "", "Charts, most first", PeopleListSort.Made, false, "Charts|Name|First chart")]
    [InlineData(Listed.StepArtists, "?Sort=Name~back", "Name, Z to A", PeopleListSort.Name, true, "Charts|Name|First chart")]
    public void EachListHasThreeSortsOfItsOwn(Listed of, string query, string label, PeopleListSort sort, bool isTurnedRound, string offered)
    {
        var page = First(of, query);

        Assert.Equal(label, Read(page.Find(".cl-sort")));
        Assert.Equal((sort, isTurnedRound), (_asked.Single().Sort, _asked.Single().IsTurnedRound));
        Assert.Equal(offered.Split('|'), page.FindAll(".cl-shown .by").Select(Read));
        Assert.All(page.FindAll(".cl-shown > a"), way => Assert.StartsWith(of == Listed.SongArtists ? "/Artists" : "/StepArtists?", way.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-002")]
    [Trait("Verifies", "ARTIST-004")]
    public void WhoeverIsFoundByACreditSaysWhichAndTheMixesAndTheFilterGoAlongToTheirPageButNotWhatWasTyped()
    {
        var page = First(Listed.SongArtists, "?Mixes=All&Text=slam&Filter=level > S10&You=1");

        Assert.Equal("MAX as SLAM · 2010 to 2026 1,050 songs", Read(page.Find(".cl-people a")));
        Assert.Equal(["/Artists/max?Mixes=All&Filter=level > S10", "/Artists/nato?Mixes=All&Filter=level > S10", "/Songs/4nt"], page.FindAll(".cl-people a").Select(person => Decoded(person.GetAttribute("href"))));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    public void EveryLinkToTheStepArtistsPassesTheRedirectABrowserMayHaveKept()
    {
        var tabs = First(Listed.SongArtists).FindAll(".cl-tabs > a");

        Assert.Equal(["/Charts", "/Songs", "/Artists", "/StepArtists?", "/Mixes"], tabs.Select(tab => tab.GetAttribute("href")));
        Assert.Equal("/StepArtists?Filter=level = S20", Decoded(First(Listed.StepArtists, "?Filter=level = S20").Find(".cl-tabs > [aria-current]").GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-001")]
    public async Task OnceItsLiveItNarrowsAsTheOtherListsDoInItsOwnAddressAndItsDrawerCountsPeople()
    {
        var page = Live(Listed.StepArtists);

        await page.InvokeAsync(() => page.FindComponent<ChartListView>().Instance.OnType.InvokeAsync("nimgo"));

        Assert.Equal("/StepArtists?Text=nimgo", Decoded(page.Find("[data-cl-live]").GetAttribute("data-address")));
        Assert.Equal(("nimgo", Listed.StepArtists), (_asked[^1].Text, page.FindComponent<FilterDrawer>().Instance.Of));
        Assert.Empty(page.FindComponents<ExportCharts>());
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "CHLIST-010")]
    [InlineData(Listed.SongArtists, "?Text=eun", "Nothing is called “eun” on Phoenix 2")]
    [InlineData(Listed.SongArtists, "?Filter=level = S29", "No song artist on Phoenix 2 fits")]
    [InlineData(Listed.StepArtists, "?Filter=level = S29", "No step artist on Phoenix 2 fits")]
    [InlineData(Listed.StepArtists, "?Mixes=All&Filter=level = S29", "No step artist on any mix fits")]
    public void WhereNobodyFitsItSaysSoAndNamesTheirSongsOnOtherMixes(Listed of, string query, string says)
    {
        _answers = asked => new PeopleListPage([], 0, 1, 0) { Filter = asked.Filter ?? "", WrittenFilter = asked.Filter ?? "" };
        Mediator.Setup(m => m.Send(It.Is<GetSongListQuery>(q => q.FoundAs == of), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SongListPage([new SongInAList(ASong("Adios", "Eun Ji Won"), [NxAbsolute, Fiesta2], [AChart(ASong("Adios", "Eun Ji Won"), ChartType.Single, Fiesta2, null, On(Fiesta2, 10)).Chart], [])], 1, 1, Known) { EachList = new Dictionary<Listed, int> { [of] = 1 } });

        var page = Live(of, query);

        Assert.Equal(says, Read(page.Find(".cl-none > h2")));
        Assert.Equal(query.Contains("All") ? [] : ["1 on other mixes"], page.FindAll(".cl-none .piu-btn").Select(Read));
        Assert.Equal(query.Contains("All") ? [] : ["/Songs/adios"], page.FindAll(".cl-elsewhere a").Select(song => song.GetAttribute("href")));
    }

    private sealed class NotLiveYet : ComponentBase
    {
        [Parameter] public Guid Opens { get; set; }

        [Parameter] public Listed Of { get; set; }
    }
}
