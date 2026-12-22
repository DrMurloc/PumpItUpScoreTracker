using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class GhostChartPageTests : IAsyncLifetime
{
    private const string GhostPage = "/Charts/rise/galactic-terminus/s19";

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private readonly List<string> _pageErrors = new();

    public GhostChartPageTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedRiseChartAsync("Galactic Terminus", 18, "Single");
        await _fixture.Seed.SeedRiseChartAsync("Galactic Terminus", 20, "Single");
        await _fixture.Seed.SeedRiseChartAsync("Galactic Terminus", 19, "Single", isGhost: true);
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        _page.PageError += (_, error) => _pageErrors.Add(error);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    [Trait("Verifies", "GHOST-004")]
    public async Task AGhostChartsPageTakesAScoreAndLinksToNoOrdinaryChart()
    {
        var userId = await _fixture.Seed.SeedUserAsync("SkillUpper");
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            userId.ToString());
        await _page.GotoAsync("/Mix/Set?mix=Rise&redirectUrl=" + Uri.EscapeDataString(GhostPage));

        await Expect(_page.Locator(".chart-hero-title")).ToHaveTextAsync("Galactic Terminus");
        await Expect(_page.Locator(".chart-hero-siblings")).ToHaveCountAsync(0);

        var edit = _page.Locator(".chart-record-edit");
        await Expect(edit).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await edit.ClickAsync();
        await _page.Locator(".chart-record input").First.FillAsync("962000");
        await _page.Locator(".chart-record .qr-save-btn").ClickAsync();

        await Expect(_page.Locator(".chart-record-score")).ToContainTextAsync("962,000",
            new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await _page.ReloadAsync();
        await Expect(_page.Locator(".chart-record-score")).ToContainTextAsync("962,000",
            new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        Assert.Empty(_pageErrors);
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public async Task AnOrdinaryChartsPageLinksToItsOwnSongOnly()
    {
        await _page.GotoAsync("/Charts/rise/galactic-terminus/s18");

        await Expect(_page.Locator(".chart-hero-siblings a")).ToHaveCountAsync(1);
        await Expect(_page.Locator(".chart-hero-siblings a")).ToHaveAttributeAsync("href",
            "/Charts/rise/galactic-terminus/s20");
    }
}
