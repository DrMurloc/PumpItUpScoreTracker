using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Panel;

public sealed class ElsewhereTests(StorybookFixture storybook) : PanelTestBase(storybook)
{
    private const string TheRest = "**/Search/Elsewhere/**";

    private ILocator Names(string heading) => Page.GetByRole(AriaRole.Group, new PageGetByRoleOptions { Name = heading, Exact = true }).GetByRole(AriaRole.Option);

    private ILocator NothingIsCalledThat => Panel.Locator("[data-panel=nothing]");

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    [Trait("Verifies", "SEARCH-026")]
    public async Task ASongOfAnotherMixSaysWhichOneAndWhenHasNoBallsAndOpensItsPage()
    {
        await OpenAsync();
        await TypeAsync("adios");

        var songs = Names("On other mixes");
        await Expect(songs).ToHaveCountAsync(3);
        await Expect(Panel.GetByText("Nothing on Phoenix 2")).ToBeVisibleAsync();
        Assert.Equal(["Adios", "Adios", "Adios - FULL SONG -"], await WordsOf(songs));
        Assert.Equal(["XX, 2019 · Everglow", "Fiesta 2, 2012 · Eun Ji Won", "NXA, 2008"], await WordsOf(songs, "small"));
        await Expect(songs.Locator(".sh-ball")).ToHaveCountAsync(0);
        await Expect(NothingIsCalledThat).ToBeHiddenAsync();
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Songs/adios-everglow");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    [Trait("Verifies", "SEARCH-015")]
    public async Task ArtistsAndMixesSayHowMuchTheyHoldAndOpenTheirPages()
    {
        await OpenAsync();
        await TypeAsync("banya");
        await Expect(Marked.Locator("[data-part=many]")).ToHaveTextAsync("94 songs");
        Assert.Equal(["BanYa"], await WordsOf(Marked));
        await Expect(Marked.Locator(".sh-fan img")).ToHaveCountAsync(3);
        Assert.Equal(["BanYa Production"], await WordsOf(Names("Song Artists")));

        await TypeAsync("slam");
        await Expect(Names("Song Artists").Locator("small")).ToHaveTextAsync("as SLAM");

        await TypeAsync("nimgo");
        await Expect(Marked.Locator("small")).ToHaveTextAsync("Step artist");
        await Expect(Marked.Locator("[data-part=many]")).ToHaveTextAsync("15 charts");

        await TypeAsync("everglow");
        await Expect(Names("Song Artists").Locator("small")).ToHaveTextAsync("Adios");
        await Expect(Names("Song Artists").Locator("[data-part=many]")).ToHaveTextAsync("1 song");
        await Expect(Names("Song Artists").Locator("[data-part=link]")).ToHaveAttributeAsync("href", "/Songs/adios-everglow");

        await TypeAsync("prex");
        await Expect(Marked.Locator("[data-part=year]")).ToHaveTextAsync("2003");
        await TypeAsync("phoenix");
        await Expect(Marked.Locator(".sh-slot img")).ToHaveAttributeAsync("src", "/img/mixes/phoenix.png");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Mixes/phoenix");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    [Trait("Verifies", "SEARCH-019")]
    public async Task SeeAllLeadsToSongsWithWhatWasTypedOnTheMixAndOnAllOfThem()
    {
        await OpenAsync();
        await TypeAsync("love");

        var (here, everywhere) = (Panel.GetByText("See all 14"), Panel.GetByText("See 18 on All Mixes"));
        await Expect(here).ToHaveAttributeAsync("href", "/Songs?Text=love");
        await Expect(everywhere).ToHaveAttributeAsync("href", "/Songs?Mixes=All&Text=love");
        await TypeAsync("step");
        await Expect(Names("On other mixes")).ToHaveCountAsync(1);
        await Expect(here).ToHaveCountAsync(0);
        await Expect(Marked.Locator("small")).ToHaveTextAsync("SID-Sound");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-015")]
    [Trait("Verifies", "SEARCH-029")]
    public async Task WhatIsOnTheMixIsThereAtOnceAndKeepsItsMarkWhenTheRestArrives(Engine engine)
    {
        var letItCome = await OpenWithTheRestOnItsWayAsync(engine);
        await TypeAsync("love");
        Assert.Equal(["Love Witch"], await WordsOf(Marked));
        await Expect(Names("On other mixes")).ToHaveCountAsync(0);
        foreach (var key in new[] { "ArrowDown", "ArrowDown", "ArrowRight", "ArrowRight" }) await Page.Keyboard.PressAsync(key);
        var (row, ball) = (await WordsOf(Marked), await BallsAsync(Marked, "[data-on]"));

        letItCome();

        await Expect(Names("On other mixes")).ToHaveCountAsync(3);
        Assert.Equal(row, await WordsOf(Marked));
        Assert.Equal(ball, await BallsAsync(Marked, "[data-on]"));
        await Expect(Box).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "SEARCH-015")]
    public async Task AMarkNobodyMovedGoesToTheAnswerWhenTheRestArrivesAndARowWithTheFocusKeepsIt()
    {
        var letItCome = await OpenWithTheRestOnItsWayAsync(Engine.Chrome);
        await TypeAsync("banya");
        Assert.Equal(["BANYA HIPHOP REMIX"], await WordsOf(Marked));
        letItCome();
        await Expect(Marked).ToContainTextAsync("94 songs");

        await Page.CloseAsync();
        letItCome = await OpenWithTheRestOnItsWayAsync(Engine.Chrome);
        await TypeAsync("banya");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Marked).ToBeFocusedAsync();
        letItCome();
        await Expect(Names("On other mixes")).ToHaveCountAsync(1);

        await Expect(Marked).ToBeFocusedAsync();
        Assert.Equal(["BANYA HIPHOP REMIX"], await WordsOf(Marked));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-026")]
    public async Task AnEnterBeforeTheRestIsThereWaitsForItWhenTheMixHasNothing(Engine engine)
    {
        var letItCome = await OpenWithTheRestOnItsWayAsync(engine);
        await TypeAsync("adios");
        await Expect(Names("Players")).ToHaveCountAsync(0);
        await Expect(NothingIsCalledThat).ToBeHiddenAsync();
        await Page.Keyboard.PressAsync("Enter");
        await ExpectAddressAsync(Here);

        letItCome();

        await ExpectAddressAsync("/Songs/adios-everglow");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "SEARCH-026")]
    public async Task APressThatIsDownWhenTheRestArrivesLandsOnItsRow(Engine engine)
    {
        People = $"[{Somebody}]";
        var letItCome = await OpenWithTheRestOnItsWayAsync(engine);
        await TypeAsync("adios");
        await Names("Players").Locator("[data-part=link]").HoverAsync();
        await Page.Mouse.DownAsync();

        await Page.RunAndWaitForResponseAsync(() => { letItCome(); return Task.CompletedTask; }, TheRest);
        await FramesAsync(5);
        await Expect(Names("On other mixes")).ToHaveCountAsync(0);
        await Page.Mouse.UpAsync();

        await ExpectAddressAsync("/Player/7");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    [Trait("Verifies", "SEARCH-024")]
    public async Task ARestThatCannotBeReadOnceIsAskedForWithTheNextLetterAndNothingIsSaidOfOtherMixesMeanwhile()
    {
        await OpenAsync();
        await Page.RouteAsync(TheRest, route => route.AbortAsync());
        await TypeAsync("adio");
        await Expect(NothingIsCalledThat).ToContainTextAsync("Nothing is called “adio” on Phoenix 2.");

        await Page.UnrouteAsync(TheRest);
        await Page.Keyboard.TypeAsync("s");

        await Expect(Names("On other mixes")).ToHaveCountAsync(3);
        await Expect(NothingIsCalledThat).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    public async Task ASongThatIsBackOnTheMixSinceTheFileWasKeptIsListedOnceAndEveryNameIsPutInAsText()
    {
        await OpenAsync();
        await Page.RouteAsync(TheRest, route => route.FulfillAsync(new RouteFulfillOptions
        {
            ContentType = "application/json",
            Body = """
                {"mixes":[{"name":"XX <i>","to":"/Mixes/xx","year":2019,"songs":9}],
                 "songs":[{"name":"Gargoyle","artist":"Nobody","picture":"https://piu.test/a.png","page":"gargoyle"},{"name":"Gargoyle <b>Two</b>","artist":"<b>","picture":"https://piu.test/b.png","page":"two","isTwin":true}],
                 "songArtists":[{"name":"Gargoyle <img src=x onerror=alert(1)>","made":1,"knownAs":["<u>Gar"],"songs":["goblin"]}],"stepArtists":[],"onTheMix":{}}
                """
        }));
        await TypeAsync("gargoyle");

        await Expect(Names("On other mixes").Locator("[data-part=name]")).ToHaveTextAsync(["Gargoyle <b>Two</b>"]);
        Assert.Equal(["XX <i>, 2019 · <b>"], await WordsOf(Names("On other mixes"), "small"));
        Assert.Equal(["Gargoyle <img src=x onerror=alert(1)>"], await WordsOf(Names("Song Artists")));
        await TypeAsync("xx i");
        await Expect(Marked.Locator("[data-part=name]")).ToHaveTextAsync("XX <i>");
        await TypeAsync("<u>gar");
        await Expect(Names("Song Artists")).ToHaveCountAsync(1);
        await Expect(Panel.Locator("[data-panel=found] :is(u, img[src=x])")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhoDoesntSeeEveryMixIsAskedForNothingMoreAndAnsweredAsBefore()
    {
        var asked = new List<string>();
        await OpenAsync($"{Here}&onemix", before: page =>
        {
            page.Request += (_, request) => asked.Add(request.Url);
            return Task.CompletedTask;
        });
        await Menu.ClickAsync();
        await Expect(Panel.Locator("[data-panel=try]")).ToHaveTextAsync("Try a song, a player, or a level like D22");
        await TypeAsync("adios");
        await Expect(NothingIsCalledThat).ToHaveTextAsync("Nothing is called “adios” on Phoenix 2.");
        await TypeAsync("pumb");
        await Expect(Names("Pages")).ToHaveCountAsync(3);
        await TypeAsync("love");
        await Expect(Panel.Locator("[data-part=all]")).ToHaveAttributeAsync("href", "/Charts?Song=love");
        await Expect(Panel.Locator("[data-entry=songs], template[data-empty=other], [data-also], [data-on-the-mix]")).ToHaveCountAsync(0);
        await TypeAsync("gargoyle");
        await Page.Keyboard.PressAsync("Enter");

        await ExpectAddressAsync("/Charts/phoenix-2/gargoyle/s22");
        Assert.DoesNotContain(asked, address => address.Contains("/Search/Elsewhere"));
    }

    private const string Somebody = """{"name":"ADIOSFAN","tag":null,"mark":null,"picture":"https://piu.test/face.png","country":null,"flag":null,"to":"/Player/7"}""";

    private async Task<Action> OpenWithTheRestOnItsWayAsync(Engine engine)
    {
        var mayCome = new TaskCompletionSource();
        await OpenAsync(engine: engine);
        await Page.RouteAsync(TheRest, async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        return mayCome.SetResult;
    }
}
