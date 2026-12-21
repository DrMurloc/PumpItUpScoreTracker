using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class FeatureToggleTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public FeatureToggleTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInAs(Guid userId)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            userId.ToString());
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    [Trait("Verifies", "TOGGLE-005")]
    public async Task TheOwnersFlipSurvivesAReload()
    {
        await SignInAs(await _fixture.Seed.SeedOwnerAsync());
        await _page.GotoAsync("/Admin/Toggles");

        var dark = _page.Locator("[data-testid=toggle-Seasons-Dark]");
        await Expect(dark).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("[data-testid=toggle-Seasons-since]")).ToHaveTextAsync("Never flipped");
        await dark.ClickAsync();
        await Expect(dark).ToHaveClassAsync(new System.Text.RegularExpressions.Regex("mud-button-filled"));

        await _page.ReloadAsync();

        await Expect(_page.Locator("[data-testid=toggle-Seasons-Dark]")).ToHaveClassAsync(
            new System.Text.RegularExpressions.Regex("mud-button-filled"),
            new LocatorAssertionsToHaveClassOptions { Timeout = 60_000 });
        await Expect(_page.Locator("[data-testid=toggle-Seasons-since]")).Not.ToHaveTextAsync("Never flipped");
    }

    [Fact]
    [Trait("Verifies", "NAV-017")]
    public async Task APlayerIsSentAwayFromTheToggles()
    {
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await SignInAs(await _fixture.Seed.SeedUserAsync("PLAYERONE"));

        await _page.GotoAsync("/Admin/Toggles");

        await Expect(_page).ToHaveURLAsync($"{_fixture.BaseUrl}/", new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
        await Expect(_page.Locator("[data-testid=toggles-table]")).ToHaveCountAsync(0);
    }
}
