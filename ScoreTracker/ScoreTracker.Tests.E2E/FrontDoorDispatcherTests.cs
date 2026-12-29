using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class FrontDoorDispatcherTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _user;

    public FrontDoorDispatcherTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _user = await _fixture.Seed.SeedUserAsync("Router");
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    private async Task SignInAsync()
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _user.ToString());
    }

    [Fact]
    [Trait("Verifies", "WELCOME-001")]
    public async Task SignedInLoginRouteRedirectsHome()
    {
        await SignInAsync();
        await _page.GotoAsync("/Login");
        await Expect(_page).ToHaveURLAsync($"{_fixture.BaseUrl}/",
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
    }
}
