using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class CommunityToolInviteTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.CommunityToolsPages), nameof(FeatureState.Live));
        _browser = await fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "TOOLDIR-014")]
    public async Task ACodeThatIsNoneIsNotFound()
    {
        var answer = await _page.APIRequest.GetAsync("/CommunityTools/Invite/step-stats");

        Assert.Equal(404, answer.Status);
    }
}
