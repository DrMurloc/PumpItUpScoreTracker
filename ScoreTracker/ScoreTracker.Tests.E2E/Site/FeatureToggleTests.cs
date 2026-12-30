using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Site;

[Collection("E2E")]
public sealed class FeatureToggleTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private IBrowserContext _owners = null!;
    private IBrowserContext _visitors = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        (_owners, _visitors) = (await fixture.NewBrowserContextAsync(), await fixture.NewBrowserContextAsync());
        foreach (var browser in new[] { _owners, _visitors }) browser.SetDefaultTimeout(60_000);
    }

    public async Task DisposeAsync()
    {
        await _owners.DisposeAsync();
        await _visitors.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    [Trait("Verifies", "TOGGLE-005")]
    public async Task OnceTheOwnerTurnsAFeatureLiveAVisitorGetsItsPage()
    {
        var visitor = await _visitors.NewPageAsync();
        await visitor.GotoAsync("/Leaderboards");
        await Expect(visitor.Locator(".nf-miss")).ToBeVisibleAsync();

        var owner = await _owners.NewPageAsync();
        await fixture.SignInAsync(owner, await fixture.Seed.SeedOwnerAsync());
        await owner.GotoAsync("/Admin/Toggles");
        await owner.GetByTestId($"toggle-{nameof(FeatureToggle.Leaderboards)}-{nameof(FeatureState.Live)}").ClickAsync();
        await owner.GetByTestId("toggle-go-live").ClickAsync();
        await Expect(owner.GetByTestId($"toggle-{nameof(FeatureToggle.Leaderboards)}-since")).Not.ToHaveTextAsync("Never flipped");

        await visitor.ReloadAsync();
        await Expect(visitor.GetByText("Who Leads")).ToBeVisibleAsync();
        await Expect(visitor.Locator(".nf-miss")).ToHaveCountAsync(0);
    }
}
