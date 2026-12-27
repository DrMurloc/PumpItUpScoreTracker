using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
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
        await _fixture.Seed.SeedScoringLevelAsync(easy1, 20.1);
        await _fixture.Seed.SeedScoringLevelAsync(easy2, 20.6);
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

        var sheet = _page.Locator("[data-panel=sheet]");
        await _page.Locator("[data-panel=open]").ClickAsync();
        await Expect(sheet).ToBeVisibleAsync();

        await Expect(_page).ToHaveURLAsync(new Regex(@"/TierLists/\w+/\d+\?TierListType="),
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });

        await _page.WaitForTimeoutAsync(1000);
        lock (tierListLoads)
        {
            Assert.True(tierListLoads.Count == 1,
                $"Expected the single document load, saw: {string.Join(", ", tierListLoads)}");
        }
        await Expect(sheet).ToBeVisibleAsync();

        await _page.EvaluateAsync("history.back()");
        await Expect(sheet).ToBeHiddenAsync();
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

    private const string WhatShows = """
        window.seen = [];
        (function look() {
            const shows = s => [...document.querySelectorAll(s)].some(e => e.getClientRects().length);
            if (document.querySelector('.tier-plain, .tier-page')) {
                const now = [shows('.tier-plain') && 'plain', shows('.patience-card') && 'waiting',
                    shows('.tier-plain') && shows('.tier-toolbar, .tier-content-bar') && 'controls',
                    shows('.tier-page .tier-section') && 'list'].filter(Boolean).join('+') || 'nothing';
                if (window.seen.at(-1) !== now) window.seen.push(now);
            }
            requestAnimationFrame(look);
        })();
        """;

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    [Trait("Verifies", "SEO-017")]
    public async Task AReaderThatRunsNoScriptGetsAFoldersListAndTheWayToEveryFolder()
    {
        await _fixture.Seed.SeedPhoenixChartAsync("Next Door", 21, "Double");
        await using var plain = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
            { BaseURL = _fixture.BaseUrl, JavaScriptEnabled = false });
        await plain.AddCookiesAsync(new[]
        {
            new Cookie
            {
                Name = ShellModelFactory.MixCookieName, Value = nameof(MixEnum.Phoenix), Url = _fixture.BaseUrl
            }
        });
        var page = await plain.NewPageAsync();

        await page.GotoAsync("/TierLists/Double/20?TierListType=PG");

        await Expect(page).ToHaveTitleAsync("D20 Tier List — Phoenix | PIU Scores");
        await Expect(page.Locator("link[rel=canonical]"))
            .ToHaveAttributeAsync("href", "https://piuscores.arroweclip.se/TierLists/Double/20");
        await Expect(page.GetByRole(AriaRole.Heading)).ToHaveTextAsync(new[]
            { "D20 Tier List", "1+ Level Easier", "Easy", "Hard" });
        await Expect(page.Locator(".tier-plain-chart")).ToHaveTextAsync(new[]
            { "Wire Shock", "E2E Anthem", "Stub Groove", "Mock Parade" });
        await Expect(page.Locator("a[href='/Charts/phoenix/mock-parade/d20']")).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { Name = "D21 Tier List" }).ClickAsync();
        await Expect(page.Locator(".tier-plain-chart")).ToHaveTextAsync(new[] { "Next Door" });

        await page.Locator(".tier-plain a[href='/TierLists']").ClickAsync();
        await Expect(page).ToHaveTitleAsync("Tier Lists — Phoenix | PIU Scores");
        await Expect(page.Locator(".tier-plain-folder")).ToHaveTextAsync(new[] { "S18", "D20", "D21" });
    }

    [Theory]
    [InlineData("/TierLists/Double/20", 390, 844)]
    [InlineData("/TierLists", 1280, 900)]
    [Trait("Verifies", "TIERS-028")]
    [Trait("Verifies", "TIERS-026")]
    public async Task ThePageTakesThePlainListsPlaceWithNothingInBetweenAndForGood(string address, int width, int height)
    {
        await _fixture.Seed.SeedPhoenixChartAsync("Where A First Visit Opens", 18, "Double");
        await _page.SetViewportSizeAsync(width, height);
        await _page.AddInitScriptAsync(WhatShows);
        await _page.GotoAsync(address);

        await _page.WaitForFunctionAsync("window.seen.at(-1) === 'list'", null,
            new PageWaitForFunctionOptions { Timeout = 60_000 });
        await Expect(Toolbar()).ToBeVisibleAsync();
        Assert.Equal(new[] { "plain", "list" }, await _page.EvaluateAsync<string[]>("window.seen"));

        await _page.EvaluateAsync("Blazor.pauseCircuit()");
        await _page.EvaluateAsync("Blazor.resumeCircuit()");

        await _page.WaitForFunctionAsync("window.seen.includes('waiting') && window.seen.at(-1) === 'list'", null,
            new PageWaitForFunctionOptions { Timeout = 60_000 });
        Assert.Single(await _page.EvaluateAsync<string[]>("window.seen"), "plain");
    }

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    public async Task SomeoneReadingThePlainListKeepsItUntilTheyAreBackAtItsTop()
    {
        var hold = new TaskCompletionSource();
        await _page.RouteAsync("**/_blazor/negotiate**", async route =>
        {
            await hold.Task;
            await route.ContinueAsync();
        });
        await _page.SetViewportSizeAsync(390, 300);
        await _page.GotoAsync("/TierLists/Double/20");
        await _page.EvaluateAsync("window.scrollTo(0, 150)");
        await Expect(_page.Locator(".tier-plain[data-reading]")).ToBeVisibleAsync();
        var row = _page.Locator(".tier-plain-chart").Last;
        var before = (await row.BoundingBoxAsync())!.Y;

        hold.SetResult();

        await Expect(_page.Locator("[data-island-ready]"))
            .ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 60_000 });
        await Expect(Toolbar()).ToBeHiddenAsync();
        Assert.Equal(before, (await row.BoundingBoxAsync())!.Y, 1.0);

        await _page.EvaluateAsync("window.scrollTo(0, document.documentElement.scrollHeight)");
        await Expect(_page.Locator(".tier-plain-next")).ToBeInViewportAsync(
            new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
        await Expect(_page.Locator(".tier-plain[data-reading]")).ToBeVisibleAsync();
        await Expect(Toolbar()).ToBeHiddenAsync();

        await _page.EvaluateAsync("window.scrollTo(0, 0)");

        await Expect(Toolbar()).ToBeVisibleAsync();
        await Expect(_page.Locator(".tier-plain")).ToBeHiddenAsync();

        await _page.EvaluateAsync("window.scrollTo(0, 150)");
        await _page.ReloadAsync();

        await Expect(Toolbar()).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.Equal(0, await _page.EvaluateAsync<int>("Math.round(window.scrollY)"));
    }

    [Fact]
    [Trait("Verifies", "TIERS-028")]
    [Trait("Verifies", "TIERS-001")]
    public async Task WithoutAFolderInTheAddressAVisitorGetsEveryFolderAndThenTheirLastOne()
    {
        await _page.GotoAsync("/TierLists/Single/18");
        await Expect(SectionNamed("Medium"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await _page.AddInitScriptAsync(WhatShows);

        var first = await (await _page.GotoAsync("/TierLists"))!.TextAsync();
        await _page.WaitForFunctionAsync("window.seen.at(-1) === 'list'", null,
            new PageWaitForFunctionOptions { Timeout = 60_000 });

        Assert.Contains("href=\"/TierLists/Single/18\"", first);
        Assert.Contains("href=\"/TierLists/Double/20\"", first);
        Assert.Equal(new[] { "plain", "list" }, await _page.EvaluateAsync<string[]>("window.seen"));
        await Expect(Toolbar().Locator(".folder-picker-anchor")).ToHaveTextAsync("S18");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "TIERS-001")]
    [Trait("Verifies", "TIERS-028")]
    public async Task BackAndForwardWalkTheFoldersAndOnlyAVisitorsFirstLoadHasAPlainList(bool signedIn)
    {
        await _fixture.Seed.SeedPhoenixChartAsync("One Up", 21, "Double");
        await _fixture.Seed.SeedPhoenixChartAsync("Two Up", 22, "Double");
        if (signedIn)
        {
            var player = await _fixture.Seed.SeedUserAsync("PLAYERONE");
            await _page.GotoAsync("/Login");
            await _page.EvaluateAsync(
                "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
                player.ToString());
            await _page.GotoAsync("/Mix/Set?mix=Phoenix&redirectUrl=" + Uri.EscapeDataString("/LifeCalculator"));
        }

        await _page.AddInitScriptAsync(WhatShows);
        await _page.GotoAsync("/TierLists/Double/20");
        await ShowsFolder(20, "Mock Parade");
        await Expect(_page).ToHaveTitleAsync("D20 Tier List — Phoenix | PIU Scores");
        await _page.EvaluateAsync("window.neverReloaded = true");
        await NextFolder().ClickAsync();
        await ShowsFolder(21, "One Up");

        await _page.GoBackAsync();
        await ShowsFolder(20, "Mock Parade");
        await Expect(_page).ToHaveTitleAsync("D20 Tier List — Phoenix | PIU Scores");
        await _page.GoForwardAsync();
        await ShowsFolder(21, "One Up");
        await Expect(_page).ToHaveTitleAsync("D21 Tier List — Phoenix | PIU Scores");

        await NextFolder().ClickAsync();
        await ShowsFolder(22, "Two Up");
        await _page.Locator(".tier-lens-wrap .mud-input-control").ClickAsync();
        await _page.Locator(".mud-popover-open .mud-list-item").GetByText("Score Difficulty").ClickAsync();
        await ShowsFolder(22, "Two Up", "Score");
        var steps = await _page.EvaluateAsync<int>("history.length");

        await _page.GoBackAsync();
        await ShowsFolder(22, "Two Up");
        await _page.GoForwardAsync();
        await ShowsFolder(22, "Two Up", "Score");
        await _page.EvaluateAsync("""
            new Promise(done => {
                let left = 3;
                addEventListener('popstate', () => --left ? history.back() : done());
                history.back();
            })
            """);
        await ShowsFolder(20, "Mock Parade");
        await Expect(_page).ToHaveTitleAsync("D20 Tier List — Phoenix | PIU Scores");

        Assert.Equal(steps, await _page.EvaluateAsync<int>("history.length"));
        Assert.True(await _page.EvaluateAsync<bool>("window.neverReloaded === true"), "the page was loaded again");
        var seen = await _page.EvaluateAsync<string[]>("window.seen");
        Assert.Equal(signedIn ? 0 : 1, seen.Count(s => s.Contains("plain")));
        if (!signedIn) Assert.Equal("plain", seen[0]);
    }

    private ILocator NextFolder()
    {
        return Toolbar().GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Next Folder" });
    }

    private async Task ShowsFolder(int level, string song, string list = "Pass")
    {
        await Expect(_page).ToHaveURLAsync($"{_fixture.BaseUrl}/TierLists/Double/{level}?TierListType={list}",
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".tier-lens-wrap .mud-input-control")).ToContainTextAsync($"{list} Difficulty",
            new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".tier-chart-card-name").Filter(new LocatorFilterOptions { HasText = song }))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(Toolbar().Locator(".folder-picker-anchor")).ToHaveTextAsync($"D{level}");
    }

    private ILocator Toolbar()
    {
        return _page.Locator(".tier-toolbar");
    }

    private ILocator SectionNamed(string name)
    {
        return _page.Locator(".tier-page")
            .GetByRole(AriaRole.Heading, new LocatorGetByRoleOptions { Name = name, Exact = true });
    }
}
