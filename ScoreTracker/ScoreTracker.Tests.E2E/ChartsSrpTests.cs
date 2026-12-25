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

    [Fact]
    public async Task TheDetailsDialogStaysNarrowOnDesktopAndKeepsItsScrollInside()
    {
        await _page.SetViewportSizeAsync(1920, 1000);
        await _page.GotoAsync("/Charts?LevelMin=20&LevelMax=20&Type=Double");
        await Expect(_page.Locator(".srp-card").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await _page.Locator(".srp-card-link").First.ClickAsync();
        var dialog = _page.Locator(".mud-dialog.chart-details-dialog");
        await Expect(dialog).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        var box = await dialog.BoundingBoxAsync();
        Assert.True(box!.Width <= 620,
            $"the details dialog is {box.Width:0}px wide on a 1920px viewport — the cap is not applying");

        var contentScrolls = await _page.EvaluateAsync<bool>(
            "() => { const c = document.querySelector('.mud-dialog.chart-details-dialog .mud-dialog-content');" +
            "  return getComputedStyle(c).overflowY === 'auto' && c.getBoundingClientRect().height <= window.innerHeight; }");
        Assert.True(contentScrolls, "the dialog content is not a bounded scroll region");
    }

    [Fact]
    public async Task TheFilterDrawerAndItsSlidersFitOnAPhone()
    {
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/Charts", new PageGotoOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".srp-card").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await _page.Locator("button[aria-label=Filters]").ClickAsync();
        var drawer = _page.Locator(".mud-drawer.mud-drawer-temporary").First;
        await Expect(drawer).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        await _page.WaitForTimeoutAsync(300);
        await _page.WaitForFunctionAsync(
            "() => document.querySelector('.mud-drawer.mud-drawer-temporary')" +
            "  .getAnimations().every(a => a.playState === 'finished')",
            null, new PageWaitForFunctionOptions { Timeout = 10_000 });

        var box = await drawer.BoundingBoxAsync();
        Assert.True(box!.X >= 0,
            $"the filter drawer starts {box.X:0}px off the left edge of a 390px phone");
        Assert.True(box.X + box.Width <= 391,
            $"the filter drawer ends {box.X + box.Width:0}px into a 390px phone");

        var track = await _page.Locator(".range-slider-track").First.BoundingBoxAsync();
        Assert.True(track!.X >= 0,
            $"the range slider's track starts {track.X:0}px off the glass");
    }

    [Fact]
    public async Task TheMoreFiltersListStaysPutWhenThePageBehindScrolls()
    {
        for (var i = 0; i < 20; i++)
            await _fixture.Seed.SeedPhoenixChartAsync($"Filler {i:00}", 15, "Single");

        await _page.GotoAsync("/Charts", new PageGotoOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".srp-card").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await _page.Locator("button[aria-label=Filters]").ClickAsync();
        await _page.Locator(".srp-more-filters").ClickAsync();
        var popover = _page.Locator(".mud-popover-open").First;
        await Expect(popover).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });

        var anchorBefore = await _page.Locator(".srp-more-filters").BoundingBoxAsync();
        var popoverBefore = await popover.BoundingBoxAsync();

        await _page.Mouse.WheelAsync(0, 600);
        await _page.WaitForTimeoutAsync(400);

        Assert.Equal(0, await _page.EvaluateAsync<double>("window.scrollY"));

        var anchorAfter = await _page.Locator(".srp-more-filters").BoundingBoxAsync();
        var popoverAfter = await popover.BoundingBoxAsync();

        var driftBefore = popoverBefore!.Y - anchorBefore!.Y;
        var driftAfter = popoverAfter!.Y - anchorAfter!.Y;
        Assert.True(Math.Abs(driftAfter - driftBefore) < 4,
            $"the list drifted {driftAfter - driftBefore:0.#}px from its input when the page scrolled");

        await _page.SetViewportSizeAsync(1280, 420);
        await _page.WaitForTimeoutAsync(300);
        var anchorTight = await _page.Locator(".srp-more-filters").BoundingBoxAsync();
        var popoverTight = await popover.BoundingBoxAsync();

        await _page.Mouse.MoveAsync(anchorTight!.X + 10, anchorTight.Y + 10);
        await _page.Mouse.WheelAsync(0, 300);
        await _page.WaitForTimeoutAsync(400);

        var anchorScrolled = await _page.Locator(".srp-more-filters").BoundingBoxAsync();
        var popoverScrolled = await popover.BoundingBoxAsync();
        var tightBefore = popoverTight!.Y - anchorTight.Y;
        var tightAfter = popoverScrolled!.Y - anchorScrolled!.Y;
        Assert.True(Math.Abs(tightAfter - tightBefore) < 4,
            $"the list drifted {tightAfter - tightBefore:0.#}px from its input when the drawer scrolled");
    }
}
