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
