using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ChartsSrpTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public ChartsSrpTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Wire Shock", 20, "Double");
        await _fixture.Seed.SeedPhoenixChartAsync("Stub Groove", 20, "Double");
        await _fixture.Seed.SeedPhoenixChartAsync("Solo Circuit", 18, "Single");
        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "CHARTS-002")]
    public async Task AFilteredUrlLandsFilteredRefiltersInPlaceAndCardsLinkToTheChartPage()
    {
        await _page.GotoAsync("/Charts?LevelMin=20&LevelMax=20&Type=Double");
        var timeout = new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 };
        await Expect(_page.Locator(".srp-card")).ToHaveCountAsync(2, timeout);

        await _page.Locator("button[aria-label=Filters]").ClickAsync();
        var songInput = _page.Locator(".srp-drawer input").First;
        await songInput.FillAsync("Wire");
        await songInput.BlurAsync();
        await Expect(_page.Locator(".srp-card")).ToHaveCountAsync(1, timeout);
        await Expect(_page).ToHaveURLAsync(new Regex("Song=Wire"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
        await _page.Locator(".mud-overlay").ClickAsync();

        await _page.Locator(".srp-card-link").First.ClickAsync();
        await Expect(_page.Locator(".mud-dialog")).ToBeVisibleAsync(
            new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveURLAsync(new Regex("Song=Wire"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });

        await _page.Locator(".mud-dialog a", new PageLocatorOptions())
            .Filter(new LocatorFilterOptions { HasTextString = "More info" }).First.ClickAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/Charts/phoenix/wire-shock/d20"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
    }

    [Fact]
    public async Task AChartTheViewersMixDroppedStillRendersItsPage()
    {
        await _fixture.Seed.SeedXXChartAsync("Legacy Relic", 19, "Double");

        await _page.GotoAsync("/Charts/xx/legacy-relic/d19");

        await Expect(_page.Locator("text=Legacy Relic").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("text=404")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task ALegacyCoOpChartPageRendersFromItsOwnMix()
    {
        await _fixture.Seed.SeedLegacyChartAsync(E2ESeedData.InfinityMixId, "Infinity",
            "Gargoyle - FULL SONG -", 27, "CoOp");

        await _page.GotoAsync("/Charts/infinity/gargoyle-full-song/coop27");

        await Expect(_page.Locator("text=Gargoyle").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator("text=404 — PAGE NOT FOUND")).ToHaveCountAsync(0);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-003")]
    public async Task TheOldPagesParameterNamesStillLandFiltered()
    {
        await _page.GotoAsync("/Charts?Difficulty=20&ChartType=Double");

        var timeout = new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 };
        await Expect(_page.Locator(".srp-card")).ToHaveCountAsync(2, timeout);
    }
}
