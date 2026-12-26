using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class MenuPanelTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly LocatorAssertionsToBeVisibleOptions OnceConnected = new() { Timeout = 60_000 };

    private static readonly string[] OnlyOfThePanel =
        { "shell-panel", "shell-recents", "shell-tally", "src=\"js/site-search", "_content/ScoreTracker.Components", "data-panel", "/Search/", "piu-" };

    private static readonly string[] OnlyOfTodaysShell =
        { "class=\"shell-appbar", "class=\"bottom-nav", "data-more-sheet", "data-search-sheet", "src=\"js/nav." };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 22, "Double");
        await fixture.Seed.SeedToggleAsync("MenuPanel", "SemiDark");
        _browser = await fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInAsync(Guid userId)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            userId.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhileItIsHiddenAnotherPlayersPageHasNothingOfIt(bool isSignedIn)
    {
        if (isSignedIn) await SignInAsync(await fixture.Seed.SeedUserAsync("PLAYERONE"));

        foreach (var address in new[] { "/TierLists", "/About", "/nothing-here" })
        {
            var html = await (await _page.APIRequest.GetAsync($"{fixture.BaseUrl}{address}")).TextAsync();

            Assert.All(OnlyOfTodaysShell, piece => Assert.Contains(piece, html));
            Assert.All(OnlyOfThePanel, piece => Assert.DoesNotContain(piece, html));
        }
    }

    [Fact]
    [Trait("Verifies", "PAGE-001")]
    [Trait("Verifies", "NAV-001")]
    public async Task TheOwnersFirstResponseHasTheBarAndTheWholeMenu()
    {
        await SignInAsync(await fixture.Seed.SeedOwnerAsync());

        var html = await (await _page.APIRequest.GetAsync($"{fixture.BaseUrl}/About")).TextAsync();

        Assert.All(new[] { "data-panel=\"menu\"", "data-entry=\"rivals\"", "data-panel=\"sheet\"", "data-panel=\"slots\"" },
            piece => Assert.Contains(piece, html));
        Assert.All(OnlyOfTodaysShell, piece => Assert.DoesNotContain(piece, html));
        var scripts = new[] { "src=\"js/shell-panel.", "src=\"_content/ScoreTracker.Components/overlays.", "src=\"_framework/blazor.web", "src=\"js/reconnect." }
            .Select(script => html.IndexOf(script, StringComparison.Ordinal)).ToArray();
        Assert.Equal(scripts.Order(), scripts);
    }

    [Fact]
    [Trait("Verifies", "CURMIX-003")]
    [Trait("Verifies", "NAV-016")]
    public async Task TheOwnerSearchesSwitchesTheMixAndStaysOnThePage()
    {
        var failed = new List<string>();
        _page.PageError += (_, error) => failed.Add(error);
        await SignInAsync(await fixture.Seed.SeedOwnerAsync());
        await _page.GotoAsync("/Mix/Set?mix=Phoenix&redirectUrl=/Charts");
        await Expect(_page.Locator(".srp-card", new PageLocatorOptions { HasText = "Conflict" }).First).ToBeVisibleAsync(OnceConnected);

        await _page.Keyboard.PressAsync("Control+K");
        await _page.Keyboard.TypeAsync("conflict");
        await Expect(_page.Locator("[role=option][aria-selected=true]")).ToContainTextAsync("Conflict");
        await _page.Locator("[data-panel=bar] [data-panel=box] input").FillAsync("p2");
        await _page.Locator("[role=option]", new PageLocatorOptions { HasText = "Phoenix 2" }).ClickAsync();

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Charts");
        await Expect(_page.Locator("[data-panel=mix]")).ToHaveAccessibleNameAsync("Mix: Phoenix 2");
        await Expect(_page.Locator(".srp-card", new PageLocatorOptions { HasText = "Gargoyle" }).First).ToBeVisibleAsync(OnceConnected);

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Export CSV" }).ClickAsync();
        var file = await _page.RunAndWaitForDownloadAsync(() => _page.GetByText("Download CSV").ClickAsync());
        Assert.Equal("charts_phoenix-2.csv", file.SuggestedFilename);
        await Expect(_page.Locator("[data-leaving]")).ToHaveCountAsync(0);

        await _page.EvaluateAsync("shell.setDockState(false, true)");
        await Expect(_page.Locator("[data-panel=bar]")).ToBeHiddenAsync();
        Assert.Empty(failed);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-027")]
    [Trait("Verifies", "SEARCH-028")]
    public async Task ASearchTheOwnerLeavesIsOnTheAdminHome()
    {
        await SignInAsync(await fixture.Seed.SeedOwnerAsync());
        await _page.GotoAsync("/About");
        await _page.Keyboard.PressAsync("Control+K");
        await _page.Keyboard.TypeAsync("how do i pass zzqqxx?");
        await Expect(_page.Locator("[data-panel=bar] [data-panel=nothing]")).ToBeVisibleAsync();
        await _page.Keyboard.PressAsync("Escape");

        var counted = Array.Empty<string>();
        for (var wait = 0; wait < 100 && counted.Length == 0; wait++)
        {
            await Task.Delay(100);
            await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
            counted = await database.Database.SqlQuery<string>(
                $"SELECT CONCAT(Ended, ' ', IsQuestion, ' ', IsPhone, ' ', Count) AS [Value] FROM scores.SearchTally").ToArrayAsync();
        }

        Assert.Equal(["LeftWithNothing 1 0 1"], counted);
        await _page.GotoAsync("/Admin");
        await Expect(_page.Locator("[data-testid=search-counts] tbody tr").Last)
            .ToHaveTextAsync(new Regex(@"Desktops\s*1\s*1\s*1", RegexOptions.None, TimeSpan.FromSeconds(1)), new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "RECENT-004")]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "SIGNIN-011")]
    public async Task TheOwnersPagesAndTheFolderThePageOpensAreKeptUntilTheySignOut()
    {
        const string lists = "JSON.stringify(Object.entries(localStorage).filter(([key]) => key.startsWith('recent-pages')))";
        var owner = await fixture.Seed.SeedOwnerAsync();
        await SignInAsync(owner);
        await _page.GotoAsync("/Mix/Set?mix=Phoenix2&redirectUrl=/Titles");
        await _page.GotoAsync("/TierLists");
        await Expect(_page).ToHaveURLAsync(new Regex(@"/TierLists/Double/18\?", RegexOptions.None, TimeSpan.FromSeconds(1)), new PageAssertionsToHaveURLOptions { Timeout = 60_000 });

        await _page.GotoAsync("/Account");
        Assert.Equal($$"""[["recent-pages:{{owner}}","{\"pages\":[\"account\",\"titles\"],\"folders\":[\"d18\"]}"]]""", await _page.EvaluateAsync<string>(lists));
        await _page.Locator("main a[href='/Logout']").ClickAsync();

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Login");
        Assert.Equal("[]", await _page.EvaluateAsync<string>(lists));
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhileItIsHiddenNothingIsKeptForAnotherPlayerAndSigningOutIsAsItWas()
    {
        await SignInAsync(await fixture.Seed.SeedUserAsync("PLAYERONE"));

        await _page.GotoAsync("/Titles");
        Assert.False(await _page.EvaluateAsync<bool>("Object.keys(localStorage).some(key => key.startsWith('recent-pages')) || 'recentPages' in window"));

        var signedOut = await _page.APIRequest.GetAsync($"{fixture.BaseUrl}/Logout", new APIRequestContextOptions { MaxRedirects = 0 });
        Assert.Equal((302, "/Login", ""), (signedOut.Status, signedOut.Headers["location"], await signedOut.TextAsync()));
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "NAV-029")]
    public async Task OnAPhoneBackClosesTheSheetAndThePageIsNotLoadedAgain()
    {
        const string sheet = "[data-panel=sheet]";
        await _page.SetViewportSizeAsync(390, 844);
        await SignInAsync(await fixture.Seed.SeedOwnerAsync());
        await _page.GotoAsync("/Titles");
        await _page.GotoAsync("/Mix/Set?mix=Phoenix&redirectUrl=/Charts");
        await Expect(_page.Locator(".srp-card", new PageLocatorOptions { HasText = "Conflict" }).First).ToBeVisibleAsync(OnceConnected);
        await _page.EvaluateAsync("window.isTheSamePage = true");

        await _page.Locator("[data-panel=open]").ClickAsync();
        await Expect(_page.Locator($"{sheet} input")).ToBeFocusedAsync();
        await _page.Keyboard.TypeAsync("conflict");
        await Expect(_page.Locator($"{sheet} [role=option][aria-selected=true]")).ToContainTextAsync("Conflict");
        await _page.EvaluateAsync("history.back()");
        await Expect(_page.Locator(sheet)).ToBeHiddenAsync();
        await _page.WaitForTimeoutAsync(500);

        Assert.True(await _page.EvaluateAsync<bool>("window.isTheSamePage"));
        Assert.EndsWith("/Charts", _page.Url);
        await _page.EvaluateAsync("history.back()");
        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Titles");
    }

    [Theory]
    [InlineData(1280, "[data-panel=menu]", "[data-panel=bar]", "[data-panel=panel]")]
    [InlineData(390, "[data-panel=open]", "[data-panel=sheet]", "[data-panel=sheet]")]
    [Trait("Verifies", "NAV-025")]
    public async Task AnAnnouncementThatOpensByItselfClosesThePanel(int width, string menu, string box, string panel)
    {
        var owner = await fixture.Seed.SeedOwnerAsync();
        await fixture.Seed.ForgetSeenAnnouncementsAsync(owner);
        await SignInAsync(owner);
        await _page.SetViewportSizeAsync(width, 800);
        var connects = new TaskCompletionSource();
        await _page.RouteAsync("**/_blazor/negotiate**", async route =>
        {
            await connects.Task;
            await route.ContinueAsync();
        });
        await _page.GotoAsync("/About");
        await _page.Locator(menu).ClickAsync();
        await _page.Keyboard.TypeAsync("gar");
        await Expect(_page.Locator($"{box} [data-panel=box] input")).ToHaveValueAsync("gar");

        connects.SetResult();

        await Expect(_page.GetByText("Community tools can now use your scores")).ToBeVisibleAsync(OnceConnected);
        await Expect(_page.Locator(panel)).ToBeHiddenAsync();
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Got it" }).ClickAsync();
        await Expect(_page.GetByText("Community tools can now use your scores")).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task YourOwnPageIsFoundAfterSigningIn()
    {
        var player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        await SignInAsync(player);

        await _page.GotoAsync("/Player/Me/Sessions");

        await Expect(_page).ToHaveURLAsync($"{fixture.BaseUrl}/Player/{player}/Sessions");
    }
}
