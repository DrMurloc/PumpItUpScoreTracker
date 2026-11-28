using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ChartPageIslandTests : IAsyncLifetime
{
    private const string Canonical = "/Charts/phoenix/conflict/s20";

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private readonly List<string> _consoleErrors = new();

    public ChartPageIslandTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        _page.Console += (_, msg) =>
        {
            if (msg.Type == "error" && !msg.Text.Contains("ERR_NAME_NOT_RESOLVED"))
                _consoleErrors.Add(msg.Text);
        };
        _page.PageError += (_, err) => _consoleErrors.Add("PAGEERROR " + err);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "CPAGE-008")]
    public async Task TheIslandsConnectAndRenderOnTheStaticPage()
    {
        await _page.GotoAsync(Canonical);

        await Expect(_page.Locator(".chart-jacket"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        Assert.DoesNotContain(_consoleErrors,
            e => e.Contains("component operations") || e.Contains("Cannot send data"));
    }
}
