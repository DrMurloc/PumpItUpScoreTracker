using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class TierListTests : IAsyncLifetime
{
    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public TierListTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();

        var easy1 = await _fixture.Seed.SeedPhoenixChartAsync("E2E Anthem", 20, "Double");
        var easy2 = await _fixture.Seed.SeedPhoenixChartAsync("Stub Groove", 20, "Double");
        var hard = await _fixture.Seed.SeedPhoenixChartAsync("Mock Parade", 20, "Double");
        var overrated = await _fixture.Seed.SeedPhoenixChartAsync("Wire Shock", 20, "Double");
        var single = await _fixture.Seed.SeedPhoenixChartAsync("Solo Circuit", 18, "Single");
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", easy1, "Easy", 0);
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", easy2, "Easy", 1);
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", hard, "Hard", 0);
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", overrated, "Overrated", 0);
        await _fixture.Seed.SeedTierListEntryAsync("Pass Count", single, "Medium", 0);
        foreach (var chartId in new[] { easy1, easy2, hard, overrated })
            await _fixture.Seed.SeedChartVideoAsync(chartId, "https://e2e-files.invalid/video");

        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "TIERS-006")]
    public async Task FolderRouteRendersTheSeededTierSectionsWithChartCards()
    {
        await _page.GotoAsync("/TierLists/Double/20");

        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(SectionNamed("Easy")).ToBeVisibleAsync(timeout);
        await Expect(SectionNamed("Hard")).ToBeVisibleAsync();
        await Expect(SectionNamed("1+ Level Easier")).ToBeVisibleAsync();

        await Expect(SectionNamed("Medium")).ToHaveCountAsync(0);

        var cards = _page.Locator(".tier-chart-card");
        var cardCount = await cards.CountAsync();
        Assert.True(cardCount >= 4, $"Expected at least the 4 seeded chart cards, found {cardCount}.");
        var jackets = _page.Locator(".tier-chart-card-jacket[style*='e2e-files.invalid/songs/']");
        Assert.True(await jackets.CountAsync() >= 4, "Chart cards did not render the seeded song jackets.");
    }

    [Fact]
    [Trait("Verifies", "TIERS-002")]
    public async Task LegacyUrlsRedirectToTheCanonicalFolderRoute()
    {
        await _page.GotoAsync("/TierLists?Difficulty=20&ChartType=Double");
        await Expect(_page).ToHaveURLAsync(new Regex("/TierLists/Double/20"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });

        await _page.GotoAsync("/ChartSkills");
        await Expect(_page).ToHaveURLAsync(new Regex("/TierLists"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });

        await _page.GotoAsync("/TierLists/Old");
        await Expect(_page).ToHaveURLAsync(new Regex("/TierLists/Double/18"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "TIERS-001")]
    public async Task BareTierListsCanonicalizesInPlaceWithoutReloading()
    {
        var tierListLoads = new List<string>();
        _page.Request += (_, r) =>
        {
            if (r.Url.Contains("/TierLists", StringComparison.OrdinalIgnoreCase)
                && r.ResourceType is "document" or "fetch")
                lock (tierListLoads) tierListLoads.Add($"{r.ResourceType} {r.Url}");
        };

        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/LifeCalculator");
        await _page.GotoAsync("/TierLists");

        await _page.Locator("[data-search-btn]").ClickAsync();
        await Expect(_page.Locator("[data-search-sheet]")).ToHaveClassAsync(new Regex(@"\bopen\b"));

        await Expect(_page).ToHaveURLAsync(new Regex(@"/TierLists/\w+/\d+\?TierListType="),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });

        await _page.WaitForTimeoutAsync(1000);
        lock (tierListLoads)
        {
            Assert.True(tierListLoads.Count == 1,
                $"Expected the single document load, saw: {string.Join(", ", tierListLoads)}");
        }
        await Expect(_page.Locator("[data-search-sheet]")).ToHaveClassAsync(new Regex(@"\bopen\b"));

        await _page.GoBackAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("/LifeCalculator"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
    }

    [Fact]
    [Trait("Verifies", "TIERS-003")]
    public async Task FolderPickerSwitchesTypeAndLevelInOneGesture()
    {
        await _page.GotoAsync("/TierLists/Double/20");
        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(SectionNamed("Easy")).ToBeVisibleAsync(timeout);

        await Toolbar().GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "D20" }).ClickAsync();
        var popover = _page.Locator(".folder-picker-pop");
        await Expect(popover).ToBeVisibleAsync();
        await popover.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Singles", Exact = true }).ClickAsync();
        await Expect(popover).ToBeVisibleAsync();
        await popover.Locator(".folder-picker-level")
            .Filter(new LocatorFilterOptions { HasTextRegex = new Regex("^18$") }).ClickAsync();

        await Expect(_page).ToHaveURLAsync(new Regex("/TierLists/Single/18"),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
        await Expect(SectionNamed("Medium")).ToBeVisibleAsync(timeout);
    }

    [Fact]
    [Trait("Verifies", "VIDEO-004")]
    [Trait("Verifies", "TIERS-017")]
    public async Task ChartCardOpensTheDetailsDialogVideoFirst()
    {
        await _page.GotoAsync("/TierLists/Double/20");
        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(SectionNamed("Easy")).ToBeVisibleAsync(timeout);

        await _page.Locator(".tier-chart-card-jacket").First.ClickAsync();

        var dialog = _page.Locator(".mud-dialog");
        await Expect(dialog).ToBeVisibleAsync(timeout);
        await Expect(dialog.Locator("iframe.chart-details-video")).ToBeVisibleAsync();
    }

    [Fact]
    [Trait("Verifies", "DLIMG-001")]
    public async Task DownloadProducesTheShareCardPng()
    {
        await _page.GotoAsync("/TierLists/Double/20");
        var timeout = new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 };
        await Expect(SectionNamed("Easy")).ToBeVisibleAsync(timeout);

        await _page.Locator(".tier-content-bar")
            .GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Download" }).ClickAsync();
        var settingsDialog = _page.Locator(".mud-dialog");
        await Expect(settingsDialog).ToBeVisibleAsync(timeout);

        var download = await _page.RunAndWaitForDownloadAsync(
            () => settingsDialog.GetByTestId("sharecard-download").ClickAsync(),
            new PageRunAndWaitForDownloadOptions { Timeout = 60_000 });

        Assert.StartsWith("TierList_Phoenix_Double20_", download.SuggestedFilename);
        Assert.EndsWith(".png", download.SuggestedFilename);
        var path = await download.PathAsync();
        var bytes = await File.ReadAllBytesAsync(path!);
        Assert.True(bytes.Length > 8, "Downloaded share card was empty.");
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes.Take(4).ToArray());
    }

    [Fact]
    [Trait("Verifies", "TIERS-027")]
    [Trait("Verifies", "CHANNEL-015")]
    [Trait("Verifies", "ACCOUNT-018")]
    public async Task APlayerWithNoRiseLinkIsToldWhatTheFolderLeavesOutAndCanShowIt()
    {
        foreach (var song in new[] { "Skybound", "The Last Stand" })
            await _fixture.Seed.SeedSongChannelAsync(await _fixture.Seed.SeedPhoenix2ChartAsync(song, 20, "Double"),
                E2ESeedData.Phoenix2MixId, "RiseVol1");
        await _fixture.Seed.SeedPhoenix2ChartAsync("Halcyon", 20, "Double");
        var player = await _fixture.Seed.SeedUserAsync("PLAYERNINETEEN");
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            player.ToString());

        await _page.GotoAsync("/Mix/Set?mix=Phoenix2&redirectUrl=" + Uri.EscapeDataString("/TierLists/Double/20"));

        var names = _page.Locator(".tier-chart-card-name");
        await Expect(names).ToHaveTextAsync(new[] { "Halcyon" },
            new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".fl-header-line")).ToContainTextAsync("0% complete*");
        await Expect(_page.Locator(".fl-note")).ToContainTextAsync(
            "* 2 R!SE Vol.1 charts aren't listed. They need a linked RISE account.");

        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Show them" }).ClickAsync();

        await Expect(names).ToHaveCountAsync(3);
        await Expect(_page.GetByAltText("R!SE Vol.1")).ToHaveCountAsync(2);
        await Expect(_page.Locator(".fl-note")).ToHaveCountAsync(0);
        await Expect(_page.Locator(".fl-header-line")).Not.ToContainTextAsync("*");

        await _page.GotoAsync("/Account");
        await Expect(_page.GetByLabel("RISE linked"))
            .ToBeCheckedAsync(new LocatorAssertionsToBeCheckedOptions { Timeout = 60_000 });
    }

    private ILocator Toolbar()
    {
        return _page.Locator(".tier-toolbar");
    }

    private ILocator SectionNamed(string name)
    {
        return _page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = name, Exact = true });
    }
}
