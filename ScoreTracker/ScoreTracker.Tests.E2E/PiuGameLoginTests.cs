using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class PiuGameLoginTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public PiuGameLoginTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedSnapshotCatalogAsync();
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "WELCOME-004")]
    public async Task SigningInFromAPageReturnsTheVisitorToIt()
    {
        await PiuGameLoginFlow.LogInAsNewUserAsync(_page);

        var signedOut = await _fixture.NewBrowserContextAsync();
        try
        {
            var page = await signedOut.NewPageAsync();
            await page.GotoAsync("/Login?returnUrl=%2FAccount");

            var piuGame = page.Locator("a.btn[href^='/PiuGameLogin']");
            Assert.Equal("/PiuGameLogin?returnUrl=%2FAccount", await piuGame.GetAttributeAsync("href"));
            await piuGame.ClickAsync();

            await page.Locator("input[name='username']")
                .FillAsync(PiuGameLoginFlow.Username, new LocatorFillOptions { Timeout = 30_000 });
            await page.Locator("input[name='password']").FillAsync(PiuGameLoginFlow.Password);
            await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Log In" }).ClickAsync();

            await page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/Account",
                new PageWaitForURLOptions { Timeout = 60_000 });
        }
        finally
        {
            await signedOut.DisposeAsync();
        }
    }

    [Fact]
    [Trait("Verifies", "SETUP-009")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task ANewAccountGoesBackToThePageItStartedFromAfterSetup()
    {
        await _page.GotoAsync("/Login?returnUrl=%2FCommunityTools");
        await _page.Locator("a.btn[href^='/PiuGameLogin']").ClickAsync();

        await _page.Locator("input[name='username']")
            .FillAsync(PiuGameLoginFlow.Username, new LocatorFillOptions { Timeout = 30_000 });
        await _page.Locator("input[name='password']").FillAsync(PiuGameLoginFlow.Password);
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Log In" }).ClickAsync();

        await _page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/Setup",
            new PageWaitForURLOptions { Timeout = 60_000 });
        await _page.Locator("button.setup-continue").ClickAsync(new LocatorClickOptions { Timeout = 60_000 });

        await _page.WaitForURLAsync(u => new Uri(u).AbsolutePath == "/CommunityTools",
            new PageWaitForURLOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-004")]
    public async Task FirstPiuGameLoginCreatesTheAccountAndSignsTheBrowserIn()
    {
        await PiuGameLoginFlow.LogInAsNewUserAsync(_page);

        Assert.Equal("/", new Uri(_page.Url).AbsolutePath);

        await using var context = await _fixture.DbContextFactory.CreateDbContextAsync();
        var created = await context.User.SingleOrDefaultAsync(u => u.Name == PiuGameStubs.GameTag);
        Assert.NotNull(created);

        var cookies = await _browser.CookiesAsync();
        Assert.Contains(cookies, c => c.Name.Contains("DefaultAuthentication"));
    }

    [Fact]
    [Trait("Verifies", "SETUP-003")]
    [Trait("Verifies", "SETUP-006")]
    [Trait("Verifies", "SIGNIN-005")]
    public async Task ANewAccountIsTakenToSetupBeforeTheDashboard()
    {
        await PiuGameLoginFlow.SignUpAsync(_page);

        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(_page.Locator("button.setup-continue")).ToBeVisibleAsync(timeout);
        await Expect(_page.Locator("#setup-username")).ToHaveValueAsync(PiuGameStubs.GameTag, new()
        {
            Timeout = 60_000
        });
        await Expect(_page.GetByText("filled in from PIUGAME")).ToBeVisibleAsync(timeout);

        Assert.Equal("false", await _page.Locator("button.setup-switch").GetAttributeAsync("aria-checked"));
        await Expect(_page.Locator("button.setup-gbtn[aria-pressed='true']")).ToHaveTextAsync("Phoenix 2", new()
        {
            Timeout = 60_000
        });
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-006")]
    public async Task InvalidPiuGameCredentialsBounceBackToTheFormWithAnError()
    {
        _fixture.PiuGame.Reset();
        _fixture.PiuGame.MapPiuGameInvalidLogin();

        await PiuGameLoginFlow.OpenFormAsync(_page);
        await _page.Locator("input[name='username']").FillAsync("e2euser");
        await _page.Locator("input[name='password']").FillAsync("wrong-password");
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Log In" }).ClickAsync();

        await Expect(_page.GetByText("Invalid username or password"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.EndsWith("/PiuGameLogin", new Uri(_page.Url).AbsolutePath);
    }
}
