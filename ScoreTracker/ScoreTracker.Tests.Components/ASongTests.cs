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
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Songs;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;
using static ScoreTracker.Tests.Components.SongPages;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ASongTests : ComponentTestBase
{
    private static readonly Guid PlayerOne = Guid.NewGuid();

    private readonly List<object> _asked = [];

    public ASongTests()
    {
        Services.AddScoped<ShellContext>();
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<DetailsOverAPage>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
        Mediator.Setup(m => m.Send(It.IsAny<GetMostPlayedChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<MostPlayedChart?> query, CancellationToken _) => { _asked.Add(query); return null; });
    }

    private IRenderedComponent<ASong> Open(SongPage page, bool isSignedIn = false) => Open(new SongsAtAnAddress(Known, page, []), isSignedIn: isSignedIn);

    private IRenderedComponent<ASong> Open(SongsAtAnAddress found, string address = "good-night", bool isSignedIn = false)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isSignedIn);
        CurrentUser.SetupGet(c => c.User).Returns(new User(PlayerOne, "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        Mediator.Setup(m => m.Send(new GetSongsAtAddressQuery(address, Phoenix2, isSignedIn ? PlayerOne : null), It.IsAny<CancellationToken>())).ReturnsAsync(found);
        return RenderComponent<ASong>(p => p.Add(s => s.Address, address).AddCascadingValue<HttpContext>(new DefaultHttpContext()));
    }

    private static string Read(IElement? element) => string.Join(' ', (element?.TextContent ?? "").Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "SONGPAGE-003")]
    public void OverEverythingElseItSaysWhatTheSongIs()
    {
        var page = Open(OfGoodNight());

        Assert.Equal("Good Night", Read(page.FindAll("h1").Single()));
        Assert.Equal(("https://piuimages.test/good-night.png", "eager"), (page.Find(".sp-hero .pic img").GetAttribute("src"), page.Find(".sp-hero .pic img").GetAttribute("loading")));
        Assert.Equal(("by Dreamcatcher", "/Artists/dreamcatcher"), (Read(page.Find(".sp-hero .by")), page.Find(".sp-hero .by a").GetAttribute("href")));
        Assert.Equal(["135 BPM", "1:58", "3 charts", "4 mixes", "since 2016", "Channel: K-Pop"], page.FindAll(".sp-hero .sp-facts > span").Select(Read));
        Assert.Equal("Only 2 songs have more charts.", Read(page.Find(".sp-hero .lead")));
        Assert.Equal(("/Songs/good-night-short-cut", "Short Cut 1 chart"), (page.Find(".sp-cuts > a").GetAttribute("href"), Read(page.Find(".sp-cuts > a"))));
        Assert.Equal("/Songs", page.Find(".sp-way a").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-003")]
    public void WhereTheMixInViewDoesNotHaveItItSaysFromWhenToWhenAndWhichCutItIs()
    {
        var song = ASong("Wanna - FULL SONG -", "KARA", SongType.FullSong) with { Bpm = ScoreTracker.SharedKernel.ValueTypes.Bpm.From(100, 440) };
        var page = Open(new SongPage(song, [Fiesta2, Infinity], [AChart(song, ChartType.Single, Infinity, null, On(Fiesta2, 9), On(Infinity, 9)), AChart(song, ChartType.Double, Infinity, null, On(Infinity, 12))])
        {
            OtherCuts = [InShort("Wanna", "KARA", Fiesta2)]
        });

        Assert.Equal(["100 to 440 BPM", "2 charts", "2 mixes", "2012 to 2013", "Full Song"], page.FindAll(".sp-hero .sp-facts > span").Select(Read));
        Assert.Empty(page.FindAll(".sp-hero .lead"));
        Assert.Equal("The arcade cut 1 chart", Read(page.Find(".sp-cuts > a")));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-004")]
    public void EveryChartStandsInTheDrawingWithThePlayersOwnBestsAndLeadsToItsPage()
    {
        var page = Open(OfGoodNight(withBests: true), isSignedIn: true);

        Assert.Equal(["Single 20", "Double 8", "Double Performance 3"], page.FindAll(".piu-songtrails .hit").Select(row => Read(row).Split(',', '.')[0]));
        Assert.Equal("/Charts/phoenix-2/good-night/s20", page.Find(".piu-songtrails .hit").GetAttribute("href"));
        Assert.Equal(["971,204"], page.FindAll(".me .full").Select(Read));
        Assert.Equal(2, page.FindAll(".c[data-best=passed]").Count);
        Assert.Equal("/Charts?Mixes=All&Filter=song = 'Good Night'", Uri.UnescapeDataString(page.FindAll("a").Single(link => Read(link) == "In the chart list").GetAttribute("href")!));
        Assert.Empty(page.FindAll(".sp-pitch"));
        Assert.Empty(_asked);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-004")]
    public void TheChartListOfASongThatSharesItsNameAsksForItsArtistTooAndIsntOfferedWhereThatIsTheSame()
    {
        var song = ASong("Don't Stop", "D'n'D");

        Assert.Equal("/Charts?Mixes=All&Filter=song = 'Don''t Stop' and artist = 'D''n''D'",
            Uri.UnescapeDataString(SongFilter.InTheChartList(new SongPage(song, [XX], []) { Twins = [InShort("Don't Stop", "Another", XX)] })!));
        Assert.Null(SongFilter.InTheChartList(new SongPage(song, [XX], []) { Twins = [InShort("Don't Stop", "D'n'D", Infinity)] }));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-005")]
    public void WhatHappenedToItIsALineForEachMixWithTheYearTheChartsAndTheWord()
    {
        var page = Open(OfGoodNight());

        Assert.Equal(["2016 Prime 2 Arrives with S19", "2019 XX Uprated S20 ▲ from 19", "2023 Phoenix Not there", "2026 Phoenix 2 No change"], page.FindAll(".sp-story > li").Select(Read));
        Assert.Equal(["/Mixes/prime-2", "/Mixes/xx", "/Mixes/phoenix", "/Mixes/phoenix-2"], page.FindAll(".sp-story .what > a").Select(mix => mix.GetAttribute("href")));
        Assert.Equal([("Single 19", "Prime2"), ("Single 20", "XX")], page.FindAll(".sp-story .ball").Select(chart => (chart.QuerySelector("img")!.GetAttribute("alt"), chart.GetAttribute("data-mix"))));
        Assert.All(page.FindAll(".sp-story .ball"), chart => Assert.StartsWith("/Charts/", chart.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    [Trait("Verifies", "SONGPAGE-005")]
    [Trait("Verifies", "SONGPAGE-007")]
    public void ALevelFromBeforeExceedIsSaidByItsNameOrItsTypeAndNeverAsADifficultyOfToday()
    {
        var song = ASong("Bee", "BanYa");
        var chart = AChart(song, ChartType.Double, Exceed, null, On(Prex3, 9, slot: LegacySlot.Freestyle), On(Exceed, 9));
        var then = chart.Chart with { Mix = Prex3, Slot = LegacySlot.Freestyle, Level = 9 };
        var page = Open(new SongPage(song, [Prex3, Exceed], [chart])
        {
            Story = [new SongStoryLine([Exceed], true, [new SongStoryEvent(SongEvent.NewScale, [new ChartInAStory(chart.Chart, then), new ChartInAStory(chart.Chart with { Id = Guid.NewGuid() }, then with { Slot = null, Level = 6 })]), new SongStoryEvent(SongEvent.Gone, [new ChartInAStory(then with { Slot = null, Level = 6 })])])]
        });

        Assert.Equal(["was Freestyle 9", "was Double 6"], page.FindAll(".sp-story .mv > small").Select(Read));
        Assert.Equal("Double6", Read(page.Find(".sp-story [data-gone] .ball")));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-006")]
    public void AtItsFootStandTenSongsOfEachArtistAndThoseOfTheSameUpdate()
    {
        var page = Open(OfGoodNight());

        Assert.Equal(["Its charts through the mixes", "Do you play it? These gaps are for your scores", "What happened to it", "More by Dreamcatcher", "Came with Prime 2 v1.04.0"], page.FindAll("h2").Select(Read));
        Assert.Equal([10, 1], page.FindAll(".sp-rail").Select(row => row.ChildElementCount));
        Assert.Equal(["Song 1 2016, last on XX", "Song 2 2016"], page.FindAll(".sp-rail")[0].Children.Take(2).Select(Read));
        Assert.Equal(("/Songs/cross-ray", "Cross Ray Doin"), (page.FindAll(".sp-rail")[1].FirstElementChild!.GetAttribute("href"), Read(page.FindAll(".sp-rail")[1])));
        Assert.Equal("May 1, 2017", Read(page.FindAll(".piu-sectionhead small")[^1]));
        Assert.Equal([("All 12 songs", "/Artists/dreamcatcher"), ("All 7 songs", "/Mixes/prime-2/1.04.0")], page.FindAll(".piu-sectionhead .end a").Where(all => Read(all).StartsWith("All")).Select(all => (Read(all), all.GetAttribute("href")!)));
        Assert.Empty(page.FindAll(".sp-only"));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-006")]
    public void ASongThatCameWithItsMixLeadsToTheWholeMix()
    {
        var page = Open(OfGoodNight() with { CameWith = OfGoodNight().CameWith! with { IsTheMixsFirst = true } });

        Assert.Equal("Came with Prime 2", Read(page.FindAll("h2")[^1]));
        Assert.Equal(("The whole mix", "/Mixes/prime-2"), (Read(page.FindAll(".piu-sectionhead .end a")[^1]), page.FindAll(".piu-sectionhead .end a")[^1].GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-008")]
    [Trait("Verifies", "SONGPAGE-003")]
    public void EachPersonInItsCreditIsALinkOfTheirOwnUnderTheNameItsPrintedWith()
    {
        var page = Open(OfGoodNight() with { Credit = [new CreditPiece("SLAM", "MAX", "/Artists/max"), new CreditPiece(" & "), new CreditPiece("Nato", "Nato", "/Artists/nato"), new CreditPiece(" feat. "), new CreditPiece("<b>PODA", "<b>PODA")] });

        Assert.Equal("by SLAM & Nato feat. <b>PODA", Read(page.Find(".sp-hero .by")));
        Assert.Equal([("SLAM", "/Artists/max", "MAX"), ("Nato", "/Artists/nato", null)], page.FindAll(".sp-hero .by a").Select(person => (Read(person), person.GetAttribute("href")!, person.GetAttribute("title"))));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-006")]
    [InlineData("This is the only song by PODA in the catalog.", "PODA")]
    [InlineData("MC Jay and Veronica have no other song in the catalog.", "MC Jay", "Veronica")]
    public void WhoeverHasNoOtherSongGetsASentenceInPlaceOfARow(string reads, params string[] artists)
    {
        var page = Open(OfGoodNight() with { MoreByItsArtists = artists.Select(artist => new SongsByAnArtist(artist, [])).ToArray() });

        Assert.Equal(reads, Read(page.Find(".sp-only")));
        Assert.DoesNotContain(page.FindAll("h2"), head => Read(head).StartsWith("More by"));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-007")]
    [InlineData("Aleph-0", "LeaF", "LeaF", "by LeaF")]
    [InlineData("Bust Back", "Unknown", "Unknown", "Artist unknown")]
    [InlineData("Solfeggietto", "Unknown", "Fiverwater", "by Fiverwater")]
    public void WhatNobodyKnowsIsSaidOnceOrLeftOutAndACreditTheCatalogLacksIsKnown(string name, string credit, string maker, string by)
    {
        var song = ASong(name, credit);
        var page = Open(new SongPage(song, [Rise, Phoenix2], [AChart(song, ChartType.Single, Phoenix2, null, On(Phoenix2, 20)), AChart(song, ChartType.Double, Phoenix2, null, On(Phoenix2, 21))]) { Credit = By(maker) });

        Assert.Equal(by, Read(page.Find(".sp-hero .by")));
        Assert.Equal(["BPM unknown", "2 charts", "2 mixes", "since 2025"], page.FindAll(".sp-hero .sp-facts > span").Select(Read));
        Assert.All(page.FindAll(".piu-songtrails .who > small"), steps => Assert.Equal("", Read(steps)));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-008")]
    [InlineData(true, "Watch it")]
    [InlineData(false, "Open the chart")]
    public void ASongWithOneChartIsThatChartsPage(bool hasVideo, string button)
    {
        var song = ASong("Pro POP Mix", "Somebody");
        var only = AChart(song, ChartType.Single, Prime2, null, On(Prime2, 17, letter: XXLetterGrade.S));
        only = only with { Chart = only.Chart with { NoteCount = 1_024, AddedIn = new VersionStamp(Prime2, "1.04.0", new DateOnly(2017, 5, 1), 40) } };
        Mediator.Setup(m => m.Send(It.Is<GetChartVideosQuery>(q => q.ChartIds!.Single() == only.Chart.Id), It.IsAny<CancellationToken>())).ReturnsAsync(hasVideo ? [new ChartVideoInformation(only.Chart.Id, new Uri("https://www.youtube.com/embed/x"), "YouTube")] : []);

        var page = Open(new SongPage(song, [Prime2], [only]) { Credit = By("Somebody"), Rarity = new SongRarity(SongRarityKind.OneChartOnOneMix, 10) }, isSignedIn: true);
        var gone = Open(new SongPage(song, [Prime, Prime2], [only]) { Credit = By("Somebody"), StepsCredit = By("EXC", "/StepArtists") });

        Assert.Equal("Single 17", page.Find("h1 > .piu-bubble").GetAttribute("alt"));
        Assert.Equal("by Somebody Nobody credited", Read(page.Find(".sp-hero .by")));
        Assert.Equal("One chart, on one mix. Only 10 other songs are like that.", Read(page.Find(".lead")));
        Assert.Equal(["Prime 2, v1.04.0", "May 1, 2017", "1,024 notes"], page.FindAll(".sp-one .sp-facts > span").Select(Read));
        Assert.Equal(["/Mixes/prime-2", "/Mixes/prime-2/1.04.0"], page.FindAll(".sp-one .sp-facts a").Select(mix => mix.GetAttribute("href")));
        Assert.Single(page.FindAll(".sp-one .own .piu-score"));
        Assert.Equal((button, "/Charts/prime-2/pro-pop-mix/s17", hasVideo), (Read(page.Find(".sp-one .piu-btn")), page.Find(".sp-one .piu-btn").GetAttribute("href"), page.Find(".sp-one .piu-btn").HasAttribute("data-plays")));
        Assert.Empty(page.FindAll(".piu-songtrails"));
        Assert.Equal(("by Somebody steps by EXC", "/StepArtists/exc"), (Read(gone.Find(".sp-hero .by")), gone.Find(".sp-hero .steps a").GetAttribute("href")));
        Assert.Equal("Last on Prime 2, in 2016.", Read(gone.Find(".lead")));
        Assert.Empty(gone.FindAll(".sp-one .own"));
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-010")]
    [InlineData(312, true)]
    [InlineData(4, false)]
    public void AStrangerReadsWhatTheSiteIsForAndHowManyKeepTheirScoresHere(int players, bool isSaid)
    {
        var song = OfGoodNight();
        Mediator.Setup(m => m.Send(It.Is<GetMostPlayedChartQuery>(q => q.Mix == Phoenix2 && q.ChartIds.Count == 3), It.IsAny<CancellationToken>())).ReturnsAsync(new MostPlayedChart(song.Charts[0].Chart, players));

        var pitch = Open(song).Find(".sp-pitch");

        Assert.Equal("Do you play it? These gaps are for your scores", Read(pitch.QuerySelector("h2")));
        Assert.Contains("PIU Scores brings your scores over from your PIUGAME account", Read(pitch));
        Assert.Equal(isSaid, Read(pitch).Contains("312 players keep their S20 here."));
        Assert.Equal(isSaid, Read(pitch).Contains("players keep"));
        Assert.Equal("/Login?returnUrl=%2FSongs%2Fgood-night", pitch.QuerySelector(".piu-btn")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-002")]
    public void TheAddressTwoSongsShareSaysSoAndLeadsToBothAndEachToTheOther()
    {
        var (kara, sid) = (InShort(ASong("Step", "KARA") with { Address = "step-kara", Bpm = 123m }, Fiesta2, Prime), InShort(ASong("STEP", "SID-Sound") with { Address = "step-sid-sound" }, Prime2, Phoenix2));
        var both = Open(new SongsAtAnAddress(Known, null, [sid, kara]), "step");
        var one = Open(OfGoodNight() with { Twins = [kara, InShort(ASong("Good Night", "Dreamcatcher") with { Address = "good-night-dreamcatcher-xx" }, XX)] });

        Assert.Equal(("STEP", "Two songs have this name."), (Read(both.Find("h1")), Read(both.Find(".lead"))));
        Assert.Equal(["/Songs/step-sid-sound", "/Songs/step-kara"], both.FindAll(".sp-twins .to").Select(song => song.GetAttribute("href")));
        Assert.Equal(["STEP by SID-Sound 1 chart Prime 2 to now S9", "Step by KARA 123 BPM 1 chart Fiesta 2 to Prime S9"], both.FindAll(".sp-twins > article").Select(Read));
        Assert.Equal(["/Mixes/prime-2", "/Mixes/fiesta-2", "/Mixes/prime"], both.FindAll(".sp-twins .sp-facts a").Select(mix => mix.GetAttribute("href")));
        Assert.Equal("Another song is called Good Night too: the one by KARA, the one from XX.", Read(one.Find(".sp-hat")));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-002")]
    public void AnAddressNoSongHasSaysSoWithAWayToAllSongs()
    {
        var page = Open(new SongsAtAnAddress(Known, null, []), "<b>nope</b>");

        Assert.Equal("Nothing at this address|<b>nope</b>|All songs", string.Join('|', page.Find(".piu-empty").Children.Select(Read)));
        Assert.Equal("/Songs?Mixes=All", page.Find(".piu-empty a").GetAttribute("href"));
    }
}
