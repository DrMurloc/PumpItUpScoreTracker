using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class SongPagesOfflineTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string NotesWhenChartsOpenInPlace = """
        const add = EventTarget.prototype.addEventListener;
        EventTarget.prototype.addEventListener = function (type, ...more) { if (type === 'click' && this.matches?.('.sp')) window.opensInPlace = true; return add.call(this, type, ...more); };
        """;

    private async Task LoseTheLineOfAsync(string what, Engine engine)
    {
        await OpenAsync(what, engine, before: page => page.AddInitScriptAsync(NotesWhenChartsOpenInPlace));
        await Page.WaitForFunctionAsync("window.opensInPlace === true");
        Line.Cut();
        await Expect(Page.Locator(".sp[data-offline]")).ToHaveCountAsync(1, Patiently);
        await Expect(Offline).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [Trait("Verifies", "SONGPAGE-004")]
    [Trait("Verifies", "ARTIST-005")]
    [Trait("Verifies", "ARTIST-006")]
    [Trait("Verifies", "MIXPAGE-007")]
    [InlineData(Engine.Chrome, "Song", ".piu-songtrails a.hit")]
    [InlineData(Engine.Chrome, "SongArtist", ".piu-songcard a.ball")]
    [InlineData(Engine.Chrome, "StepArtist", "a.piu-tile")]
    [InlineData(Engine.Chrome, "Mix", ".mp-moves a.mv:visible")]
    [InlineData(Engine.Safari, "Song", ".piu-songtrails a.hit")]
    [InlineData(Engine.Safari, "SongArtist", ".piu-songcard a.ball")]
    [InlineData(Engine.Safari, "StepArtist", "a.piu-tile")]
    [InlineData(Engine.Safari, "Mix", ".mp-moves a.mv:visible")]
    public async Task AChartPressedWhileTheConnectionIsDownIsALinkToItsPage(Engine engine, string what, string chart)
    {
        await LoseTheLineOfAsync(what, engine);
        await Page.RouteAsync("**/Charts/**", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "<h1>The chart</h1>" }));
        var pressed = Page.Locator(chart).First;
        var address = await pressed.GetAttributeAsync("href");

        await pressed.ClickAsync();

        await Expect(Page.Locator("h1")).ToHaveTextAsync("The chart");
        Assert.Equal(address, new Uri(Page.Url).AbsolutePath);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [Trait("Verifies", "ARTIST-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheRestOfTheSongsStillComeWhileTheConnectionIsDown(Engine engine)
    {
        await LoseTheLineOfAsync("SongArtist", engine);
        await Page.WaitForFunctionAsync("new Promise(done => setTimeout(() => done(true), 700))");

        await Page.Locator("[data-sp-more]:visible").ClickAsync();

        await Expect(Page.Locator(".piu-songcard:visible")).ToHaveCountAsync(30);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherMixToCompareWithIsStillPickedWhileTheConnectionIsDownAndNotWhereThereIsNoNetworkAtAll(Engine engine)
    {
        await LoseTheLineOfAsync("Mix", engine);
        await Page.RouteAsync("**/Mixes/phoenix-2*", route => route.FulfillAsync(new RouteFulfillOptions { ContentType = "text/html", Body = "<h1>Another mix</h1>" }));
        await Page.WaitForFunctionAsync("new Promise(done => setTimeout(() => done(true), 700))");
        var picker = Page.Locator("[data-mp-compares] select");

        await Page.EvaluateAsync("Object.defineProperty(navigator, 'onLine', { value: false, configurable: true })");
        await picker.SelectOptionAsync("XX");
        await Expect(picker).ToHaveValueAsync("Phoenix");
        Assert.Equal("/Lab/Mix", new Uri(Page.Url).AbsolutePath);
        await Page.EvaluateAsync("delete navigator.onLine");
        await picker.SelectOptionAsync("XX");

        await Expect(Page.Locator("h1")).ToHaveTextAsync("Another mix");
        Assert.Equal("/Mixes/phoenix-2?From=xx", new Uri(Page.Url).PathAndQuery);
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [Trait("Verifies", "MIXPAGE-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheFoldersOfAMixStillOpenWhileTheConnectionIsDown(Engine engine)
    {
        await LoseTheLineOfAsync("Mix", engine);
        await Page.WaitForFunctionAsync("new Promise(done => setTimeout(() => done(true), 700))");

        await Page.Locator("[data-sp-more]:visible").ClickAsync();
        await Expect(Page.Locator(".mp-moves .mv:visible")).ToHaveCountAsync(40);
        await Page.GetByLabel("Double 12: 5 charts").ClickAsync();

        await Expect(Page.Locator(".mp-moves .mv:visible")).ToHaveCountAsync(5);
    }
}
