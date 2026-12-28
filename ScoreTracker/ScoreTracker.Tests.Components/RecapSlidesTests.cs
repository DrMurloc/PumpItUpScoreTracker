using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Components.Theming;
using Moq;
using System.Text.Encodings.Web;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Html;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Recaps.Frame;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapSlidesTests : RecapTestBase
{
    private static readonly CoverSlide OnThePad = new(new[] { MixEnum.Phoenix2, MixEnum.Phoenix }, false);
    private static readonly GoodbyeSlide WithoutASong = new(415, null);

    [Fact]
    [Trait("Verifies", "DECK-018")]
    public async Task WhatWaitsBehindASlideIsSentAsTextSoTheBrowserBuildsNoneOfItBeforeSomebodyOpensIt()
    {
        var recap = new PagesBehindAsText(new HtmlString("<p>A</p><template data-behind=\"sh-x\"><b>1 &lt; 2</b></template>"));
        await using var page = new StringWriter();
        await using var atOnce = new StringWriter();

        await recap.WriteToAsync(page);
        recap.WriteTo(atOnce, HtmlEncoder.Default);

        Assert.Equal("<p>A</p><script type=\"text/html\" data-behind=\"sh-x\"><b>1 &lt; 2</b></script>", page.ToString());
        Assert.Equal(page.ToString(), atOnce.ToString());
    }

    [Fact]
    [Trait("Verifies", "Y26-001")]
    public void TheSlidesKeepTheirOrderAndOneThatIsNotTheirsLeavesNoGap()
    {
        var year = AYear(new WhatHappened.TheRebuild(61, 0, Array.Empty<SoFar>()));
        var type = AType(PlayerType2026.PumpMashter, new BadgeProof.PumpMashter(1.6, .7));
        var card = new CardSlide(Array.Empty<Proof>());

        var numbers = new NumbersSlide([new MixInNumbers(MixEnum.Phoenix2, 3, 1_217, 6)], false);

        Assert.Equal(new[] { "cover", "bye", "numbers", "year", "type", "card", "yours" }, SlidesOf(DeckOf(OnThePad, WithoutASong) with
            { Numbers = numbers, Year = year, Type = type, Card = card }));
        Assert.Equal(new[] { "cover", "year", "early", "card", "yours" },
            SlidesOf(DeckOf(OnThePad) with { Year = year, Early = new EarlySlide(), Card = card }));
        Assert.Equal(new[] { "cover", "yours" }, SlidesOf(DeckOf(OnThePad)));

        string?[] SlidesOf(RecapDeck deck)
        {
            return Draw(Opened(deck)).FindAll("main > :not(.stamp, template)").Select(s => s.GetAttribute("data-s")).ToArray();
        }
    }

    [Fact]
    [Trait("Verifies", "Y26-002")]
    public void TheCoverNamesThePlayerAndEveryGameOfTheirYear()
    {
        var cover = Draw(Opened(DeckOf(OnThePad))).Find(".cover");

        Assert.Equal("PIU Scores presents", Words(cover.QuerySelector(".by")!));
        Assert.Equal("2026", cover.QuerySelector("h1 [role=img]")!.GetAttribute("aria-label"));
        Assert.Equal("PLAYERONE", Words(cover.QuerySelector(".who")!));
        Assert.Equal("Phoenix 2. Phoenix.", Words(cover.QuerySelector(".mix")!));
    }

    [Theory]
    [InlineData(false, "Step on", 0)]
    [InlineData(true, "Press on", 3)]
    [Trait("Verifies", "Y26-002")]
    public void TheButtonThatLeadsOnLiesOnAPadOrOnAKeyboard(bool isOnKeyboard, string says, int letters)
    {
        var cover = Draw(Opened(DeckOf(OnThePad with { IsOnKeyboard = isOnKeyboard }))).Find(".cover");

        Assert.Equal(says, cover.QuerySelector("button[data-go=next]")!.GetAttribute("aria-label"));
        Assert.Equal(says, cover.QuerySelector(".pad .c text")!.TextContent);
        Assert.Equal(letters, cover.QuerySelectorAll(".pad text").Length - 1);
        Assert.Equal(5, cover.QuerySelectorAll(".pad .f").Length);
    }

    [Fact]
    [Trait("Verifies", "Y26-003")]
    public void GoodbyeNamesTheDayAndTheChartOfTheLastPlayOnPhoenix()
    {
        var bye = Draw(Opened(DeckOf(goodbye: new GoodbyeSlide(2_853, new LastSong(new DateOnly(2026, 8, 1), LogIn.Id))),
            charts: LogIn)).Find(".bye");

        Assert.Equal("Goodbye, Phoenix", Words(bye.QuerySelector("h2")!));
        Assert.Equal(new[]
        {
            "August 1. Your last song on Phoenix: Log In S20.",
            "2,853 passed charts left behind. Phoenix 2 started you at zero."
        }, bye.QuerySelectorAll(".tx p").Select(Words));
        Assert.Equal("Log In", bye.QuerySelector(".pic img")!.GetAttribute("alt"));
        Assert.Equal("S20", bye.QuerySelector(".ball")!.GetAttribute("alt"));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public void AChartsBubbleOnASlideGlowsInColorsTheRecapsOwnStylesheetHas()
    {
        var chart = LogIn with { Mix = MixEnum.Phoenix2 };
        HardmodeReader.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { new HardmodeChartEntry(chart.Id, chart.Type, 20, 0, 0, 0, 0) });

        var ball = Draw(Opened(DeckOf(goodbye: new GoodbyeSlide(2_853, new LastSong(new DateOnly(2026, 8, 1), chart.Id))), charts: chart)).Find(".bye .ball");

        Assert.Equal(("rare", "S20"), (ball.GetAttribute("data-glow"), ball.QuerySelector("img")!.GetAttribute("alt")));
        var stylesheet = SourceTree.ReadAllText("ScoreTracker/ScoreTracker/wwwroot/css/recap.css");
        Assert.Contains($"--hard-mark:{MixPalette.HardmodeMark};", stylesheet);
        Assert.Contains($"--easy-mark:{MixPalette.EasyMark};", stylesheet);
    }

    [Fact]
    [Trait("Verifies", "Y26-003")]
    public void GoodbyeWithoutALastSongDrawsHowManyPassesAreLeftBehind()
    {
        var bye = Draw(Opened(DeckOf(goodbye: WithoutASong))).Find(".bye");

        Assert.Equal("415 passed charts left behind. Phoenix 2 started you at zero.", Words(bye.QuerySelector(".tx")!));
        Assert.Equal("415", bye.QuerySelector(".sum [role=img]")!.GetAttribute("aria-label"));
        Assert.Empty(bye.QuerySelectorAll(".pic, .ball"));
    }

    [Fact]
    [Trait("Verifies", "Y26-003")]
    [Trait("Verifies", "DECK-008")]
    public void AChartThatHasLeftPhoenix2SinceIsNotNamedAndTheDeckStillOpens()
    {
        var bye = Draw(Opened(DeckOf(goodbye: new GoodbyeSlide(415, new LastSong(new DateOnly(2026, 8, 1), Guid.NewGuid()))),
            charts: LogIn)).Find(".bye");

        Assert.Equal("415 passed charts left behind. Phoenix 2 started you at zero.", Words(bye.QuerySelector(".tx")!));
        Assert.Empty(bye.QuerySelectorAll(".pic, .ball"));
    }

    [Fact]
    [Trait("Verifies", "Y26-003")]
    public void ALastSongOfTheYearBeforeSaysWhichYear()
    {
        var bye = Draw(Opened(DeckOf(goodbye: new GoodbyeSlide(60, new LastSong(new DateOnly(2025, 12, 10), LogIn.Id))),
            charts: LogIn));

        Assert.Contains("December 10, 2025. Your last song", Words(bye.Find(".bye .tx")));
    }

    [Fact]
    [Trait("Verifies", "Y26-003")]
    public void ASongWithoutAPictureShowsItsName()
    {
        var song = ChartOf("Extreme Music School 1st period feat. Nanahira", ChartType.Double, 23, "");
        var bye = Draw(Opened(DeckOf(goodbye: new GoodbyeSlide(60, new LastSong(new DateOnly(2026, 8, 1), song.Id))),
            charts: song)).Find(".bye");

        Assert.Empty(bye.QuerySelectorAll(".pic img"));
        Assert.Equal("Extreme Music School 1st period feat. Nanahira", Words(bye.QuerySelector(".nopic b")!));
        Assert.Equal("--z:10.5", bye.QuerySelector(".nopic")!.GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "DECK-015")]
    public void OverASlideStandsWhoseRecapItIsAndItLeadsBackToTheirPage()
    {
        var deck = Draw(Opened(DeckOf(OnThePad, WithoutASong), "O'Clock",
            "https://piuimages.arroweclip.se/avatars/p2/abc.png"));
        var plate = deck.Find(".bye .np");

        Assert.Equal("PIU Scores · 2026", Words(plate.QuerySelector("small")!));
        Assert.Equal("O'Clock", Words(plate.QuerySelector("b")!));
        Assert.Equal("https://piuimages.arroweclip.se/small/avatars/abc.webp",
            plate.QuerySelector(".face img")!.GetAttribute("src"));
        foreach (var way in new[] { plate, deck.Find(".cover .who") })
        {
            Assert.Equal($"/Player/{PlayerOne}", way.GetAttribute("href"));
            Assert.Equal("Back to O'Clock’s page", way.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void SomebodyWithoutAPictureGetsALetter()
    {
        var face = Draw(Opened(DeckOf(goodbye: WithoutASong), "_ 구두쇠")).Find(".np .face");

        Assert.Equal("구", face.TextContent);
        Assert.Null(face.QuerySelector("img"));
    }

    [Fact]
    public void EverySlideIsCalledByItsOwnHeading()
    {
        var deck = Draw(Opened(DeckOf(OnThePad, WithoutASong)));

        Assert.All(deck.FindAll(".s"), slide =>
            Assert.Matches("^H[12]$", deck.Find("#" + slide.GetAttribute("aria-labelledby")).TagName));
    }

    [Fact]
    [Trait("Verifies", "DECK-019")]
    public void OnlyTheSlideThePageOpensOnArrivesByItself()
    {
        Assert.Equal(new[] { "s cover in", "s bye", "s yours" },
            Draw(Opened(DeckOf(OnThePad, WithoutASong))).FindAll(".s").Select(s => s.ClassName));
    }

    [Theory]
    [InlineData("1,254", "0 0 300.8 88", "--a:3.418")]
    [InlineData("12,000", "0 0 370.8 88", "--a:4.214")]
    [InlineData("1 254", "0 0 288.8 88", "--a:3.282")]
    public void ANumberIsAsWideAsItsDigits(string number, string box, string ratio)
    {
        var art = RenderComponent<Web.Components.Recaps.Parts.NumberArt>(p => p.Add(a => a.Text, number)).Find("svg");

        Assert.Equal(box, art.GetAttribute("viewBox"));
        Assert.Equal(ratio, art.GetAttribute("style"));
    }

    [Theory]
    [InlineData("en-US", "Step on", null, "translate(372.0 555.6) scale(0.907 0.816)")]
    [InlineData("ko-KR", "누르세요", "160.0", null)]
    public void TheWordsOnThePanelFillIt(string language, string says, string? squeezedTo, string? place)
    {
        In(language);
        var words = Draw(Opened(DeckOf(OnThePad with { IsOnKeyboard = language != "en-US" }))).Find(".pad .c text");

        Assert.Equal(says, words.TextContent);
        Assert.Equal(squeezedTo == null, words.GetAttribute("textLength") == null);
        if (place != null) Assert.Equal(place, words.GetAttribute("transform"));
    }

    [Theory]
    [InlineData("ko-KR", true)]
    [InlineData("ja-JP", true)]
    [InlineData("fr-FR", false)]
    [Trait("Verifies", "DECK-017")]
    public void ANameInAKoreanOrJapaneseTitleGoesWithoutTheTitleLetters(string language, bool goesWithout)
    {
        In(language);

        Assert.Equal(goesWithout, Draw(Opened(DeckOf(OnThePad))).FindAll(".cover .who .na").Count == 1);
    }
}
