using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class TournamentPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int ALookAtIt = 700;
    private const string Match = ".rz-one .rz-open";
    private const string Large = ".rz-one[data-large]";
    private const string Field = ".rz-match .rz-field > li";
    private const string Cards = ".rz-line > [data-card]";
    private const string Undo = ".piu-toast button:has-text('Undo')";
    private const string ThePage = "html[data-rz] .rz-tour :is(.rz-on, .rz-none)";

    private readonly List<Guid> _charts = [];
    private readonly List<IBrowserContext> _open = [];
    private Guid _assistant;
    private Guid _tournament;

    private string Page => $"/Tournament/{_tournament}";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        foreach (var song in new[] { "Alba", "Brisa", "Cielo", "Duna", "Estrella", "Fuego", "Gota" })
        foreach (var level in new[] { 18, 20 })
            _charts.Add(await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level}", level, "Single"));
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.Randomizer), nameof(FeatureState.Live));
        _assistant = await fixture.Seed.SeedUserAsync("PlayerTwo");
        _tournament = await fixture.Seed.SeedTournamentAsync("Bumble Bee Brawl");
        await fixture.Seed.SeedStaffAsync(_tournament, _assistant, TournamentRole.Assistant);
        await fixture.Seed.SeedRoundAsync(_tournament, "Pools", 20, 5);
    }

    public async Task DisposeAsync()
    {
        foreach (var browser in _open) await browser.DisposeAsync();
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(750, 740)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-012")]
    [Trait("Verifies", "TDRAW-017")]
    [Trait("Verifies", "TDRAW-021")]
    [Trait("Verifies", "TDRAW-022")]
    [Trait("Verifies", "TDRAW-025")]
    [Trait("Verifies", "TDRAW-027")]
    [Trait("Verifies", "NAV-016")]
    public async Task AMatchFromItsDrawToItsEndWhileSomebodyWatchesAndBackAtEveryStep(int width, int height)
    {
        var (staff, crowd) = (await OpenAsync(width, height, isStaff: true), await OpenAsync(390, 844));
        await Expect(crowd.Locator(".rz-none")).ToHaveTextAsync("No matches yet");
        await Expect(crowd.Locator("button:has-text('New match')")).ToHaveCountAsync(0);

        await PressAsync(staff, "button:has-text('New match')");
        await staff.Locator("#rz-new input").FillAsync("Pool A");
        await PressAsync(staff, "#rz-new button.title:has-text('Pools')");
        await Expect(staff.Locator($"{Large} .rz-name")).ToHaveTextAsync("Pools #1");
        await Expect(staff.Locator($"{Large} .rz-field > li")).ToHaveCountAsync(5);
        await Expect(staff.Locator(".piu-toast")).ToContainTextAsync("Pools #1 is ready");
        await Expect(staff).ToHaveURLAsync(new Regex($"{Page}/Match/[0-9a-f-]+$"));
        Assert.True(await staff.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
        await Expect(crowd.Locator(".rz-one .rz-whom")).ToHaveTextAsync("Pool A");
        await Expect(crowd.Locator(".rz-small > li")).ToHaveCountAsync(5);

        await PressAsync(staff, "button:has-text('Protect and veto')");
        await Expect(staff.Locator(".sh-slots")).ToBeHiddenAsync();
        await PressAsync(staff, ".rz-modes label:has-text('Veto')");
        await PressAsync(staff, $"{Field} >> nth=2 >> button");
        await Expect(crowd.Locator(".rz-small > li >> nth=2")).ToHaveAttributeAsync("data-fate", "vetoed");
        await Expect(crowd.Locator(".rz-one[data-news] .rz-last")).ToContainTextAsync("Vetoed");

        await staff.ReloadAsync();
        await Expect(staff.Locator($"{Field} >> nth=2")).ToHaveAttributeAsync("data-fate", "vetoed", new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });
        await Expect(staff).ToHaveURLAsync(new Regex(@"\?on=match$"));
        await PressAsync(staff, ".rz-now .which button");
        await Expect(staff.Locator($"{Large} .rz-field > li >> nth=2")).ToHaveAttributeAsync("data-fate", "vetoed");
        await Expect(staff).ToHaveURLAsync(new Regex("/Match/[0-9a-f-]+$"));

        await PressAsync(staff, ":is(.rz-bar, .rz-acts) [aria-label=More]");
        await PressAsync(staff, "[role=menuitem]:has-text('Edit this match')");
        await Expect(staff.Locator("#rz-edit")).ToBeVisibleAsync();
        await staff.GoBackAsync();
        await Expect(staff.Locator("#rz-edit")).ToBeHiddenAsync();
        await Expect(staff.Locator(Large)).ToHaveCountAsync(1);
        await staff.GoBackAsync();
        await Expect(staff.Locator(Large)).ToHaveCountAsync(0);
        await Expect(staff.Locator(Match)).ToHaveCountAsync(1);
        await Expect(staff).ToHaveURLAsync(new Regex($"{Page}$"));

        await PressAsync(crowd, Match);
        await Expect(crowd.Locator(Large)).ToHaveCountAsync(1);
        await PressAsync(staff, Match);
        await PressAsync(staff, "button:has-text('End match')");
        await Expect(staff.Locator(".rz-none")).ToHaveTextAsync("No active matches");
        await Expect(staff.Locator(".piu-toast").Last).ToContainTextAsync("Pools #1 is done");
        await Expect(crowd.Locator($"{Large} .rz-last .piu-icon")).ToHaveCountAsync(1);
        await PressAsync(staff, Undo);
        await Expect(crowd.Locator($"{Large} .rz-last .piu-icon")).ToHaveCountAsync(0);
        await Expect(staff.Locator(Match)).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-029")]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-022")]
    public async Task TwoQuickPressesOverASlowLineMakeNoMatchAndOpenNoWindowTooMany(int width, int height)
    {
        await using var line = new Relay(new Uri(fixture.BaseUrl)) { EachWay = TimeSpan.FromMilliseconds(100) };
        var page = await OpenAsync(width, height, isStaff: true, site: line.Address);

        await PressTwiceAsync(page, "button:has-text('New match')");
        await Expect(page.Locator("#rz-new")).ToBeVisibleAsync();
        await Expect(page.Locator(Match)).ToHaveCountAsync(0);

        await PressTwiceAsync(page, "#rz-new button.title:has-text('Pools')");
        await Expect(page.Locator(Large)).ToHaveCountAsync(1);
        await Expect(page.Locator(Match)).ToHaveCountAsync(1);
        await Expect(page.Locator("dialog[open], .rz-match")).ToHaveCountAsync(0);

        await PressTwiceAsync(page, "button:has-text('End match')");
        await Expect(page.Locator(".rz-none")).ToHaveTextAsync("No active matches");
        await Expect(page.Locator(".piu-toast")).ToHaveCountAsync(1);
        await Expect(page.Locator($"dialog[open], .rz-match, {Match}")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-027")]
    [Trait("Verifies", "TDRAW-026")]
    public async Task APhoneThatLostItsLineFindsTheMatchAsItIsNowAndItsArrowStillWorks()
    {
        await using var line = new Relay(new Uri(fixture.BaseUrl));
        var laptop = await OpenAsync(1280, 820, isStaff: true);
        await PressAsync(laptop, "button:has-text('New match')");
        await PressAsync(laptop, "#rz-new button.title:has-text('Pools')");
        await PressAsync(laptop, "button:has-text('Protect and veto')");
        await Expect(laptop).ToHaveURLAsync(new Regex(@"\?on=match$"));
        var phone = await OpenAsync(390, 844, isStaff: true, site: line.Address, at: new Uri(laptop.Url).PathAndQuery, ready: Field);
        await PressAsync(phone, $"{Field} >> nth=0 >> button");
        await Expect(laptop.Locator($"{Field} >> nth=0")).ToHaveAttributeAsync("data-fate", "protected");

        await phone.LoseTheLineAsync(line);
        await PressAsync(laptop, $"{Field} >> nth=3 >> button");
        await Expect(laptop.Locator($"{Field} >> nth=3")).ToHaveAttributeAsync("data-fate", "protected");
        await phone.GetTheLineBackAsync();
        await Expect(phone.Locator($"{Field} >> nth=3")).ToHaveAttributeAsync("data-fate", "protected");
        await PressAsync(phone, ".rz-modes > .piu-iconbtn");
        await Expect(laptop.Locator($"{Field}[data-fate]")).ToHaveCountAsync(1);

        await phone.LoseTheLineAsync(line);
        await PressAsync(laptop, ".rz-now .which button");
        await PressAsync(laptop, "button:has-text('End match')");
        await Expect(laptop.Locator(".rz-none")).ToBeVisibleAsync();
        await phone.GetTheLineBackAsync();
        await Expect(phone.Locator(".rz-bar button:has-text('Restore')")).ToBeVisibleAsync();
        await Expect(phone).ToHaveURLAsync(new Regex("/Match/[0-9a-f-]+$"));
        await Expect(phone.Locator(".sh-slots")).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "TDRAW-021")]
    public async Task WhoeverGoesBackToAllTheMatchesFindsThemWhereTheyWere()
    {
        foreach (var match in Enumerable.Range(1, 9))
            await fixture.Seed.SeedMatchAsync(_tournament, $"Pools #{match}", _charts.Take(5), DateTimeOffset.UtcNow.AddMinutes(-match));
        var page = await OpenAsync(390, 844, isStaff: true);
        await page.EvaluateAsync("scrollTo(0, 300)");
        await PressAsync(page, "button:has-text('New match')");
        var place = await page.EvaluateAsync<int>("Math.round(scrollY)");
        Assert.InRange(place, 100, 2000);
        await PressAsync(page, "#rz-new button.title:has-text('Pools')");
        await Expect(page.Locator(Large)).ToHaveCountAsync(1);
        await page.WaitForFunctionAsync("scrollY === 0");

        await PressAsync(page, "button:has-text('Protect and veto')");
        await PressAsync(page, ".rz-modes label:has-text('Veto')");
        await PressAsync(page, ".rz-now .which button");
        await PressAsync(page, $"{Large} .rz-open");

        await Expect(page.Locator(Match)).ToHaveCountAsync(10);
        await page.WaitForFunctionAsync("place => Math.round(scrollY) === place", place);
    }

    [Fact]
    [Trait("Verifies", "TDRAW-024")]
    [Trait("Verifies", "TDRAW-011")]
    public async Task ADrawIsChangedWhereEverybodySeesItAndUndoBringsTheCardsBack()
    {
        var (staff, crowd) = (await OpenAsync(390, 844, isStaff: true), await OpenAsync(390, 844));
        await PressAsync(staff, "button:has-text('New match')");
        await PressAsync(staff, "#rz-new button.title:has-text('Set it up on the page')");
        await Expect(staff.Locator(".rz-line > [data-down]")).ToHaveCountAsync(3);
        await PressAsync(staff, ".rz-draw button");
        await Expect(staff.Locator(Cards)).ToHaveCountAsync(3);
        await Expect(staff).ToHaveURLAsync(new Regex(@"/Match/[0-9a-f-]+\?on=draw$"));
        await Expect(crowd.Locator(".rz-one .rz-name")).ToHaveTextAsync("Match #1");
        await staff.GoBackAsync();
        await Expect(staff.Locator(".piu-toast").Last).ToContainTextAsync("Match #1 is ready");
        await Expect(staff).ToHaveURLAsync(new Regex($"{Page}$"));

        await PressAsync(staff, Match);
        await PressAsync(staff, ".rz-bar [aria-label=More]");
        await PressAsync(staff, "[role=menuitem]:has-text('Change the draw')");
        var before = await CardsAsync(staff);
        await PressAsync(staff, ".rz-draw button");
        await Expect(staff.Locator($".rz-line > [data-card='{before[0]}']")).ToHaveCountAsync(0);
        await PressAsync(staff, ".rz-back");
        await PressAsync(staff, Undo);
        await Expect(staff.Locator($"{Large} [data-in-play='{before[0]}']")).ToHaveCountAsync(1);
        await staff.ReloadAsync();
        await Expect(staff.Locator($"{Large} [data-in-play='{before[2]}']")).ToHaveCountAsync(1, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "PAGE-012")]
    [Trait("Verifies", "TDRAW-017")]
    [Trait("Verifies", "SPECTATE-011")]
    public async Task TheOldAddressesLeadThereAndWithoutTheToggleTheyOpenTodaysPages()
    {
        var staff = await OpenAsync(1280, 820, isStaff: true);
        await PressAsync(staff, "button:has-text('New match')");
        await PressAsync(staff, "#rz-new button.title:has-text('Pools')");
        await Expect(staff).ToHaveURLAsync(new Regex("/Match/[0-9a-f-]+$"));
        var match = new Uri(staff.Url).AbsolutePath;

        var guest = await OpenAsync(390, 844);
        await guest.GotoAsync("/About");
        await guest.GotoAsync($"/Randomizer/Live/{match.Split('/')[^1]}");
        await Expect(guest.Locator($"{Large} .rz-name")).ToHaveTextAsync("Pools #1");
        await Expect(guest).ToHaveURLAsync(new Regex($"{match}$"));
        await guest.GoBackAsync();
        await Expect(guest).ToHaveURLAsync(new Regex("/About$"));
        await guest.GotoAsync($"/ChartRandomizer?tournament={_tournament}");
        await Expect(guest.Locator(Match)).ToHaveCountAsync(1);
        Assert.Equal(404, (await guest.GotoAsync($"/Tournament/{Guid.NewGuid()}"))!.Status);
        Assert.Equal(200, (await guest.GotoAsync($"{Page}/Match/{Guid.NewGuid()}"))!.Status);
        await Expect(guest).ToHaveURLAsync(new Regex($"{Page}$"));

        await fixture.Seed.TurnToggleAsync(nameof(FeatureToggle.Randomizer), nameof(FeatureState.Dark));
        foreach (var hidden in new[] { Page, match }) Assert.Equal(404, (await guest.GotoAsync(hidden))!.Status);
        await guest.GotoAsync($"/Randomizer/Live/{match.Split('/')[^1]}");
        await Expect(guest.Locator(".rand-grid > *")).ToHaveCountAsync(5);
        await staff.GotoAsync($"/ChartRandomizer?tournament={_tournament}");
        await Expect(staff.Locator(".rand-countline")).ToBeVisibleAsync();
        await Expect(staff.Locator(".rand-grid")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(750, 740)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "TOURN-002")]
    [Trait("Verifies", "TOURN-010")]
    [Trait("Verifies", "TOURN-011")]
    [Trait("Verifies", "TDRAW-030")]
    [Trait("Verifies", "TDRAW-031")]
    public async Task ATournamentIsSetUpTheEveningBeforeAndBackLeadsOutOfEveryStep(int width, int height)
    {
        _assistant = await fixture.Seed.SeedUserAsync("PlayerSix");
        var page = await OpenAsync(width, height, isStaff: true, at: "/ChartRandomizer", ready: Cards);
        await PressAsync(page, ".rz-head [aria-label=More]");
        await PressAsync(page, "[role=menuitem]:has-text('Tournaments')");
        await page.Locator("#rz-runs input").FillAsync("Saturday Bracket");
        await PressAsync(page, "#rz-runs button:has-text('Create')");
        await Expect(page.Locator("html[data-rz] .rz-first")).ToBeVisibleAsync();
        await Expect(page.Locator("h1")).ToHaveTextAsync("Saturday Bracket");
        await Expect(page).ToHaveURLAsync(new Regex("/Tournament/[0-9a-f-]+$"));
        var home = page.Url;
        await PressAsync(page, ".rz-names button:has-text('Finals') >> nth=-1");
        await PressAsync(page, ".rz-names button:has-text('Pools')");
        await Expect(page.Locator(".rz-first .title")).ToHaveTextAsync(["Pools", "Finals"]);

        await PressAsync(page, "button:has-text('Set the draw')");
        await Expect(page).ToHaveURLAsync(new Regex(@"\?preset=Pools$"));
        await Expect(page.Locator(Cards)).ToHaveCountAsync(3);
        await Expect(page.Locator(".rz-more, .rz-line .dots")).ToHaveCountAsync(0);
        await page.Locator(".rz-filter textarea").FillAsync("level = S18");
        if (width < 1000) await page.Locator(".rz-filter textarea").PressAsync("Enter");
        await PressAsync(page, ".rz-head button:has-text('Save')");
        await Expect(page).ToHaveURLAsync(home);
        await Expect(page.Locator(".rz-first .rz-said")).ToHaveCountAsync(1);
        await Expect(page.Locator(".rz-first .rz-said > .one > b")).ToHaveTextAsync("3");

        await PressAsync(page, ".rz-first button.title:has-text('Pools')");
        await PressAsync(page, ".rz-number button >> nth=-1");
        await Expect(page.Locator(".rz-number input")).ToHaveValueAsync("4");
        await page.GoBackAsync();
        await Expect(page.Locator(".piu-toast")).ToContainTextAsync("Pools isn’t saved");
        await Expect(page.Locator(".rz-first .rz-said > .one > b")).ToHaveTextAsync("3");
        await PressAsync(page, ".piu-toast button:has-text('Save')");
        await Expect(page.Locator(".rz-first .rz-said > .one > b")).ToHaveTextAsync("4");

        await PressAsync(page, ".rz-first button.title:has-text('Pools')");
        await PressAsync(page, ".rz-head [aria-label=More]");
        await PressAsync(page, "[role=menuitem]:has-text('Rename')");
        await page.Locator("#rz-rename input").FillAsync("Pool stage & more");
        await PressAsync(page, "#rz-rename .foot button");
        await Expect(page).ToHaveURLAsync(new Regex(@"\?preset=Pool%20stage%20%26%20more$"));
        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(home);
        await Expect(page.Locator(".rz-first .title")).ToHaveTextAsync(["Finals", "Pool stage & more"]);

        await page.GotoAsync($"{home}?preset=Pool%20stage%20%26%20more");
        await Expect(page.Locator(Cards)).ToHaveCountAsync(4, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await PressAsync(page, ".rz-back");
        await PressAsync(page, "button:has-text('New match')");
        await page.Locator("#rz-new input").FillAsync("Pool A");
        await page.Locator("#rz-new input").PressAsync("Enter");
        await Expect(page.Locator("#rz-new")).ToBeVisibleAsync();
        await PressAsync(page, "#rz-new button.title:has-text('Finals')");
        await PressAsync(page, ".rz-head button:has-text('Save')");
        await Expect(page.Locator("#rz-new input")).ToHaveValueAsync("Pool A");
        await PressAsync(page, "#rz-new button.title:has-text('Finals')");
        await Expect(page.Locator($"{Large} .rz-whom")).ToHaveTextAsync("Pool A");
        await Expect(page.Locator(Match)).ToHaveCountAsync(1);

        await PressAsync(page, $"{Large} .rz-open");
        if (width < 700) await PressAsync(page, ".rz-menu [aria-label=More]");
        await PressAsync(page, "[commandfor=rz-rounds]:has-text('Presets')");
        await PressAsync(page, "#rz-rounds button.title:has-text('Finals')");
        await PressAsync(page, ".rz-head button:has-text('Save')");
        await Expect(page.Locator("#rz-rounds")).ToBeVisibleAsync();
        await page.GoBackAsync();
        await Expect(page.Locator("#rz-rounds")).ToBeHiddenAsync();
        await Expect(page).ToHaveURLAsync(home);

        await page.GotoAsync("/ChartRandomizer");
        await Expect(page.Locator(".rz-way")).ToContainTextAsync("Saturday Bracket");
        await PressAsync(page, ".rz-way");
        await Expect(page).ToHaveURLAsync(home);
        await Expect(page.Locator(Match)).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-029")]
    [Trait("Verifies", "TOURN-002")]
    [Trait("Verifies", "TOURN-005")]
    [Trait("Verifies", "TOURN-012")]
    public async Task TwoQuickPressesOverASlowLineMakeOneTournamentAndOneInvite(int width, int height)
    {
        await using var line = new Relay(new Uri(fixture.BaseUrl)) { EachWay = TimeSpan.FromMilliseconds(100) };
        _assistant = await fixture.Seed.SeedUserAsync("PlayerSix");
        var page = await OpenAsync(width, height, isStaff: true, site: line.Address, at: "/ChartRandomizer", ready: Cards);
        await PressAsync(page, ".rz-head [aria-label=More]");
        await PressAsync(page, "[role=menuitem]:has-text('Tournaments')");
        await page.Locator("#rz-runs input").FillAsync("Saturday Bracket");
        await PressTwiceAsync(page, "#rz-runs button:has-text('Create')");
        await Expect(page.Locator("html[data-rz] .rz-first")).ToBeVisibleAsync();

        await PressAsync(page, ".rz-menu [aria-label=More]");
        await PressAsync(page, "[role=menuitem]:has-text('Manage tournament')");
        await Expect(page.Locator(".rz-staff > li")).ToHaveCountAsync(1);
        await PressTwiceAsync(page, "button:has-text('Create invite')");
        await Expect(page.Locator("#rz-manage .piu-listrow")).ToHaveCountAsync(1);
        await Expect(page.Locator(".piu-toast")).ToContainTextAsync("Link copied");
        var link = await page.EvaluateAsync<string>("navigator.clipboard.readText()");
        Assert.EndsWith($"/Tournament/Join/{link.Split('/')[^1]}", link);
        Assert.Equal(link, await page.Locator("#rz-manage [data-copy]").GetAttributeAsync("data-copy"));
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));

        await page.GotoAsync("/ChartRandomizer");
        await PressAsync(page, ".rz-head [aria-label=More]");
        await PressAsync(page, "[role=menuitem]:has-text('Tournaments')");
        await Expect(page.Locator("#rz-runs .piu-listrow")).ToHaveCountAsync(1);
    }

    [Fact]
    [Trait("Verifies", "TOURN-006")]
    public async Task WhoeverFollowsAnInviteIsToldSoOnTheTournamentsPageAndFindsTheButtons()
    {
        var link = await fixture.Seed.SeedInviteAsync(_tournament, TournamentRole.Assistant, _assistant);
        _assistant = await fixture.Seed.SeedUserAsync("PlayerSix");

        var page = await OpenAsync(390, 844, isStaff: true, at: $"/Tournament/Join/{link}");

        await Expect(page).ToHaveURLAsync(new Regex($"{Page}$"));
        await Expect(page.Locator(".mud-snackbar")).ToContainTextAsync("You're in!");
        await Expect(page.Locator(".rz-bar button:has-text('New match')")).ToBeVisibleAsync();
        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/About$"));
    }

    private async Task<IPage> OpenAsync(int width, int height, bool isStaff = false, Uri? site = null, string? at = null, string ready = ThePage)
    {
        var isTouched = width < 1000;
        var address = (site ?? new Uri(fixture.BaseUrl)).ToString();
        var browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = address, HasTouch = isTouched, IsMobile = isTouched, ViewportSize = new ViewportSize { Width = width, Height = height }
        });
        _open.Add(browser);
        await browser.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await browser.AddCookiesAsync([new Cookie { Name = ShellModelFactory.MixCookieName, Value = nameof(MixEnum.Phoenix2), Url = address }]);
        browser.SetDefaultTimeout(60_000);
        var page = await browser.NewPageAsync();
        if (isStaff) await fixture.SignInAsync(page, _assistant);
        await page.GotoAsync(at ?? Page);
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

    private static async Task PressTwiceAsync(IPage page, string what)
    {
        await page.WaitForTimeoutAsync(ALookAtIt);
        var box = (await page.Locator(what).Locator("visible=true").First.BoundingBoxAsync())!;
        var (x, y) = (box.X + box.Width / 2, box.Y + box.Height / 2);
        for (var press = 0; press < 2; press++)
        {
            if (page.ViewportSize!.Width < 1000) await page.Touchscreen.TapAsync(x, y);
            else await page.Mouse.ClickAsync(x, y);
            if (press == 0) await page.WaitForTimeoutAsync(250);
        }

        await page.WaitForTimeoutAsync(ALookAtIt);
    }

    private static async Task<string[]> CardsAsync(IPage page)
    {
        await Expect(page.Locator(Cards)).ToHaveCountAsync(3);
        return await page.EvaluateAsync<string[]>($"[...document.querySelectorAll('{Cards}')].map(card => card.dataset.card)");
    }
}
