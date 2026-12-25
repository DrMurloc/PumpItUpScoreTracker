using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SongChannelTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public SongChannelTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        var chartId = await _fixture.Seed.SeedPhoenixChartAsync("Nostalgia", 21, "Double");
        await _fixture.Seed.SeedSongChannelAsync(chartId, E2ESeedData.PhoenixMixId, "KPop");
        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-013")]
    public async Task TheChartPageShowsTheChannelFact()
    {
        await _page.GotoAsync("/Charts/phoenix/nostalgia/d21");

        var label = _page.Locator(".chart-fact-label", new PageLocatorOptions { HasTextString = "Channel" });
        await Expect(label).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        await Expect(_page.Locator(".chart-fact-value", new PageLocatorOptions { HasTextString = "K-Pop" }))
            .ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-013")]
    public async Task TheDetailsDialogShowsTheChannelRowOnChartStats()
    {
        await _page.GotoAsync("/Charts");
        await Expect(_page.Locator(".srp-card")).ToHaveCountAsync(1,
            new LocatorAssertionsToHaveCountOptions { Timeout = 30_000 });

        await _page.Locator(".srp-card-link").First.ClickAsync();
        await Expect(_page.Locator(".mud-dialog")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        await Expect(_page.Locator(".chart-details-sub")).ToContainTextAsync("Arcade · K-Pop · song by");
        await _page.Locator("[data-testid='cdt-tab-Stats']").ClickAsync();

        await Expect(_page.Locator(".chart-details-row-channel"))
            .ToContainTextAsync("K-Pop", new LocatorAssertionsToContainTextOptions { Timeout = 30_000 });
        await Expect(_page.Locator(".chart-details-row-history")).ToContainTextAsync("Debuted");
        await Expect(_page.Locator(".chart-details-row-history")).ToContainTextAsync("D21");
    }
}
