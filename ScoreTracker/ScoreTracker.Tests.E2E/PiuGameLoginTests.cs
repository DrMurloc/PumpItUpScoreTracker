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
    [Trait("Verifies", "SIGNIN-006")]
    public async Task InvalidPiuGameCredentialsBounceBackToTheFormWithAnError()
    {
        _fixture.PiuGame.Reset();
        _fixture.PiuGame.MapPiuGameInvalidLogin();

        await PiuGameLoginFlow.OpenFormAsync(_page);
        await _page.Locator("input[name='username']").FillAsync("e2euser");
        await _page.Locator("input[name='password']").FillAsync("wrong-password");
        await PiuGameLoginFlow.PressLogInAsync(_page);

        await Expect(_page.GetByText("Invalid username or password"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.EndsWith("/PiuGameLogin", new Uri(_page.Url).AbsolutePath);
    }
}
