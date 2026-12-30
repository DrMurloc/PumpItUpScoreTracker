using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class PlayerSessionsTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _privateUser;

    public PlayerSessionsTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();

        _privateUser = await _fixture.Seed.SeedUserAsync("SecretPlayer", isPublic: false);
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "SESSION-001")]
    public async Task NonPublicPlayersRedirectHome()
    {
        await _page.GotoAsync($"/Player/{_privateUser}/Sessions");

        await _page.WaitForURLAsync(url => !url.Contains("/Sessions"),
            new PageWaitForURLOptions { Timeout = 60_000 });
        Assert.DoesNotContain("/Player/", _page.Url);
        await Expect(_page.GetByText("SecretPlayer")).ToHaveCountAsync(0);
    }
}
