using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class MenuPanelTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private static readonly LocatorAssertionsToBeVisibleOptions OnceConnected = new() { Timeout = 60_000 };

    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 22, "Double");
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
}
