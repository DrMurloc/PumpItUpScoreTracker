using Microsoft.EntityFrameworkCore;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class FirstSignInTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _browser = await fixture.NewBrowserContextAsync();
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Fact]
    [Trait("Verifies", "SIGNIN-004")]
    public async Task FirstPiuGameLoginCreatesTheAccountAndSignsTheBrowserIn()
    {
        var page = await _browser.NewPageAsync();

        await PiuGameLoginFlow.LogInAsNewUserAsync(page);

        Assert.Equal("/", new Uri(page.Url).AbsolutePath);
        await Assertions.Expect(page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Create" })).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        Assert.Equal([PiuGameStubs.GameTag], await database.User.Select(user => user.Name).ToArrayAsync());
    }
}
