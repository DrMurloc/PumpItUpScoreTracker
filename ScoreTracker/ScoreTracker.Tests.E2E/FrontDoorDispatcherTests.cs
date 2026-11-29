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
    [Trait("Verifies", "WELCOME-002")]
    public async Task AnonymousRootServesTheCircuitFreeFrontDoor()
    {
        await _page.GotoAsync("/");
        await Expect(_page).ToHaveURLAsync($"{_fixture.BaseUrl}/Welcome");
        await Expect(_page.Locator("body.front-door"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "Sign in" }))
            .ToBeVisibleAsync();
        await Expect(_page.Locator("script[src*='blazor.server.js']")).ToHaveCountAsync(0);
        await Expect(_page.Locator("#blazor-error-ui")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-001")]
    public async Task AnonymousLoginRouteAlsoServesTheFrontDoor()
    {
        await _page.GotoAsync("/Login");
        await Expect(_page.Locator("body.front-door"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "SEO-011")]
    public async Task BothFrontDoorRoutesCanonicalizeToWelcome()
    {
        foreach (var route in new[] { "/Welcome", "/Login" })
        {
            await _page.GotoAsync(route);
            await Expect(_page.Locator("link[rel='canonical']"))
                .ToHaveAttributeAsync("href", "https://piuscores.arroweclip.se/Welcome",
                    new LocatorAssertionsToHaveAttributeOptions { Timeout = 60_000 });
        }
    }

    [Fact]
    [Trait("Verifies", "WELCOME-001")]
    [Trait("Verifies", "HOME-001")]
    public async Task SignedInRootServesTheHomeDashboard()
    {
        await SignInAsync();
        await _page.GotoAsync("/");
        await Expect(_page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Create" }))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("body.front-door")).ToHaveCountAsync(0);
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
