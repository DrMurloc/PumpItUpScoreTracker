using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class SessionsTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int Sessions = 6;
    private const int Plays = 12;
    private const string TheConnection = "**/_blazor/negotiate**";
    private const string LosesItsPlaceUntilTheTowersHaveTheirHeight = """
        addEventListener('DOMContentLoaded', () => new MutationObserver((_, seen) => {
          if (document.querySelector('[data-sn-first]')) return;
          seen.disconnect(); scrollTo(0, 0);
        }).observe(document.body, { childList: true, subtree: true }));
        """;

    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private readonly TaskCompletionSource _connects = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ILocator Title => Page.Locator("h1");

    private ILocator Total => Page.Locator("[data-sn-total]");

    private ILocator FirstScreen => Page.Locator("[data-sn-first]");

    private ILocator Rows => Page.Locator(".sn-plays .piu-chartrow:visible");

    private ILocator Cards => Page.Locator(".sn-built > .piu-built:visible");

    private ILocator Story => Page.Locator("#sn-story");

    private Task IsAtSessionAsync(int number) => Expect(Page).ToHaveURLAsync(new Regex($"session={SampleNights.All.Session(number)}$", RegexOptions.None, AMoment));

    private async Task ShowsAsync(int session)
    {
        await Expect(Title).ToContainTextAsync($"Session {session}, ");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    private Task<double> DownAsync() => Page.EvaluateAsync<double>("scrollY");

    private Task MarkThePageAsync() => Page.EvaluateAsync("() => { window.isTheSamePage = true; }");

    private Task<bool> IsTheSamePageAsync() => Page.EvaluateAsync<bool>("window.isTheSamePage === true");

    private Task OpenBeforeItConnectsAsync(Engine engine, bool phone = false, string? script = null) => OpenAsync("NightsThenLive", engine, phone, async page =>
    {
        if (script != null) await page.AddInitScriptAsync(script);
        await page.RouteAsync(TheConnection, async route =>
        {
            await _connects.Task;
            await route.ContinueAsync();
        });
    });

    private async Task PullToAsync(int from, int to)
    {
        var bars = (await Page.Locator(".piu-strip .bars").BoundingBoxAsync())!;
        float Across(int session) => bars.X + bars.Width / Sessions * (session - .5f);
        await Page.Mouse.MoveAsync(Across(from), bars.Y + bars.Height / 2);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(Across(to), bars.Y + bars.Height / 2, new MouseMoveOptions { Steps = 5 });
    }

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [Trait("Verifies", "SESSION-026")]
    [InlineData(Engine.Chrome)]
    public async Task BeforeTheLivePageIsUpAFactABarAndACardLeadWhereTheySay(Engine engine)
    {
        await OpenAsync("Nights", engine);
        await Page.SetViewportSizeAsync(1280, 500);

        await Page.Locator(".sn-facts > button").Filter(new LocatorFilterOptions { HasText = $"{Plays} plays" }).ClickAsync();
        await Expect(Page.Locator(".sn-plays")).ToBeFocusedAsync();
        await Expect(Page.Locator(".sn-plays")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = .5f });
        await Page.Locator(".sn-facts > button").Filter(new LocatorFilterOptions { HasText = "Daily Step" }).ClickAsync();
        await Expect(Page.Locator("[data-sn-card=daily]")).ToBeFocusedAsync();
        await Expect(Page.Locator("[data-sn-card=daily]")).ToBeInViewportAsync();

        await Page.Locator(".piu-strip").ScrollIntoViewIfNeededAsync();
        await PullToAsync(6, 2);
        await Expect(Total).ToHaveTextAsync("3");
        await Expect(Page.Locator("[data-sn-top]")).ToHaveAttributeAsync("data-sn-pulled", "");
        await Page.Mouse.UpAsync();
        await IsAtSessionAsync(2);
        await ShowsAsync(2);

        await Page.Locator(".piu-sessioncard").Nth(2).ClickAsync();
        await IsAtSessionAsync(4);
        await ShowsAsync(4);
    }

    [Theory]
    [Trait("Verifies", "SESSION-029")]
    [InlineData(Engine.Chrome)]
    public async Task TheTowersArePlayedFromTheFirstSessionToTheOneShown(Engine engine)
    {
        await OpenAsync($"Nights?session={SampleNights.All.Session(4)}", engine, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();
        await Page.EvaluateAsync("""
            () => {
              window.totals = []; const total = document.querySelector('[data-sn-total]');
              new MutationObserver(() => totals.push(total.textContent)).observe(total, { characterData: true, childList: true, subtree: true });
            }
            """);

        await Page.Locator("[data-sn-play]").PressAsync("Enter");
        await Expect(Page.Locator("[data-sn-stop]")).ToBeFocusedAsync();
        await Page.Clock.RunForAsync(10_000);

        await Expect(Page.Locator("[data-sn-play]")).ToBeFocusedAsync();
        Assert.Equal(["1", "3", "6", "10"], await Page.EvaluateAsync<string[]>("totals"));
        await Expect(Page.Locator(".piu-strip input")).ToHaveValueAsync("3");
    }

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [Trait("Verifies", "HARDMODE-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheLivePageComesWhereTheReaderIsAndWhatWasPutAwayStaysAway(Engine engine)
    {
        await OpenBeforeItConnectsAsync(engine, script: LosesItsPlaceUntilTheTowersHaveTheirHeight);
        await Page.Locator("[data-sn-offer]").GetByLabel("Hide this").ClickAsync();
        await Expect(Page.Locator("[data-sn-offer]")).ToBeHiddenAsync();
        var down = await Page.EvaluateAsync<double>("() => { scrollTo(0, document.documentElement.scrollHeight / 2); return scrollY; }");
        Assert.NotEqual(0, down);

        _connects.SetResult();

        await Expect(FirstScreen).ToHaveCountAsync(0);
        Assert.Equal(down, await DownAsync());
        await Expect(Page.Locator("[data-sn-offer]")).ToBeHiddenAsync();
        await RedrawAsync();
        await Expect(Box("offer")).ToHaveTextAsync("true");
    }

    [Theory]
    [Trait("Verifies", "SESSION-016")]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    public async Task NothingMovesWhenTheLivePageComesAndThenThePeers(Engine engine, bool phone)
    {
        await OpenBeforeItConnectsAsync(engine, phone);
        await PagePlaces.StandsStillAsync(Page, "[data-sn-first] .sn-every > :last-child");
        var before = await PlacesAsync();
        Server.Waits();

        _connects.SetResult();
        await Expect(FirstScreen).ToHaveCountAsync(0);
        PagePlaces.NothingMoved(before, await PlacesAsync());
        await Expect(Page.Locator(".sn-plays .peers > button")).ToHaveCountAsync(0);
        Server.Answers();

        await Expect(Page.Locator(".sn-plays .peers > button")).ToHaveTextAsync(["PG · 12 of 120 peers have it", "#105 of 121 peers"]);
        await Expect(Page.Locator(".sn-plays a[href*=MarchOfMurlocs]")).ToHaveCountAsync(1);
        PagePlaces.NothingMoved(before, await PlacesAsync());

        Task<PagePlaces.Place[]> PlacesAsync() => PagePlaces.OfEverythingInAsync(Page, ".sn-all", ".plot, img, svg, .piu-jacket, .peers > button, .sn-march");
    }

    [Theory]
    [Trait("Verifies", "SESSION-004")]
    [Trait("Verifies", "SESSION-022")]
    [Trait("Verifies", "SESSION-029")]
    [InlineData(Engine.Chrome)]
    public async Task OnTheLivePageABarAndACardShowTheirSessionInPlace(Engine engine)
    {
        await OpenAsync("LiveNights", engine);
        await MarkThePageAsync();

        await PullToAsync(6, 2);
        await Expect(Total).ToHaveTextAsync("3");
        await Page.Mouse.UpAsync();
        await ShowsAsync(2);
        await IsAtSessionAsync(2);
        await Expect(Total).ToHaveTextAsync("3");
        await Expect(Page.Locator("[data-sn-top]")).Not.ToHaveAttributeAsync("data-sn-pulled", "");

        await Page.Locator(".piu-sessioncard").Nth(2).ClickAsync();
        await ShowsAsync(4);
        await Page.WaitForFunctionAsync("scrollY === 0");
        await Expect(Total).ToHaveTextAsync("10");
        Assert.True(await IsTheSamePageAsync());
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [Trait("Verifies", "BUILTON-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ShowingTheRestGoesOnAtTheNextOne(Engine engine)
    {
        await OpenAsync("LiveNights", engine);
        foreach (var (rest, all, name) in new[] { (".sn-built + .sn-after", Cards, ""), (".sn-plays", Rows, ".name") })
        {
            var atFirst = await all.CountAsync();
            await Page.Locator($"{rest} [data-sn-more]").PressAsync("Enter");
            await Expect(Page.Locator($"{rest} [data-sn-more]")).ToHaveCountAsync(0);
            Assert.True(atFirst < await all.CountAsync(), $"more than {atFirst} in {rest}");
            await Expect(name.Length == 0 ? all.Nth(atFirst) : all.Nth(atFirst).Locator(name)).ToBeFocusedAsync();
        }
    }

    [Theory]
    [Trait("Verifies", "BUILTON-012")]
    [Trait("Verifies", "BUILTON-016")]
    [Trait("Verifies", "SESSION-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AStoryLeadsBackToWhatOpenedItAndASessionInItIsShownFromTheTop(Engine engine)
    {
        await OpenAsync("LiveNights", engine);
        await Cards.Nth(2).ClickAsync();
        await ExpectOpenAsync("sn-story");
        var down = await DownAsync();
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("sn-story");
        await Expect(Cards.Nth(2)).ToBeFocusedAsync();
        Assert.Equal(down, await DownAsync());

        await Page.Locator(".piu-skyline button.tower").First.ClickAsync();
        await ExpectOpenAsync("sn-story");
        await ExpectStepAsync();
        await BackAsync();
        await ExpectClosedAsync("sn-story");
        await Expect(Page.Locator(".piu-skyline button.tower").First).ToBeFocusedAsync();

        await ReadOnToSessionThreeAsync();
        await Page.WaitForFunctionAsync("scrollY === 0");
        await BackAsync();
        await ShowsAsync(Sessions);
    }

    [Theory]
    [Trait("Verifies", "BUILTON-016")]
    [Trait("Verifies", "SESSION-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackToALinkThatNoBarHasLoadsThePageAgain(Engine engine)
    {
        await OpenAsync($"LiveNights?session={SampleNights.All.EarlierImportOfTheLast}", engine);
        await ShowsAsync(Sessions);
        await MarkThePageAsync();
        await ReadOnToSessionThreeAsync();
        Assert.True(await IsTheSamePageAsync());

        await Page.GoBackAsync();

        await ShowsAsync(Sessions);
        await Expect(Page).ToHaveURLAsync(new Regex($"session={SampleNights.All.EarlierImportOfTheLast}$", RegexOptions.None, AMoment));
        Assert.False(await IsTheSamePageAsync());
    }

    private async Task ReadOnToSessionThreeAsync()
    {
        await Page.EvaluateAsync("scrollTo(0, 100)");
        await Page.Locator("[data-number=Pumbility]").ClickAsync();
        await ExpectOpenAsync("sn-story");
        Assert.True(await DownAsync() > 0);
        await Story.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Session 3", Exact = true }).ClickAsync();
        await ShowsAsync(3);
        await ExpectClosedAsync("sn-story");
        await IsAtSessionAsync(3);
    }

    [Theory]
    [Trait("Verifies", "BUILTON-013")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AStoryThatGaveWayToAChartComesBackWhereItWasRead(Engine engine)
    {
        await OpenAsync("LiveNights", engine);
        await PressAsync("chart-closes");
        await ExpectOpenAsync("read");
        await Page.Locator("#read > .body").EvaluateAsync("body => { body.scrollTop = 60; }");
        await Box("chart").EvaluateAsync("button => button.click()");
        await ExpectClosedAsync("read");

        await PressAsync("chart-closes");

        await ExpectOpenAsync("read");
        Assert.Equal(60, await Page.Locator("#read > .body").EvaluateAsync<int>("body => Math.round(body.scrollTop)"));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-003")]
    [Trait("Verifies", "SESSIMP-006")]
    [InlineData(Engine.Chrome)]
    public async Task TheLoginsAnswerTakesTheFocusAndOnceItRunsTheImportHasItAndThePageIsAtItsTop(Engine engine)
    {
        await OpenAsync("LiveNights", engine);
        var login = Box("login");
        await Page.Locator("[data-sn-import] .piu-btn").ClickAsync();
        await ExpectOpenAsync("login");
        await Expect(login.Locator("[name=username]")).ToBeFocusedAsync();
        await login.Locator("[name=username]").FillAsync("nightjar");
        await login.Locator("[name=password]").FillAsync("wrong");
        await Button("Go").PressAsync("Enter");
        await Expect(login.Locator(".error")).ToBeVisibleAsync();
        await Expect(login.Locator("[name=password]")).ToBeFocusedAsync();

        await login.Locator("[name=password]").FillAsync("horse");
        await Button("Go").PressAsync("Enter");
        await Expect(login.Locator("input:checked")).ToBeFocusedAsync();
        await Page.EvaluateAsync("scrollTo({ top: 400, behavior: 'instant' })");
        await Button("Go").PressAsync("Enter");

        await ExpectClosedAsync("login");
        await Expect(Page.Locator("[data-sn-import] .piu-btn")).ToBeFocusedAsync();
        await Page.WaitForFunctionAsync("scrollY === 0");
    }

    [Theory]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "SESSIMP-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheOptionsOpenOnceAndBackStaysOnThePage(Engine engine)
    {
        await OpenBeforeItConnectsAsync(engine);
        await Page.EvaluateAsync("() => { addEventListener('keydown', () => document.querySelector('[data-sn-options]').click()); }");
        await Page.Keyboard.PressAsync("o");
        _connects.SetResult();

        await ExpectOpenAsync("options");
        await ExpectStepAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/NightsThenLive");
        await BackAsync();
        await ExpectClosedAsync("options");
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/NightsThenLive");
        await Page.ReloadAsync();
        await Expect(FirstScreen).ToHaveCountAsync(0);
        await RedrawAsync();
        await ExpectClosedAsync("options");
    }
}
