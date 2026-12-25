using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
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

    [Theory]
    [InlineData(360)]
    [InlineData(390)]
    [InlineData(961)]
    [Trait("Verifies", "WELCOME-007")]
    public async Task TheTierListCardsNamesWrapInsideTheScreen(int width)
    {
        foreach (var (song, order) in new[]
                 {
                     ("Halloween Party ~Multiverse~ - SHORT CUT -", 0),
                     ("Stardream -Eurobeat Remix- - SHORT CUT -", 1),
                     ("Hyperion - SHORT CUT -", 2)
                 })
            await _fixture.Seed.SeedTierListEntryAsync("Pass Count",
                await _fixture.Seed.SeedPhoenix2ChartAsync(song, 21, "Single"), "Hard", order, MixEnum.Phoenix2);

        await _page.SetViewportSizeAsync(width, 844);
        await _page.GotoAsync("/Welcome");

        await Expect(_page.Locator(".tier-name")).ToContainTextAsync("+ 1 more");
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
        Assert.True(await _page.Locator(".tier-name").EvaluateAsync<bool>("e => e.scrollWidth <= e.clientWidth"),
            "the names are cut off instead of wrapping");
    }

    [Theory]
    [InlineData(360)]
    [InlineData(390)]
    [InlineData(961)]
    [Trait("Verifies", "WELCOME-008")]
    public async Task TheWeeklyCardsNamesWrapInsideTheScreen(int width)
    {
        foreach (var song in new[] { "Phoenix Opening - SHORT CUT -", "Bbooooooooooooooooooooooooooooooooooooooooooooom" })
        {
            var chart = await _fixture.Seed.SeedPhoenix2ChartAsync(song, 21, "Single");
            await _fixture.Seed.SeedWeeklyChartAsync(chart, DateTimeOffset.UtcNow.AddDays(3), MixEnum.Phoenix2);
            await _fixture.Seed.SeedWeeklyEntryAsync(_user, chart, 951_200, mix: MixEnum.Phoenix2);
        }

        await _page.SetViewportSizeAsync(width, 844);
        await _page.GotoAsync("/Welcome");

        await Expect(_page.Locator(".score-row .who")).ToHaveCountAsync(2);
        Assert.Equal(width, await _page.EvaluateAsync<int>("document.documentElement.scrollWidth"));
        Assert.True(await _page.EvaluateAsync<bool>(
            "[...document.querySelectorAll('.score-row .nm')].every(e => e.scrollWidth <= e.clientWidth)"),
            "a name is cut off instead of wrapping");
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
