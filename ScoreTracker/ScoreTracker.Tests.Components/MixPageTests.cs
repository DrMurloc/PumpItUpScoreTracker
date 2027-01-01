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

public sealed class MixPageTests : ComponentTestBase
{
    private readonly DefaultHttpContext _request = new();
    private GetMixPageQuery? _asked;

    public MixPageTests()
    {
        Services.AddScoped<ShellContext>();
        SetRendererInfo(new RendererInfo("Static", false));
        ComponentFactories.AddStub<DetailsOverAPage>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(Phoenix2);
    }

    private static VersionStamp Update(MixEnum mix, string name, DateOnly? day = null) => new(mix, name, day, 10);

    private static Chart One(string song, ChartType type, MixEnum mix, int level, int? notes = null, LegacySlot? slot = null) =>
        AChart(ASong(song, "Somebody"), type, mix, null, On(mix, level, slot: slot)).Chart with { NoteCount = notes };

    private static ChangedChart Moved(string song, ChartType type, int from, int to, MixEnum on = Phoenix2) => new(One(song, type, on, to, 1_012), One(song, type, Phoenix, from, 1_000));

    private static SongWithCharts Song(string name, params Chart[] charts) => new(ASong(name, "Somebody"), charts) { Credit = By("Somebody") };

    private static WhatChanged Changed(MixChange? shown = MixChange.Uprated, MixEnum from = Phoenix, MixEnum to = Phoenix2) => new(from, to, new Dictionary<MixChange, int>
    {
        [MixChange.Uprated] = 1_302, [MixChange.Downrated] = 36, [MixChange.NewSongs] = 67, [MixChange.NewCharts] = 0, [MixChange.Back] = 0, [MixChange.Left] = 204, [MixChange.Restepped] = 24
    }) { AreOnOneScale = true, Shown = shown };

    private static MixPage ThePage(MixEnum mix = Phoenix2, WhatChanged? changed = null) => new(mix, new DateOnly(2026, 7, 9))
    {
        Songs = 3, Charts = 4_940, NewSongs = 29, Others = [Phoenix, XX], Changed = changed ?? Changed(to: mix),
        Levels = new Dictionary<(ChartType, int), int> { [(ChartType.Single, 18)] = 12, [(ChartType.HalfDouble, 20)] = 1 },
        Updates =
        [
            new UpdateInShort(Update(mix, "1.00.0", new DateOnly(2026, 7, 9)), true, 648, 4_616, []),
            new UpdateInShort(Update(mix, "1.01.0", new DateOnly(2026, 9, 3)), false, 6, 59, [GoodNight]),
            new UpdateInShort(Update(mix, "JE"), false, 1, 1, [])
        ],
        EverySong =
        [
            new SongsOfALetter("#", [Song("1950", One("1950", ChartType.Single, mix, 16), One("1950", ChartType.Single, mix, 25), One("1950", ChartType.Double, mix, 22), One("1950", ChartType.CoOp, mix, 2))]),
            new SongsOfALetter("S", [Song("Slam", One("Slam", ChartType.Single, mix, 5)), Song("Sorceress", One("Sorceress", ChartType.SinglePerformance, mix, 4), One("Sorceress", ChartType.CoOp, mix, 2))])
        ]
    };

    private IRenderedComponent<AMix> Open(MixPage? page = null, string query = "", bool isSignedIn = false, string? address = null)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(isSignedIn);
        CurrentUser.SetupGet(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/avatar.png"), null));
        _request.Request.QueryString = new QueryString(query);
        page ??= ThePage();
        Mediator.Setup(m => m.Send(It.IsAny<GetMixPageQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<MixPage> asked, CancellationToken _) =>
        {
            _asked = (GetMixPageQuery)asked;
            return page;
        });
        return RenderComponent<AMix>(p => p.Add(a => a.Address, address ?? ChartSlugs.MixSlug(page.Mix)).AddCascadingValue<HttpContext>(_request));
    }

    private static string Read(IElement? element) => string.Join(' ', (element?.TextContent ?? "").Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));

    private static string Decoded(IElement link) => Uri.UnescapeDataString(link.GetAttribute("href")!).Replace('+', ' ');

    [Fact]
    [Trait("Verifies", "MIXPAGE-003")]
    public void AMixHasItsNumbersItsLevelsWhatChangedItsUpdatesAndEverySongInThatOrder()
    {
        var page = Open();

        Assert.Equal(("Phoenix 2", "/Mixes", "No mix has more charts."), (Read(page.FindAll("h1").Single()), page.Find(".sp-way a").GetAttribute("href"), Read(page.Find(".lead"))));
        Assert.Equal(["Jul 9, 2026", "3 songs", "4,940 charts"], page.FindAll(".sp-facts > span").Select(Read));
        Assert.Equal("/Charts", page.Find(".sp-facts a").GetAttribute("href"));
        Assert.Equal(["Its levels", "What changed", "Updates", "Every song"], page.FindAll("h2").Select(Read));
        Assert.Equal([("Single 18: 12 charts", "/Charts?Filter=level = S18"), ("Double 20: 1 chart", "/Charts?Filter=level = D20")], page.FindAll(".ap-beside a").Select(bar => (bar.GetAttribute("aria-label")!, Decoded(bar))));
        Assert.Equal([("JE Day unknown 1 song, 1 chart", "/Mixes/phoenix-2/JE"), ("v1.01.0 Sep 3, 2026 6 songs, 59 charts", "/Mixes/phoenix-2/1.01.0"), ("Release Jul 9, 2026 648 songs, 4,616 charts", "/Mixes/phoenix-2")],
            page.FindAll(".mp-updates a").Select(update => (Read(update), update.GetAttribute("href")!)));
        Assert.Equal([("1950 S16–25 D22", "/Songs/1950"), ("Slam S5", "/Songs/slam"), ("Sorceress SP4 Recap: Co-op", "/Songs/sorceress")], page.FindAll(".mp-all a").Select(song => (Read(song), song.GetAttribute("href")!)));
        Assert.Equal(["# 1", "S 2"], page.FindAll(".mp-all summary").Select(letter => $"{Read(letter.QuerySelector("h3"))} {Read(letter.QuerySelector("small"))}"));
        Assert.Equal(("With pictures", "/Songs"), (Read(page.FindAll(".piu-sectionhead .end > a")[^1]), page.FindAll(".piu-sectionhead .end > a")[^1].GetAttribute("href")));
        Assert.Equal([("Before Phoenix", "/Mixes/phoenix")], page.FindAll(".mp-next > a").Select(beside => (Read(beside), beside.GetAttribute("href")!)));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-003")]
    public void AnotherMixThanTheOneInViewIsNamedInEveryWayToTheChartList()
    {
        var page = Open(ThePage(Prime));

        Assert.Equal(["/Charts?Mixes=prime", "/Charts?Mixes=prime&Filter=level = S18", "/Charts?Mixes=prime&Filter=level = D20", "/Songs?Mixes=prime"],
            page.FindAll("a[href^='/Charts?'], a[href^='/Songs?']").Select(Decoded));
        Assert.Equal(["Before Fiesta 2", "After Prime 2"], page.FindAll(".mp-next > a").Select(Read));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-003")]
    [InlineData(Rise, 1, "Only 1 mix has more charts.", true, false)]
    [InlineData(XX, 5, "Only 5 mixes have more charts.", true, true)]
    [InlineData(Prime, 6, "", true, true)]
    [InlineData(Prex3, 18, "Its levels are on the scale from before 2004.", false, true)]
    public void WhatAMixHasnt(MixEnum mix, int haveMore, string says, bool hasLevels, bool isOnTheMainLine)
    {
        var page = Open(ThePage(mix) with { MixesWithMoreCharts = haveMore, Levels = hasLevels ? ThePage().Levels : new Dictionary<(ChartType, int), int>(), Updates = [ThePage(mix).Updates[0]] });

        Assert.Equal(says.Length == 0 ? [] : [says], page.FindAll(".lead").Select(Read));
        Assert.Equal((hasLevels, isOnTheMainLine), (page.FindAll(".ap-beside").Count > 0, page.FindAll(".mp-next").Count > 0));
        Assert.DoesNotContain("Updates", page.FindAll("h2").Select(Read));
        Assert.Equal(mix == Prex3 ? "1950 4" : "1950 S16–25 D22", Read(page.Find(".mp-all a")));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-002")]
    public void AMixNobodyHasTheSongsOfSaysSoAndNothingElse()
    {
        var page = Open(new MixPage(Pro, null));

        Assert.Equal(("Pro", "Its songs aren’t known yet."), (Read(page.Find("h1")), Read(page.Find(".lead"))));
        Assert.Empty(page.FindAll("section, h2, .sp-facts, .mp-next"));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-002")]
    [Trait("Verifies", "PAGE-012")]
    [InlineData("no-such-mix")]
    [InlineData("<img src=x onerror=alert(1)>")]
    public void AnAddressNoMixHasSaysSo(string address)
    {
        var page = Open(address: address);

        Assert.Null(_asked);
        Assert.Equal("Nothing at this address", Read(page.Find(".piu-empty b, .piu-empty h2")));
        Assert.Empty(page.FindAll("img[src=x]"));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData("", null, null)]
    [InlineData("?From=xx&Show=left", XX, MixChange.Left)]
    [InlineData("?from=XX&show=STEPS", XX, MixChange.Restepped)]
    [InlineData("?From=phoenix-2&Show=Uprated", null, null)]
    [InlineData("?From=no-such-mix&Show=%3Cimg%3E&Show=up", null, null)]
    public void TheAddressSaysWhatItsComparedWithAndWhatsShown(string query, MixEnum? from, MixChange? show)
    {
        Open(query: query);

        Assert.Equal((Phoenix2, from, show), (_asked!.Mix, _asked.ComparedWith, _asked.Show));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-004")]
    public void EachNumberIsALinkToItsKindAndOneWithNothingCantBePressed()
    {
        var page = Open();

        Assert.Equal([("1,302 Uprated", "/Mixes/phoenix-2?Show=up"), ("36 Downrated", "/Mixes/phoenix-2?Show=down"), ("67 New songs", "/Mixes/phoenix-2?Show=songs"), ("0 New charts", null), ("0 Came back", null), ("204 Left", "/Mixes/phoenix-2?Show=left"), ("24 Re-stepped", "/Mixes/phoenix-2?Show=steps")],
            page.FindAll(".mp-kinds > *").Select(kind => (Read(kind), kind.GetAttribute("href"))));
        Assert.Equal("1,302 Uprated", Read(page.FindAll(".mp-kinds > [aria-current]").Single()));
        Assert.Equal([("Phoenix", "/Mixes/phoenix-2"), ("XX", "/Mixes/phoenix-2?From=xx")], page.FindAll(".mp-others > a").Select(other => (Read(other), other.GetAttribute("href")!)));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-004")]
    public void WithAnotherMixPickedTheOtherKindsKeepItAndTheUsualOneLeavesTheAddress()
    {
        var page = Open(ThePage(changed: Changed(MixChange.Left, XX)), "?From=xx&Show=left");

        Assert.Equal("/Mixes/phoenix-2?From=xx&Show=up", page.Find(".mp-kinds > a").GetAttribute("href"));
        Assert.Equal([("Phoenix", "/Mixes/phoenix-2?Show=left"), ("XX", "/Mixes/phoenix-2?From=xx&Show=left")], page.FindAll(".mp-others > a").Select(other => (Read(other), other.GetAttribute("href")!)));
        Assert.Contains("scrollIntoView", page.Find("script:not([src])").TextContent, StringComparison.Ordinal);
        Assert.Empty(Open().FindAll("script:not([src])"));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-006")]
    public void AcrossTheChangeOfScaleALineSaysWhyNothingIsUprated()
    {
        var page = Open(ThePage(Exceed, new WhatChanged(Prex3, Exceed, new Dictionary<MixChange, int> { [MixChange.NewSongs] = 0, [MixChange.NewCharts] = 0, [MixChange.Back] = 0, [MixChange.Left] = 0 })));

        Assert.Equal(["Before Exceed a level had a name and a scale of its own, so between Prex 3 and Exceed nothing counts as uprated or downrated.", "Nothing."], page.FindAll(".mp-says").Select(Read));
        Assert.Equal(["0 New songs", "0 New charts", "0 Came back", "0 Left"], page.FindAll(".mp-kinds > *").Select(Read));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-006")]
    [InlineData(0, "The number of notes isn’t what it was, so the steps changed.")]
    [InlineData(1, "The number of notes isn’t what it was, so the steps changed. 1 chart couldn’t be compared.")]
    [InlineData(69, "The number of notes isn’t what it was, so the steps changed. 69 charts couldn’t be compared.")]
    public void ARestepHasBothNumbersOfNotesAndSaysHowManyCouldntBeCompared(int unknown, string says)
    {
        var page = Open(ThePage(changed: Changed(MixChange.Restepped) with { Charts = [Moved("BEMERA", ChartType.Single, 24, 24)], NotesNobodyKnows = unknown }));

        Assert.Equal(says, Read(page.Find(".mp-says")));
        Assert.Equal("BEMERA 1,000 → 1,012 notes +12", Read(page.Find(".mp-moves .who")) + " " + Read(page.Find(".mp-moves small")));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-007")]
    public void AFewUpratedChartsStandWithBothLevelsAndTheWayToThemInTheChartList()
    {
        var page = Open(ThePage(changed: Changed() with { Charts = [Moved("Iolite Sky", ChartType.Double, 20, 21), Moved("The Devil", ChartType.Double, 20, 22)], InTheChartList = new ChartsInTheList(Phoenix2, "change = 'Uprated'", 302) }));

        Assert.Equal(["Double 20", "Double 21", "Double 20", "Double 22"], page.FindAll(".mp-moves [role=img], .mp-moves img.piu-bubble").Select(ball => ball.GetAttribute("aria-label")).OfType<string>());
        Assert.Equal(["▲ 1", "▲ 2"], page.FindAll(".mp-moves [data-way=up]").Select(Read));
        Assert.Equal(("/Charts/phoenix-2/iolite-sky/d21", "Phoenix2"), (page.Find(".mp-moves .mv").GetAttribute("href"), page.Find(".mp-moves .mv").GetAttribute("data-mix")));
        Assert.Equal(("Rated higher than on Phoenix, by the level Phoenix 2 gives them. 302 charts in the chart list", "/Charts?Filter=change = 'Uprated'"), (Read(page.Find(".mp-says")), Decoded(page.Find(".mp-says a"))));
        Assert.Empty(page.FindAll("[data-sp-folders]"));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-007")]
    public void MoreThan36ChartsAreShownAFolderAtATimeTheFullestFirstAndEveryOneIsInTheAnswer()
    {
        var charts = Enumerable.Range(1, 40).Select(at => Moved($"Song {at}", ChartType.Double, 21, 22)).Concat(Enumerable.Range(1, 3).Select(at => Moved($"Other {at}", ChartType.HalfDouble, 19, 20)))
            .Concat([new ChangedChart(One("Together", ChartType.CoOp, Phoenix2, 2))]).ToArray();

        var page = Open(ThePage(changed: Changed(MixChange.NewCharts) with { Charts = charts }));

        Assert.Equal([("D20 3", true), ("D22 40", false), ("Recap: Co-op 1", true)], page.FindAll(".mp-folder").Select(folder => ($"{folder.QuerySelector("h3")!.FirstChild!.TextContent} {Read(folder.QuerySelector("h3 > small"))}", folder.HasAttribute("hidden"))));
        Assert.Equal([("3", "#folder-1", null), ("40", "#folder-2", "true")], page.FindAll("[data-sp-folders] .piu-levelspread a").Select(bar => (Read(bar), bar.GetAttribute("href")!, bar.GetAttribute("aria-current"))));
        Assert.Equal(("Recap: Co-op: 1 chart", "#folder-3"), (page.Find(".mp-few > a").GetAttribute("aria-label"), page.Find(".mp-few > a").GetAttribute("href")));
        Assert.Equal(44, page.FindAll(".mp-moves .mv").Count);
        Assert.Equal([36, 4], page.FindAll("#folder-2 .ap-part").Select(part => part.QuerySelectorAll(".mv").Length));
        Assert.Equal(["#folder-1", "#folder-3"], page.FindAll(".mp-folder:has(> .ap-part:first-of-type > noscript)").Select(folder => $"#{folder.Id}"));
        Assert.Equal("Show 4 more 36 of 40", Read(page.Find("#folder-2 .piu-more")));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-007")]
    public void ALevelFromBeforeExceedHasAFolderByItsName()
    {
        var charts = Enumerable.Range(1, 30).Select(at => new ChangedChart(One($"Song {at}", ChartType.Single, Prex3, 9, slot: LegacySlot.Crazy))).Concat(Enumerable.Range(1, 9).Select(at => new ChangedChart(One($"Nameless {at}", ChartType.Double, Prex3, 5)))).ToArray();

        var page = Open(ThePage(Prex3, Changed(MixChange.Back, Premiere3, Prex3) with { Charts = charts }));

        Assert.Equal([("Crazy 9: 30 charts", "true"), ("Double 5: 9 charts", null)], page.FindAll(".mp-few > a").Select(folder => (folder.GetAttribute("aria-label")!, folder.GetAttribute("aria-current"))));
        Assert.Empty(page.FindAll("[data-sp-folders] .piu-levelspread"));
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-007")]
    public void WhatLeftStandsAsWholeSongsFirstOnTheMixThatHadIt()
    {
        var page = Open(ThePage(changed: Changed(MixChange.Left) with { Songs = [Song("Nxde", One("Nxde", ChartType.Single, Phoenix, 17), One("Nxde", ChartType.Double, Phoenix, 20))], Charts = [new ChangedChart(One("Stayed", ChartType.Double, Phoenix, 15))] }));

        Assert.Equal(["Whole songs1", "Charts of songs that stayed1"], page.FindAll(".mp-changes h3").Select(Read));
        Assert.Equal(("/Songs/nxde", "/Artists/somebody"), (page.Find(".mp-songs[data-gone] .top").GetAttribute("href"), page.Find(".mp-songs .sp-name").GetAttribute("href")));
        Assert.Equal(["/Charts/phoenix/nxde/s17", "/Charts/phoenix/nxde/d20", "/Charts/phoenix/stayed/d15"], page.FindAll(".mp-changes [data-chart][data-mix=Phoenix]").Select(chart => chart.GetAttribute("href")));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-005")]
    [InlineData(0, null, "Not on Phoenix, and on nothing before it. They brought 2 charts.")]
    [InlineData(38, Rise, "Not on Phoenix, and on nothing before it. They brought 2 charts. 38 of them came over from Rise.")]
    [InlineData(38, null, "Not on Phoenix, and on nothing before it. They brought 2 charts. 38 of them came over from another mix.")]
    public void NewSongsSayHowManyChartsTheyBroughtAndHowManyCameOver(int over, MixEnum? from, string says)
    {
        var page = Open(ThePage(changed: Changed(MixChange.NewSongs) with
        {
            Songs = [Song("Bamboo", One("Bamboo", ChartType.Single, Phoenix2, 19), One("Bamboo", ChartType.Double, Phoenix2, 25))], CameOver = over == 0 ? null : new SongsFromElsewhere(over, from), InTheChartList = new ChartsInTheList(Phoenix2, "onMix <> 'Phoenix'", 573)
        }));

        Assert.Equal($"{says} All 573 charts Phoenix didn’t have", Read(page.Find(".mp-says")));
        Assert.Equal(["Bamboo"], page.FindAll(".mp-songs .top").Select(Read));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-003")]
    [InlineData(true, 344, "You’ve passed 344 of 4,940. The ones you haven’t")]
    [InlineData(true, 0, null)]
    [InlineData(false, null, null)]
    public void APlayerReadsHowManyTheyvePassedOnceTheyHave(bool isSignedIn, int? passed, string? says)
    {
        var page = Open(ThePage(Prime) with { Passed = passed }, isSignedIn: isSignedIn);

        Assert.Equal(isSignedIn, _asked!.UserId != null);
        Assert.Equal(says == null ? [] : [says], page.FindAll(".sp-meter").Select(Read));
        if (says != null) Assert.Equal("/Charts?Mixes=prime&Filter=passed = false", Decoded(page.Find(".sp-meter a")));
    }
}
