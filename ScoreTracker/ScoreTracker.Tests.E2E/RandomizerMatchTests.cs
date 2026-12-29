using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class RandomizerMatchTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int ALookAtIt = 700;
    private const string Field = ".rz-match .rz-field > li";
    private const string Cards = ".rz-line > [data-card]";
    private const string Thirteen = "/ChartRandomizer#b=13~~level%20between%20S20-S22";

    private readonly List<IBrowserContext> _open = [];
    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        foreach (var level in Enumerable.Range(18, 6))
        foreach (var song in new[] { "Alba", "Brisa", "Cielo", "Duna", "Estrella", "Fuego" })
            await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level}", level, "Single");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.Randomizer), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("PlayerOne");
    }

    public async Task DisposeAsync()
    {
        foreach (var browser in _open) await browser.DisposeAsync();
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(750, 740)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-030")]
    [Trait("Verifies", "RAND-031")]
    [Trait("Verifies", "RAND-032")]
    [Trait("Verifies", "NAV-016")]
    public async Task AMatchFromStartToEndWithBackAReloadAndTheWayOut(int width, int height)
    {
        var page = await OpenAsync(width, height, Thirteen, isSignedIn: true);
        await StartAsync(page, "Friday Bracket, Quarterfinal 2", "PlayerTwo", "PlayerThree");
        await Expect(page.Locator(".rz-now")).ToContainTextAsync("PlayerTwo vs PlayerThree");
        await Expect(page.Locator(".sh-bar")).ToBeHiddenAsync();
        await Expect(page.Locator(".sh-slots")).ToBeHiddenAsync();
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));

        await PressAsync(page, $"{Field} >> nth=2 >> button");
        await PressAsync(page, $"{Field} >> nth=9 >> button");
        await PressAsync(page, ".rz-modes label:has-text('Veto')");
        foreach (var card in new[] { 5, 0, 11, 6 }) await PressAsync(page, $"{Field} >> nth={card} >> button");
        await Expect(page.Locator($"{Field}[data-fate=vetoed]")).ToHaveCountAsync(4);
        await PressAsync(page, ".rz-modes > .piu-btn");
        await Expect(page.Locator(Field)).ToHaveCountAsync(9);
        await PressAsync(page, ".rz-out button >> nth=0");
        await Expect(page.Locator(Field)).ToHaveCountAsync(10);
        await PressAsync(page, ".rz-modes > .piu-iconbtn");
        await StandsAsync(page, inPlay: 9, isProtected: 2, isOut: 4);

        await page.GoBackAsync();
        await Expect(page.Locator(Cards)).ToHaveCountAsync(13);
        await Expect(page.Locator(".rz-match")).ToHaveCountAsync(0);
        Assert.Equal("/ChartRandomizer", new Uri(page.Url).PathAndQuery);
        await PressAsync(page, ".rz-head button:has-text('Back to the match')");
        await StandsAsync(page, inPlay: 9, isProtected: 2, isOut: 4);

        await page.ReloadAsync();
        await Expect(page.Locator(Field).First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.Equal("/ChartRandomizer?on=match", new Uri(page.Url).PathAndQuery);
        await StandsAsync(page, inPlay: 9, isProtected: 2, isOut: 4);
        await PressAsync(page, ".rz-now .which button");
        await Expect(page.Locator(".rz-match")).ToHaveCountAsync(0);

        await PressAsync(page, ".rz-draw button");
        await Expect(page.Locator(".rz-head button:has-text('Back to the match')")).ToHaveCountAsync(0);
        await PressAsync(page, ".rz-go > button");
        await PressAsync(page, ".rz-head button:has-text('Back to the match')");
        await StandsAsync(page, inPlay: 9, isProtected: 2, isOut: 4);
    }

    [Fact]
    [Trait("Verifies", "SPECTATE-004")]
    [Trait("Verifies", "SPECTATE-006")]
    public async Task ABigScreenShowsAllThirteenAndEveryMarkByItself()
    {
        var phone = await OpenAsync(390, 844, Thirteen, isSignedIn: true);
        await StartAsync(phone, "Finals");
        var link = await phone.Locator("[data-copy*='/Randomizer/Live/']").GetAttributeAsync("data-copy");
        await Expect(phone.Locator(Field)).ToHaveCountAsync(13);

        var screen = await OpenAsync(1920, 1080, new Uri(link!).PathAndQuery, ready: ".rz-watch .rz-field > li");
        await Expect(screen.Locator("h1")).ToHaveTextAsync("Finals");
        await Expect(screen.Locator(".rz-field > li")).ToHaveCountAsync(13);
        foreach (var card in await screen.Locator(".rz-field > li").AllAsync())
            await Expect(card).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });

        await PressAsync(phone, ".rz-modes label:has-text('Veto')");
        await PressAsync(phone, $"{Field} >> nth=3 >> button");
        await Expect(screen.Locator(".rz-field > li >> nth=3")).ToHaveAttributeAsync("data-fate", "vetoed");
        await PressAsync(phone, ".rz-modes > .piu-btn");
        await Expect(screen.Locator(".rz-out li")).ToHaveCountAsync(1);
        await Expect(screen.Locator(".rz-out button")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "RAND-029")]
    [Trait("Verifies", "RAND-006")]
    public async Task ASecondQuickPressMarksNothingThatHasJustComeUp()
    {
        var page = await OpenAsync(390, 844, Thirteen);
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [role=menuitem]:has-text('Start a match')");
        await page.WaitForTimeoutAsync(ALookAtIt);

        await page.Locator("#rz-start .foot button").TapAsync();
        await Expect(page.Locator(Field)).ToHaveCountAsync(13);
        var box = (await page.Locator($"{Field} >> nth=8").BoundingBoxAsync())!;
        await page.Touchscreen.TapAsync(box.X + box.Width / 2, box.Y + box.Height / 2);

        await page.WaitForTimeoutAsync(ALookAtIt);
        var marked = await page.Locator($"{Field}[data-fate]").CountAsync();
        await PressAsync(page, $"{Field} >> nth=4 >> button");
        await Expect(page.Locator($"{Field} >> nth=4")).ToHaveAttributeAsync("data-fate", "protected");
        Assert.Equal(0, marked);
    }

    [Theory]
    [InlineData(375, "fr-FR")]
    [InlineData(375, "es-MX")]
    [InlineData(390, "ja-JP")]
    [InlineData(393, "it-IT")]
    [Trait("Verifies", "RAND-030")]
    public async Task TheWordsOfWhatAPressDoesStayInTheirSwitch(int width, string language)
    {
        var page = await OpenAsync(width, 812, Thirteen, language: language);
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [commandfor=rz-start]");
        await PressAsync(page, "#rz-start .foot button");
        await Expect(page.Locator(Field)).ToHaveCountAsync(13);

        Assert.InRange(await page.Locator(".rz-modes > .piu-seg").EvaluateAsync<double>("one => one.lastElementChild.getBoundingClientRect().right - one.getBoundingClientRect().right"), -10, 0);
    }

    [Fact]
    [Trait("Verifies", "RAND-030")]
    public async Task FoldingInTheMiddleOfAMatchKeepsItAndFillsTheLine()
    {
        var page = await OpenAsync(411, 860, Thirteen);
        await StartAsync(page, "Finals");
        await PressAsync(page, $"{Field} >> nth=0 >> button");

        foreach (var (width, height, across) in new[] { (750, 740, "4"), (984, 970, "5"), (411, 860, "3") })
        {
            await page.SetViewportSizeAsync(width, height);
            await page.WaitForFunctionAsync("across => getComputedStyle(document.querySelector('.rz-match .rz-play')).getPropertyValue('--across').trim() === across", across);
            await Expect(page.Locator($"{Field} >> nth=0")).ToHaveAttributeAsync("data-fate", "protected");
            Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
            await Expect(page.Locator(".rz-modes")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        }
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task AVisitorComesBackFromTheSignInToTheDrawTheyHad()
    {
        await fixture.Seed.SeedPhoenixChartAsync("Alba", 20, "Single");
        var page = await OpenAsync(390, 844, "/ChartRandomizer#b=4~~level%20between%20S19-S21");
        var cards = await NamesAsync(page);
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open a:has-text('Save as preset')");
        await page.Locator("a.btn[href^='/PiuGameLogin']").ClickAsync();
        await page.Locator("input[name='username']").FillAsync(PiuGameLoginFlow.Username, new LocatorFillOptions { Timeout = 30_000 });
        await page.Locator("input[name='password']").FillAsync(PiuGameLoginFlow.Password);
        await PiuGameLoginFlow.PressLogInAsync(page);
        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/Setup", new PageWaitForURLOptions { Timeout = 60_000 });
        await page.Locator("button.setup-continue").ClickAsync(new LocatorClickOptions { Timeout = 60_000 });

        await page.WaitForURLAsync(url => new Uri(url).AbsolutePath == "/ChartRandomizer", new PageWaitForURLOptions { Timeout = 60_000 });
        await Expect(page.Locator("html[data-rz] .rz-line [data-card]").First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.Equal(cards, await NamesAsync(page));
        await PiuGameLoginFlow.DismissAnnouncementsAsync(page);
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [role=menuitem]:has-text('Save as preset')");
        await Expect(page.Locator("#rz-save input")).ToHaveValueAsync("S19–S21");
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "PRESET-002")]
    [Trait("Verifies", "PRESET-006")]
    [Trait("Verifies", "PRESET-012")]
    public async Task APresetIsSavedSharedAndOpened(int width, int height)
    {
        var page = await OpenAsync(width, height, "/ChartRandomizer#b=4~~level%20between%20S19-S21", isSignedIn: true);
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [role=menuitem]:has-text('Save as preset')");
        await Expect(page.Locator("#rz-save input")).ToBeFocusedAsync();
        await page.Keyboard.TypeAsync("Friday Pool");
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.Locator(".piu-toast")).ToContainTextAsync("Saved as preset: Friday Pool");
        await Expect(page.Locator(".piu-toast")).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });

        await DealsAsync(page, ".rz-draw button");
        var lies = await NamesAsync(page);
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [role=menuitem]:has-text('Presets')");
        await PressAsync(page, "#rz-presets [data-copy]");
        await Expect(page.Locator("#rz-presets [data-copy]")).ToHaveAttributeAsync("data-done", "yes");
        var link = (await page.Locator("#rz-presets [data-copy]").GetAttributeAsync("data-copy"))!;
        var friend = await OpenAsync(390, 844, new Uri(link).PathAndQuery, ready: ".rz-shared .rz-said");
        await Expect(friend.Locator("h1")).ToHaveTextAsync("Friday Pool");

        await page.GoBackAsync();
        await Expect(page.Locator("#rz-presets")).ToBeHiddenAsync();
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [role=menuitem]:has-text('Presets')");
        await DealsAsync(page, "#rz-presets .title");
        await Expect(page.Locator("#rz-presets")).ToBeHiddenAsync();
        await Expect(page.Locator(Cards)).ToHaveCountAsync(4);
        await DealsAsync(page, ".rz-go > button");
        Assert.Equal(lies, await NamesAsync(page));
    }

    private async Task<IPage> OpenAsync(int width, int height, string address, bool isSignedIn = false, string language = "en-US", string ready = "html[data-rz] .rz-line [data-card]")
    {
        var isTouched = width < 1000;
        var browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = fixture.BaseUrl, HasTouch = isTouched, IsMobile = isTouched, ViewportSize = new ViewportSize { Width = width, Height = height }
        });
        _open.Add(browser);
        await browser.AddCookiesAsync([new Cookie { Name = ShellModelFactory.MixCookieName, Value = nameof(MixEnum.Phoenix2), Url = fixture.BaseUrl }, new Cookie { Name = ".AspNetCore.Culture", Value = $"c={language}|uic={language}", Url = fixture.BaseUrl }]);
        browser.SetDefaultTimeout(60_000);
        var page = await browser.NewPageAsync();
        if (isSignedIn)
        {
            await page.GotoAsync("/Login");
            await page.EvaluateAsync(
                "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
                _player.ToString());
        }

        await page.GotoAsync(address);
        await Expect(page.Locator(ready).First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        return page;
    }

    private static async Task PressAsync(IPage page, string what)
    {
        await page.WaitForTimeoutAsync(ALookAtIt);
        var there = page.Locator(what).Locator("visible=true").First;
        if (page.ViewportSize!.Width < 1000) await there.TapAsync();
        else await there.ClickAsync();
    }

    private static async Task DealsAsync(IPage page, string press)
    {
        var first = await page.Locator(Cards).First.GetAttributeAsync("data-card");
        await PressAsync(page, press);
        await Expect(page.Locator(Cards).First).Not.ToHaveAttributeAsync("data-card", first!);
    }

    private static async Task StartAsync(IPage page, params string[] words)
    {
        await PressAsync(page, ".rz-head .piu-actions [popovertarget]");
        await PressAsync(page, ".piu-menu:popover-open [role=menuitem]:has-text('Start a match')");
        await Expect(page.Locator("#rz-start input").First).ToBeFocusedAsync();
        for (var i = 0; i < words.Length; i++) await page.Locator("#rz-start input").Nth(i).FillAsync(words[i]);
        await page.Keyboard.PressAsync("Enter");
        await Expect(page.Locator(Field).First).ToBeVisibleAsync();
        await Expect(page).ToHaveURLAsync(new Regex(@"\?on=match"));
    }

    private static async Task StandsAsync(IPage page, int inPlay, int isProtected, int isOut)
    {
        await Expect(page.Locator(Field)).ToHaveCountAsync(inPlay);
        await Expect(page.Locator($"{Field}[data-fate=protected]")).ToHaveCountAsync(isProtected);
        await Expect(page.Locator(".rz-out li")).ToHaveCountAsync(isOut);
    }

    private static async Task<string[]> NamesAsync(IPage page) =>
        await page.EvaluateAsync<string[]>($"[...document.querySelectorAll('{Cards}')].map(card => card.querySelector('.called, .name').textContent.trim())");
}
