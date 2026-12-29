using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ComponentsTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public ComponentsTests(E2EAppFixture fixture)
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

    [Fact]
    [Trait("Verifies", "STORY-003")]
    [Trait("Verifies", "STORY-004")]
    [Trait("Verifies", "NAV-001")]
    public async Task TheOwnerOpensItWithADocumentOfItsOwn()
    {
        await SignInAs(await _fixture.Seed.SeedOwnerAsync());

        var response = await _page.GotoAsync("/Components/Icon");

        var html = await response!.TextAsync();
        Assert.Equal(200, response.Status);
        Assert.Contains("<title>Icon · PIU Scores components</title>", html);
        Assert.All(new[] { "MudBlazor", "site.css", "data-panel=\"bar\"", "data-panel=\"slots\"" }, part => Assert.DoesNotContain(part, html));
        var favorite = _page.Locator(".live:not([aria-busy]) [aria-label=Favorite]");
        await favorite.ClickAsync(new LocatorClickOptions { Timeout = 60_000 });
        await Expect(favorite).ToHaveAttributeAsync("aria-pressed", "true");
    }

    [Fact]
    public async Task NoOtherPageNamesItsFiles()
    {
        var html = await (await _page.GotoAsync("/About"))!.TextAsync();

        Assert.Contains("\"./js/page-dock.js\"", html);
        Assert.DoesNotContain("\"./_content/ScoreTracker.", html);
        Assert.DoesNotContain("ScoreTracker.Storybook", html);
    }

    private async Task SignInAs(Guid userId)
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            userId.ToString());
    }
}
