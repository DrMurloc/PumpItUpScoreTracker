using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class DrawerOnTheListTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string TheConnection = "**/_blazor/negotiate**";

    private readonly TaskCompletionSource _connects = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ILocator Filters => Page.Locator("[data-cl-live] [commandfor=filters]:visible").Filter(new LocatorFilterOptions { HasText = "Filters" });

    private ILocator Field => Page.Locator("[data-cl-live] input[type=search]").First;

    private ILocator Said => Page.Locator("[data-cl-live] .fd-said");

    private ILocator Show => Page.Locator("#filters > .foot > [data-kind=primary]");

    private ILocator Chip(string words) => Page.Locator(".fd-options .piu-chip").Filter(new LocatorFilterOptions { HasText = words }).First;

    private async Task UntilItIsLiveAsync()
    {
        await Expect(Page.Locator("[data-cl-first]")).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => history.state?.chartList");
    }

    private async Task OpenListAsync(Engine engine, string query = "", bool phone = false)
    {
        await OpenAsync($"ChartList{query}", engine, phone, FromAnotherPageAsync);
        await UntilItIsLiveAsync();
    }

    private Task AddressIsAsync(string query) => Page.WaitForFunctionAsync("query => decodeURIComponent(location.search.replaceAll('+', ' ')) === query", query, new PageWaitForFunctionOptions { Timeout = 20_000 });

    private async Task InTheDrawerAsync()
    {
        await Filters.ClickAsync();
        await ExpectOpenAsync("filters");
        await Expect(Page.Locator(".fd-options")).ToBeVisibleAsync();
        await StillAsync(Box("filters"));
    }

    private Task ExpectOneNumberAsync() => Page.WaitForFunctionAsync(
        "() => { const list = document.querySelector('[data-cl-live]:not([aria-busy]) .piu-searchline > .count > b'), foot = document.querySelector('#filters > .foot > [data-kind=primary]'); return list && foot.textContent.trim() === `Show ${list.textContent} charts`; }");

    private async Task PressThreeAsync()
    {
        await Chip("Remix").ClickAsync();
        await Chip("K-Pop").ClickAsync();
        await Chip("Full Song").ClickAsync();
        await Expect(Said).ToContainTextAsync("full songs");
        await ExpectOneNumberAsync();
    }

    private const string TheThree = "songType in ('Remix', 'Full Song') and channel = 'K-Pop'";

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task AllThatsDoneInTheDrawerIsOneStepHoweverItsClosedAndBackBringsTheListAtTheHeightItWasLeft(Engine engine, bool byBack)
    {
        await OpenListAsync(engine, "?Text=o", phone: true);
        var steps = await Page.EvaluateAsync<int>("history.length");
        await Page.EvaluateAsync("scrollTo(0, 700)");
        var left = await Page.EvaluateAsync<double>("scrollY");

        await InTheDrawerAsync();
        await PressThreeAsync();
        await AddressIsAsync("?Text=o");
        if (byBack) await BackAsync();
        else await Show.ClickAsync();

        await ExpectClosedAsync("filters");
        await AddressIsAsync($"?Text=o&Filter={TheThree}");
        Assert.Equal(steps + 1, await Page.EvaluateAsync<int>("history.length"));
        await Expect(Filters).ToContainTextAsync("2");

        await BackAsync();
        await AddressIsAsync("?Text=o");
        await Expect(Said).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("top => Math.abs(scrollY - top) < 2", left);
        await Page.GoForwardAsync();
        await AddressIsAsync($"?Text=o&Filter={TheThree}");
        await Expect(Page.Locator("[data-cl-live] .fd-said .piece:visible")).ToHaveCountAsync(2);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFingerThatIsDownWhileTheListBehindGoesToItsTopPressesWhatItWasPutOn(Engine engine)
    {
        await OpenListAsync(engine, phone: true);
        await Page.EvaluateAsync("scrollTo(0, 700)");
        await InTheDrawerAsync();
        Line.Hold();

        await Chip("Remix").ClickAsync();
        await Chip("Full Song").HoverAsync();
        await Page.Mouse.DownAsync();
        Line.LetGo();
        await Expect(Said).ToContainTextAsync("remixes");
        await Page.Mouse.UpAsync();

        await Expect(Said).ToContainTextAsync("full songs");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AWordTypedRightBeforeTheDrawerCountsInItAndIsAStepOfItsOwn(Engine engine)
    {
        await OpenListAsync(engine);
        await Field.FocusAsync();
        await Page.Keyboard.TypeAsync("love");

        await InTheDrawerAsync();
        await AddressIsAsync("?Text=love");
        await ExpectOneNumberAsync();
        await Chip("Not passed").ClickAsync();
        await Expect(Chip("Not passed").Locator("input")).ToBeCheckedAsync();
        await BackAsync();

        await ExpectClosedAsync("filters");
        await AddressIsAsync("?Text=love&Filter=passed = false");
        await BackAsync();
        await AddressIsAsync("?Text=love");
        await BackAsync();
        await AddressIsAsync("");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LookingWithoutChangingAnythingLeavesNoStep(Engine engine)
    {
        await OpenListAsync(engine, "?Filter=songType = 'Remix'&Page=2");

        await InTheDrawerAsync();
        await Chip("K-Pop").ClickAsync();
        await Expect(Chip("K-Pop").Locator("input")).ToBeCheckedAsync();
        await Chip("K-Pop").ClickAsync();
        await Expect(Chip("K-Pop").Locator("input")).Not.ToBeCheckedAsync();
        await Page.Keyboard.PressAsync("Escape");

        await ExpectClosedAsync("filters");
        await UntilThePageHasDrawnAsync();
        await AddressIsAsync("?Filter=songType = 'Remix'&Page=2");
        await ExpectOneBackToLeaveAsync();
    }

    [Fact]
    [Trait("Verifies", "CHLIST-018")]
    public async Task APressBeforeThePageIsLiveOpensTheDrawerOnceItIs()
    {
        await OpenAsync("ChartList?Filter=bpm between 140-160", Engine.Chrome, phone: true, async page => await page.RouteAsync(TheConnection, async route =>
        {
            await _connects.Task;
            await route.ContinueAsync();
        }));
        await Page.Locator("[data-cl-first] .fd-said .piece button").First.TapAsync();

        _connects.SetResult();

        await ExpectOpenAsync("filters");
        await Expect(Chip("140 to 160").Locator("input")).ToBeCheckedAsync();
        await Expect(Chip("140 to 160")).ToBeInViewportAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-018")]
    [InlineData(1280, 800, false)]
    [InlineData(390, 844, true)]
    [InlineData(750, 740, true)]
    [InlineData(844, 340, false)]
    public async Task OneButtonOpensItAtTheThumbOrBesideTheSearchAndNothingLiesUnderIt(int width, int height, bool atTheThumb)
    {
        await OpenListAsync(Engine.Chrome, phone: width < 960);
        await Page.SetViewportSizeAsync(width, height);

        await Expect(Filters).ToHaveCountAsync(1);
        await Expect(Page.Locator("[data-cl-live] .piu-dock:visible")).ToHaveCountAsync(atTheThumb ? 1 : 0);
        await Page.EvaluateAsync("scrollTo(0, 99999)");
        var (pager, button) = ((await Page.Locator("[data-cl-live] .piu-pager").BoundingBoxAsync())!, (await Filters.BoundingBoxAsync())!);
        if (atTheThumb) Assert.True(pager.Y + pager.Height <= button.Y, $"the pager ends at {pager.Y + pager.Height}, and the button begins at {button.Y}");
        Assert.InRange(button.Height, atTheThumb ? 44 : 32, 60);
    }

    private Task UntilThePageHasDrawnAsync() => Expect(Page.Locator("[data-cl-live]:not([data-filtering]):not([aria-busy])")).ToHaveCountAsync(1);
}
