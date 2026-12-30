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
    private const string ThePage = "html[data-rz] .rz-tour :is(.rz-on, .rz-none)";

    private readonly List<IBrowserContext> _open = [];
    private Guid _assistant;
    private Guid _tournament;

    private string Page => $"/Tournament/{_tournament}";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        foreach (var song in new[] { "Alba", "Brisa", "Cielo", "Duna", "Estrella", "Fuego", "Gota" })
        foreach (var level in new[] { 18, 20 })
            await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level}", level, "Single");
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
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-029")]
    [Trait("Verifies", "TDRAW-004")]
    [Trait("Verifies", "TDRAW-022")]
    public async Task TwoQuickPressesOverASlowLineMakeNoMatchAndOpenNoWindowTooMany(int width, int height)
    {
        await using var line = new Relay(new Uri(fixture.BaseUrl)) { EachWay = TimeSpan.FromMilliseconds(100) };
        var page = await OpenAsync(width, height, site: line.Address);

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
    [Trait("Verifies", "TOURN-006")]
    public async Task WhoeverFollowsAnInviteIsToldSoOnTheTournamentsPageAndFindsTheButtons()
    {
        var link = await fixture.Seed.SeedInviteAsync(_tournament, TournamentRole.Assistant, _assistant);
        _assistant = await fixture.Seed.SeedUserAsync("PlayerSix");

        var page = await OpenAsync(390, 844, at: $"/Tournament/Join/{link}");

        await Expect(page).ToHaveURLAsync(new Regex($"{Page}$"));
        await Expect(page.Locator(".mud-snackbar")).ToContainTextAsync("You're in!");
        await Expect(page.Locator(".rz-bar button:has-text('New match')")).ToBeVisibleAsync();
        await page.GoBackAsync();
        await Expect(page).ToHaveURLAsync(new Regex("/About$"));
    }

    private async Task<IPage> OpenAsync(int width, int height, Uri? site = null, string? at = null)
    {
        var isTouched = width < 1000;
        var address = (site ?? new Uri(fixture.BaseUrl)).ToString();
        var browser = await fixture.NewBrowserContextAsync(new BrowserNewContextOptions
        {
            BaseURL = address, HasTouch = isTouched, IsMobile = isTouched, ViewportSize = new ViewportSize { Width = width, Height = height }
        });
        _open.Add(browser);
        await browser.AddCookiesAsync([new Cookie { Name = ShellModelFactory.MixCookieName, Value = nameof(MixEnum.Phoenix2), Url = address }]);
        browser.SetDefaultTimeout(60_000);
        var page = await browser.NewPageAsync();
        await fixture.SignInAsync(page, _assistant);
        await page.GotoAsync(at ?? Page);
        await Expect(page.Locator(ThePage).First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        return page;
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
}
