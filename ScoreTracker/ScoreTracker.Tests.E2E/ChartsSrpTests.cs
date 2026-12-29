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

    private const string WhatShows = """
        window.seen = [];
        (function look() {
            const shows = s => [...document.querySelectorAll(s)].some(e => e.getClientRects().length);
            if (document.querySelector('.srp')) {
                const now = [shows('.srp-plain') && 'plain', shows('.srp-count .mud-progress-circular') && 'waiting',
                    shows('.srp-card') && 'list'].filter(Boolean).join('+') || 'heading';
                if (window.seen.at(-1) !== now) window.seen.push(now);
            }
            requestAnimationFrame(look);
        })();
        """;

    [Theory]
    [InlineData("/Charts", false, 390, 844, new[] { "plain", "list" })]
    [InlineData("/Charts", true, 1280, 900, new[] { "plain", "list" })]
    [InlineData("/Charts?LevelMin=20", false, 390, 844, new[] { "heading", "waiting", "list" })]
    [Trait("Verifies", "CHARTS-025")]
    [Trait("Verifies", "PAGE-002")]
    public async Task ThePageTakesThePlainListsPlaceWithNothingInBetweenAndForGood(string address, bool signedIn,
        int width, int height, string[] states)
    {
        if (signedIn) await SignIn();
        await _page.SetViewportSizeAsync(width, height);
        await _page.AddInitScriptAsync(WhatShows);

        await _page.GotoAsync(address);
        await ShowsTheList();
        Assert.Equal(states, await _page.EvaluateAsync<string[]>("window.seen"));
        await Expect(_page).ToHaveTitleAsync("Song List and Charts — Phoenix | PIU Scores");

        await _page.Locator("button[aria-label=Filters]").ClickAsync();
        var songInput = _page.Locator(".srp-drawer input").First;
        await songInput.FillAsync("Wire");
        await songInput.BlurAsync();
        await Expect(_page.Locator(".srp-card")).ToHaveCountAsync(1);
        await _page.GoBackAsync();
        await _page.GoForwardAsync();
        await Expect(_page).ToHaveURLAsync(new Regex("Song=Wire", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await _page.EvaluateAsync("Blazor.pauseCircuit()");
        await _page.EvaluateAsync("Blazor.resumeCircuit()");
        await ShowsTheList();

        Assert.Equal(states.Count(s => s == "plain"),
            (await _page.EvaluateAsync<string[]>("window.seen")).Count(s => s.Contains("plain")));
        await Expect(_page.Locator(".srp-title")).ToHaveCountAsync(1);
        await Expect(_page).ToHaveTitleAsync("Song List and Charts — Phoenix | PIU Scores");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "CHARTS-025")]
    public async Task AReaderWhoGetsToThePlainListsEndGetsThePagerAndKeepsTheirPlace(bool beforeTheLivePageIsUp)
    {
        for (var i = 0; i < 27; i++)
            await _fixture.Seed.SeedPhoenixChartAsync($"Filler {i:00}", 15, "Single");
        var hold = new TaskCompletionSource();
        await _page.RouteAsync("**/_blazor/negotiate**", async route =>
        {
            await hold.Task;
            await route.ContinueAsync();
        });
        var plain = _page.Locator(".srp-plain");
        var pager = _page.Locator(".srp-pager");
        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/Charts");

        string[] place;
        if (beforeTheLivePageIsUp)
        {
            place = await ScrollToTheEnd();
            await Expect(plain).ToBeVisibleAsync();
            hold.SetResult();
        }
        else
        {
            await _page.EvaluateAsync("window.scrollTo(0, 300)");
            await Expect(_page.Locator(".srp-plain[data-reading]")).ToBeVisibleAsync();
            hold.SetResult();
            await Expect(_page.Locator("[data-island-ready]"))
                .ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 60_000 });
            await Expect(pager).ToBeHiddenAsync();
            await Expect(plain).ToBeVisibleAsync();
            place = await ScrollToTheEnd();
        }

        await Expect(pager).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(plain).ToBeHiddenAsync();
        await _page.WaitForFunctionAsync("""
            ([href, top]) => {
                const card = document.querySelector(`.srp-card-link[href="${href}"]`);
                return Math.abs(card.getBoundingClientRect().top - top) < 60;
            }
            """, place);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "CHARTS-002")]
    public async Task BackAndForwardShowTheSearchOfTheAddressWithoutLoadingThePageOrAddingAStep(bool signedIn)
    {
        for (var i = 0; i < 60; i++)
            await _fixture.Seed.SeedPhoenixChartAsync($"Filler {i:00}", 15, "Single");
        if (signedIn) await SignIn();
        await _page.AddInitScriptAsync(WhatShows);
        await _page.GotoAsync("/Charts");
        await ShowsTheList();
        await _page.EvaluateAsync("window.neverReloaded = true");
        await ShowsResults("", 1, "Stub Groove");
        await Page(2).ClickAsync();
        await ShowsResults("?Page=2", 2, "Filler 21");
        await Page(3).ClickAsync();
        await ShowsResults("?Page=3", 3, "Filler 45");

        await _page.GoBackAsync();
        await ShowsResults("?Page=2", 2, "Filler 21");
        await _page.GoBackAsync();
        await ShowsResults("", 1, "Stub Groove");
        await _page.GoForwardAsync();
        await ShowsResults("?Page=2", 2, "Filler 21");
        await _page.GoForwardAsync();
        await ShowsResults("?Page=3", 3, "Filler 45");

        await _page.Locator("button[aria-label=Filters]").ClickAsync();
        var songInput = _page.Locator(".srp-drawer input").First;
        await songInput.FillAsync("Solo");
        await songInput.BlurAsync();
        await ShowsResults("?Song=Solo", null, "Solo Circuit");
        await Expect(_page.Locator(".srp-chip")).ToHaveTextAsync(new[] { "Song Name: “Solo”" });
        var steps = await _page.EvaluateAsync<int>("history.length");

        await _page.GoBackAsync();
        await ShowsResults("?Page=3", 3, "Filler 45");
        await Expect(_page.Locator(".srp-chip")).ToHaveCountAsync(0);
        await Expect(songInput).ToHaveValueAsync("");
        await _page.GoForwardAsync();
        await ShowsResults("?Song=Solo", null, "Solo Circuit");
        await Expect(songInput).ToHaveValueAsync("Solo");
        await _page.EvaluateAsync("""
            new Promise(done => {
                let left = 3;
                addEventListener('popstate', () => --left ? history.back() : done());
                history.back();
            })
            """);
        await ShowsResults("", 1, "Stub Groove");
        await Expect(songInput).ToHaveValueAsync("");

        Assert.Equal(steps, await _page.EvaluateAsync<int>("history.length"));
        Assert.True(await _page.EvaluateAsync<bool>("window.neverReloaded === true"), "the page was loaded again");
        Assert.Single(await _page.EvaluateAsync<string[]>("window.seen"), "plain");
    }

    private ILocator Page(int page)
    {
        return _page.Locator(".srp-pager").GetByText($"{page}", new LocatorGetByTextOptions { Exact = true });
    }

    private async Task ShowsResults(string query, int? page, string first)
    {
        await Expect(_page).ToHaveURLAsync($"{_fixture.BaseUrl}/Charts{query}",
            new PageAssertionsToHaveURLOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".srp-card").First).ToContainTextAsync(first,
            new LocatorAssertionsToContainTextOptions { Timeout = 60_000 });
        if (page != null)
            await Expect(_page.Locator(".srp-pager [aria-current=true], .srp-pager .mud-pagination-item-selected"))
                .ToHaveTextAsync($"{page}");
    }

    private Task<string[]> ScrollToTheEnd()
    {
        return _page.EvaluateAsync<string[]>("""
            () => {
                window.scrollTo(0, document.documentElement.scrollHeight);
                const bar = document.querySelector('[data-panel=bar]').getBoundingClientRect().bottom;
                const row = [...document.querySelectorAll('.srp-plain-chart')]
                    .find(r => r.getBoundingClientRect().top >= bar);
                return [row.querySelector('a').getAttribute('href'), String(row.getBoundingClientRect().top)];
            }
            """);
    }

    private async Task ShowsTheList()
    {
        await _page.WaitForFunctionAsync("window.seen.at(-1) === 'list'", null,
            new PageWaitForFunctionOptions { Timeout = 60_000 });
    }

    private async Task SignIn()
    {
        var player = await _fixture.Seed.SeedUserAsync("PLAYERONE");
        await _page.GotoAsync("/Login");
        await _page.EvaluateAsync(
            "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
            player.ToString());
        await _page.GotoAsync("/Mix/Set?mix=Phoenix&redirectUrl=" + Uri.EscapeDataString("/LifeCalculator"));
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
