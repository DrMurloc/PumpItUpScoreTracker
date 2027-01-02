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
using ScoreTracker.Web.Components.Songs;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;
using static ScoreTracker.Tests.Components.SongPages;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ArtistPageTests : ComponentTestBase
{
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly PlayersCharts Nobodys = new(new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>(), new HashSet<Guid>());

    private readonly DefaultHttpContext _request = new();
    private readonly List<ArtistQuestion> _asked = [];

    public ArtistPageTests()
    {
        Services.AddScoped<ShellContext>();
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<DetailsOverAPage>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
    }

    private static SongArtistPage BanYa(int songs = 30, int onTheMix = 2) => new("BanYa", "/Artists/banya", Known)
    {
        Songs = songs, Charts = 1_011, WithOthers = 9, From = 1999, To = 2014, SongsOnTheMix = onTheMix, LastOn = Prime, ChartsOnTheMix = onTheMix == 0 ? 0 : 540, Way = onTheMix == 0 ? WayToLook.All : WayToLook.Here,
        Ways = [(WayToLook.Here, onTheMix), (WayToLook.All, songs)],
        Came = [new SongsOfAMix(Exceed, [new SongOfAnArtist(ASong("Bee", "BanYa"), true), new SongOfAnArtist(ASong("Gone", "BanYa"), false), .. Enumerable.Range(1, 5).Select(at => new SongOfAnArtist(ASong($"Exceed {at}", "BanYa"), false))]), new SongsOfAMix(Prime, [new SongOfAnArtist(ASong("Newest", "BanYa"), true)])],
        Steppers = [new PersonInShort("EXC", "/StepArtists/exc", 78), new PersonInShort("MANWOL", null, 1)],
        Others = [new PersonInShort("MAX", "/Artists/max", 1)],
        Shown = [ACard("Bee"), ACard("Newest")]
    };

    private static StepArtistPage Nimgo() => new("NIMGO", "/StepArtists/nimgo", Known, AChart(ASong("Paradoxx", "SLAM"), ChartType.Double, Phoenix2, "NIMGO", On(Phoenix2, 26)).Chart)
    {
        Songs = 153, Charts = 745, From = 2014, To = 2026, ChartsOnTheMix = 564, Way = WayToLook.Here, Ways = [(WayToLook.Here, 564), (WayToLook.All, 745)],
        Skills = [new SkillOfAnArtist(new ChartBadge("bracket", "Brackets", BadgeCategory.Brackets), .304, .18), new SkillOfAnArtist(new ChartBadge("drill", "Drills", BadgeCategory.StaminaAndRuns), .05, .1)],
        Levels = new Dictionary<(ChartType, int), int> { [(ChartType.Single, 18)] = 12, [(ChartType.HalfDouble, 20)] = 1 },
        MostPlayed = [AChart(ASong("1950", "SLAM"), ChartType.Single, Phoenix2, "NIMGO", On(Prime, 18), On(Phoenix2, 19, 971_204)), AChart(ASong("Bee", "BanYa"), ChartType.Single, Phoenix2, "NIMGO", On(Phoenix2, 5))]
    };

    private static SongInAList ACard(string song, int level = 9) => new(ASong(song, "BanYa"), [Exceed, Phoenix2], [AChart(ASong(song, "BanYa"), ChartType.Single, Phoenix2, null, On(Phoenix2, level)).Chart], []) { Credit = By("BanYa") };

    private IRenderedComponent<IComponent> Open(ArtistPage? page, string query = "", bool isSignedIn = false, string? leadsTo = null, string address = "somebody", bool isOfSteps = false)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isSignedIn);
        CurrentUser.SetupGet(c => c.User).Returns(new User(PlayerOne, "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        _request.Request.QueryString = new QueryString(query);
        Mediator.Setup(m => m.Send(It.IsAny<GetSongArtistQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<ArtistAtAnAddress<SongArtistPage>> asked, CancellationToken _) => { _asked.Add((ArtistQuestion)asked); return new(page as SongArtistPage, leadsTo); });
        Mediator.Setup(m => m.Send(It.IsAny<GetStepArtistQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<ArtistAtAnAddress<StepArtistPage>> asked, CancellationToken _) => { _asked.Add((ArtistQuestion)asked); return new(page as StepArtistPage, leadsTo); });
        return page is StepArtistPage || isOfSteps
            ? (IRenderedComponent<IComponent>)RenderComponent<AStepArtist>(p => p.Add(a => a.Address, address).AddCascadingValue<HttpContext>(_request))
            : RenderComponent<ASongArtist>(p => p.Add(a => a.Address, address).AddCascadingValue<HttpContext>(_request));
    }

    private static string Read(IElement? element) => string.Join(' ', (element?.TextContent ?? "").Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    private static string Decoded(IElement link) => Uri.UnescapeDataString(link.GetAttribute("href")!).Replace('+', ' ');

    [Fact]
    [Trait("Verifies", "ARTIST-005")]
    public void OverEverythingElseASongArtistsPageSaysWhatTheyMadeWithWhomAndWhoSteppedIt()
    {
        var page = Open(BanYa());

        Assert.Equal(("BanYa", "/Artists"), (Read(page.FindAll("h1").Single()), page.Find(".sp-way a").GetAttribute("href")));
        Assert.Equal("Nobody has more songs in the catalog. 7 of them came with Exceed in 2004. 2 of 30 are on Phoenix 2.", Read(page.Find(".lead")));
        Assert.Equal(["30 songs", "1,011 charts", "9 with others", "1999 to 2014"], page.FindAll(".sp-facts > span").Select(Read));
        Assert.Equal("/Charts?Mixes=All&Filter=artist = 'BanYa'", Decoded(page.Find(".sp-facts a")));
        Assert.Equal(["Who stepped them", "Made together with"], page.FindAll(".ap-pair h2").Select(Read));
        Assert.Equal([("EXC 78 charts", "/StepArtists/exc"), ("MANWOL 1 chart", null), ("MAX 1 song", "/Artists/max")], page.FindAll(".ap-short > li").Select(person => (Read(person), person.QuerySelector("a")?.GetAttribute("href"))));
        Assert.Equal(["7 Exceed 2004", "1 Prime 2014"], page.FindAll(".ap-sky .of").Select(Read));
        Assert.Equal([("/Songs/bee", "Bee", false), ("/Songs/gone", "Gone", true)], page.FindAll(".ap-sky .pile > a").Take(2).Select(song => (song.GetAttribute("href")!, song.GetAttribute("aria-label")!, song.HasAttribute("data-gone"))));
        Assert.Equal(["/Songs/bee", "/Songs/newest"], page.FindAll(".piu-songcard .name").Select(song => song.GetAttribute("href")));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-005")]
    [InlineData(0, 2, 2, null, "Nobody has more songs in the catalog. Both are on Phoenix 2.")]
    [InlineData(1, 3, 3, null, "Only 1 name has more songs in the catalog. All of them are on Phoenix 2.")]
    [InlineData(11, 3, 1, "MAX", "Only 11 names have more songs in the catalog. Always together with MAX. 1 of 3 is on Phoenix 2.")]
    [InlineData(12, 3, 0, null, "None is on Phoenix 2. The last was on Prime.")]
    public void ItsSentenceSaysOnlyWhatIsWorthSaying(int haveMore, int songs, int onTheMix, string? alwaysWith, string says)
    {
        var page = Open(BanYa(songs, onTheMix) with { HaveMadeMore = haveMore, AlwaysWith = alwaysWith });

        Assert.Equal(says, Read(page.Find(".lead")));
        Assert.Empty(page.FindAll(".ap-sky"));
        Assert.Equal(onTheMix == 0, page.FindAll(".sp-meter, .sp-hat").Count == 0);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-005")]
    [InlineData(0, null)]
    [InlineData(2, "Also as One, Two")]
    [InlineData(8, "Also as One, Two, Three, Four, Five, Six and 2 more")]
    public void TheirOtherNamesStandUnderTheirName(int names, string? reads)
    {
        var page = Open(BanYa() with { AlsoAs = new[] { "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight" }[..names] });

        Assert.Equal(reads == null ? [] : [reads], page.FindAll(".also").Select(Read));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    public void AStepArtistsPageSaysWhatTheyAskForOnWhichLevelsAndWhatIsPlayedMost()
    {
        var page = Open(Nimgo());

        Assert.Equal(("NIMGO", "/StepArtists?"), (Read(page.FindAll("h1").Single()), page.Find(".sp-way a").GetAttribute("href")));
        Assert.Equal("Brackets in 30 of 100 charts, where everybody together has them in 18. Nobody has more charts.", Read(page.Find(".lead")));
        Assert.Equal(["Step artist", "745 charts", "153 songs", "2014 to 2026"], page.FindAll(".sp-facts > span").Select(Read));
        Assert.Equal(["Brackets 30 18", "Drills 5 10"], page.FindAll(".ap-skills > li").Select(Read));
        Assert.Equal([false, true], page.FindAll(".ap-skills > li").Select(skill => skill.HasAttribute("data-less")));
        Assert.Equal("/Charts?Mixes=All&Filter=stepArtist = 'NIMGO' and skill = 'Brackets'", Decoded(page.Find(".ap-skills a")));
        Assert.Equal([("Single 18: 12 charts", "/Charts?Filter=stepArtist = 'NIMGO' and level = S18"), ("Double 20: 1 chart", "/Charts?Filter=stepArtist = 'NIMGO' and level = D20")], page.FindAll(".piu-levelspread a").Select(bar => (bar.GetAttribute("aria-label")!, Decoded(bar))));
        Assert.Equal(["/Charts/phoenix-2/1950/s19", "/Charts/phoenix-2/bee/s5"], page.FindAll(".piu-tile").Select(chart => chart.GetAttribute("href")));
        Assert.Equal(("All 564 charts", "/Charts?Filter=stepArtist = 'NIMGO'"), page.FindAll(".piu-sectionhead .end > a").Select(all => (Read(all), Decoded(all))).Single());
    }

    [Theory]
    [Trait("Verifies", "ARTIST-005")]
    [Trait("Verifies", "ARTIST-006")]
    [InlineData(8, null, "The name of a song artist too, 8 songs", "/Artists/nimgo")]
    [InlineData(1, "ERRORCODE: 0", "Also credited on ERRORCODE: 0", "/Songs/errorcode-0")]
    public void TheTwoOfOneNameLeadToEachOther(int songs, string? onlySong, string reads, string leadsTo)
    {
        var steps = Open(Nimgo() with { SameName = new PersonInShort("NIMGO", onlySong == null ? "/Artists/nimgo" : null, songs), OnlySongOfTheName = onlySong == null ? null : ASong(onlySong, "NIMGO") });
        var songArtist = Open(BanYa() with { SameName = new PersonInShort("BanYa", "/StepArtists/banya", 22) });

        Assert.Equal((reads, leadsTo), (Read(steps.FindAll(".sp-facts a")[^1]), steps.FindAll(".sp-facts a")[^1].GetAttribute("href")));
        Assert.Equal(("Same name, on the steps", "BanYa 22 charts"), (Read(songArtist.FindAll(".ap-pair h2")[^1]), Read(songArtist.FindAll(".ap-short > li")[^1])));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    public void WithNothingRarerToSayItCountsChartsAndSongsAndWhatIsUnknownIsLeftOut()
    {
        var page = Open(Nimgo() with { HaveMadeMore = 6, Skills = [], Songs = 1 });

        Assert.Equal("745 charts of 1 song.", Read(page.Find(".lead")));
        Assert.Empty(page.FindAll(".ap-beside"));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-004")]
    [Trait("Verifies", "ARTIST-006")]
    public void WhoOnlyWroteCoOpsHasNoLevelsAndTheWaysToLookStandOverTheMostPlayed()
    {
        var page = Open(Nimgo() with { Levels = new Dictionary<(ChartType, int), int>(), Skills = [] });

        Assert.Equal(["Most played"], page.FindAll("h2").Select(Read));
        Assert.Equal(2, page.FindAll(".piu-sectionhead [data-sp-stays] a").Count);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData("", WayToLook.Here, "On Phoenix 2564|All745", "/Charts?Filter=stepArtist = 'NIMGO' and level = S18")]
    [InlineData("?Mixes=nx-new-xenesis..fiesta-2", WayToLook.Here, "On NX to Fiesta 2564|All745", "/Charts?Mixes=nx-new-xenesis..fiesta-2&Filter=stepArtist = 'NIMGO' and level = S18")]
    [InlineData("?Show=all", WayToLook.All, "On Phoenix 2564|All745", "/Charts?Mixes=All&Filter=stepArtist = 'NIMGO' and level = S18")]
    [InlineData("?Filter=passed = false", WayToLook.Fits, "Fits the filter9|On Phoenix 2564|All745", "/Charts?Filter=stepArtist = 'NIMGO' and (passed = false) and level = S18")]
    public void EachWayToLookIsOnePressAwayAndABarOpensWhatItCounts(string query, WayToLook way, string ways, string bar)
    {
        var page = Open(Nimgo() with { Way = way, Ways = [.. ways.StartsWith("Fits") ? [(WayToLook.Fits, 9)] : Array.Empty<(WayToLook, int)>(), (WayToLook.Here, 564), (WayToLook.All, 745)] }, query);

        Assert.Equal(ways.Split('|'), page.FindAll("[data-sp-stays] a").Select(Read));
        Assert.Equal($"Show={way}", Decoded(page.Find("[data-sp-stays] [aria-current]")).Split('?', '&')[^1]);
        Assert.All(page.FindAll("[data-sp-stays] a"), link => Assert.StartsWith("/StepArtists/nimgo?", link.GetAttribute("href")));
        Assert.Equal(bar, Decoded(page.Find(".piu-levelspread a")));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-004")]
    public void TheMixesTheFilterAndTheWayAreReadFromTheAddressAndWithOneWayAloneNothingIsOffered()
    {
        var page = Open(BanYa() with { Way = WayToLook.All, Ways = [(WayToLook.All, 30)] }, "?Mixes=All&Filter=level = S20&Show=here&Text=slam&Sort=Name", isSignedIn: true);

        var asked = _asked.Single();
        Assert.Equal((33, "level = S20", WayToLook.Here, Phoenix2, PlayerOne), (asked.Mixes!.Count, asked.Filter, asked.Way, asked.InView, asked.UserId));
        Assert.Empty(page.FindAll("[data-sp-stays]"));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-007")]
    public void APlayerReadsHowManyTheyPassedAndSomebodyWhoIsntSignedInHowManyThereAre()
    {
        var theirs = Open(BanYa() with { PassedOnTheMix = 212, Theirs = Nobodys }, isSignedIn: true);
        var visitors = Open(Nimgo(), "?Show=All");
        var ofOneChart = Open(Nimgo() with { ChartsOnTheMix = 1 });

        Assert.Equal("You’ve passed 212 of 540 on Phoenix 2. The ones you haven’t played", Read(theirs.Find(".sp-meter")));
        Assert.Equal(["/Charts?Filter=artist = 'BanYa'", "/Charts?Filter=artist = 'BanYa' and played = false"], theirs.FindAll(".sp-meter a").Select(Decoded));
        Assert.Equal("--w:0.3926", theirs.Find(".sp-meter > i").GetAttribute("style"));
        Assert.Equal("Sign in to see how many of the 564 charts on Phoenix 2 you’ve passed.", Read(visitors.Find(".sp-hat")));
        Assert.Equal("Sign in to see if you’ve passed the one chart on Phoenix 2.", Read(ofOneChart.Find(".sp-hat")));
        Assert.Equal("/Login?returnUrl=/StepArtists/nimgo?Show=All", Decoded(visitors.Find(".sp-hat a")));
        Assert.Empty(visitors.FindAll(".sp-meter"));
        Assert.Empty(theirs.FindAll(".sp-hat"));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    [Trait("Verifies", "ARTIST-009")]
    public void APlayersOwnBestsStandOnTheMostPlayedAndOverSeveralMixesItsLine()
    {
        var chart = Nimgo().MostPlayed[0];
        var theirs = Open(Nimgo() with { MostPlayed = [chart], Theirs = Nobodys with { Passed = new HashSet<Guid> { chart.Chart.Id } } }, isSignedIn: true);
        var overAll = Open(Nimgo() with { MostPlayed = [chart], Way = WayToLook.All }, "?Show=All");

        Assert.Equal(("passed", 1), (theirs.Find(".piu-tile").GetAttribute("data-state"), theirs.FindAll(".piu-tile .grade").Count));
        Assert.Empty(theirs.FindAll(".piu-tile .piu-trail"));
        Assert.Single(overAll.FindAll(".piu-tile .piu-trail"));
        Assert.Empty(overAll.FindAll(".piu-tile .grade"));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-005")]
    [Trait("Verifies", "ARTIST-009")]
    public void AllTheirSongsAreInTheAnswerTwentyFourAtATime()
    {
        var page = Open(BanYa() with { Shown = [.. Enumerable.Range(1, 60).Select(at => ACard($"Song {at}"))] });

        Assert.Equal(60, page.FindAll(".piu-songcard").Count);
        Assert.Equal([(24, false), (24, true), (12, true)], page.FindAll(".ap-part").Select(part => (part.QuerySelectorAll(".piu-songcard").Length, part.HasAttribute("hidden"))));
        Assert.Equal(["Show 24 more 24 of 60", "Show 12 more 48 of 60"], page.FindAll(".ap-part .piu-more").Select(Read));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-003")]
    [InlineData(false)]
    [InlineData(true)]
    public void SomebodyWithOneLeadsToItsSongAndANameNobodyHasSaysSo(bool isOfSteps)
    {
        var one = Open(null, leadsTo: "/Songs/베토벤", isOfSteps: isOfSteps);
        var (status, location) = (_request.Response.StatusCode, _request.Response.Headers.Location.ToString());
        var nobody = Open(null, address: "<b>nope</b>", isOfSteps: isOfSteps);

        Assert.Equal((302, "/Songs/%EB%B2%A0%ED%86%A0%EB%B2%A4"), (status, location));
        Assert.Empty(one.FindAll(".piu-empty, h1"));
        Assert.Equal("Nothing at this address|<b>nope</b>|All songs", string.Join('|', nobody.Find(".piu-empty").Children.Select(Read)));
    }
}
