using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class WeeklyChartsTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _chartId;
    private Guid _userId;

    public WeeklyChartsTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _chartId = await _fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Single");
        _userId = await _fixture.Seed.SeedUserAsync("E2EPLAYER");
        await _fixture.Seed.SeedWeeklyChartAsync(_chartId, DateTimeOffset.UtcNow.AddDays(3));
        var rival = await _fixture.Seed.SeedUserAsync("RIVAL");
        await _fixture.Seed.SeedWeeklyEntryAsync(rival, _chartId, 990_000);
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-020")]
    public async Task TheWeekAndItsSeoAreInTheHtmlBeforeAnyCircuit()
    {
        var response = await _page.APIRequest.GetAsync($"{_fixture.BaseUrl}/WeeklyCharts");
        var html = await response.TextAsync();

        Assert.Contains("Napalm", html);
        Assert.Contains("<title>", html);
        Assert.Contains("application/ld+json", html);
        Assert.Contains("og:description", html);
        Assert.Contains("PUMBILITY", html);
        Assert.DoesNotContain("var(--mud-", html);
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-005")]
    public async Task RecordingThroughTheIslandLandsOnTheBoard()
    {
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _userId.ToString());

        await _page.GotoAsync("/WeeklyCharts");

        var record = _page.Locator("[data-challenge-record]").First;
        await Expect(record).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await _page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-challenge-ready')",
            null, new PageWaitForFunctionOptions { Timeout = 60_000 });
        await record.ClickAsync();

        var dialog = _page.Locator(".mud-dialog");
        await Expect(dialog).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        await dialog.Locator("input").First.FillAsync("987654");
        await dialog.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Submit" }).ClickAsync();

        await Expect(_page.Locator(".challenge-card-line.mine").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".challenge-card-line.mine").First).ToContainTextAsync("987,654");
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-011")]
    [Trait("Verifies", "ACCOUNT-015")]
    public async Task RelevantPlayersSwitchHidesSandbaggersRenumbersAndPersists()
    {
        var sandbagger = await _fixture.Seed.SeedUserAsync("SANDBAG");
        await _fixture.Seed.SeedWeeklyEntryAsync(sandbagger, _chartId, 995_000, competitiveLevel: 25.0);
        var inBand = await _fixture.Seed.SeedUserAsync("INBAND");
        await _fixture.Seed.SeedWeeklyEntryAsync(inBand, _chartId, 970_000, competitiveLevel: 22.0);

        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            _userId.ToString());
        await _page.GotoAsync("/WeeklyCharts");

        var sandbagRow = _page.Locator(".challenge-card-line[data-inrange=\"false\"]").First;
        await Expect(sandbagRow).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(sandbagRow).ToContainTextAsync("995,000");

        await _page.RunAndWaitForResponseAsync(
            () => _page.Locator(".challenge-switch").First.ClickAsync(),
            r => r.Url.Contains("/Preferences/Set"));
        await Expect(sandbagRow).Not.ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10_000 });
        var inBandRow = _page.Locator(".challenge-card-line[data-inrange=\"true\"]:visible").First;
        await Expect(inBandRow).ToContainTextAsync("970,000");
        await Expect(inBandRow.Locator(".challenge-lb-place.cr")).ToHaveTextAsync("#1");

        await _page.ReloadAsync();
        await Expect(_page.Locator(".challenge-grid.relevant-on"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".challenge-card-line[data-inrange=\"false\"]").First)
            .Not.ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 10_000 });
    }
}
