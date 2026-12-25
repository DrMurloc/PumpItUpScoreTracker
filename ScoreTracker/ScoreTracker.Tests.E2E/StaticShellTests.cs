using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using Xunit.Abstractions;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class StaticShellTests : IAsyncLifetime
{
    private static readonly string[] SeamFaults =
    {
        "MudPopoverProvider",
        "component operations",
        "Cannot send data"
    };

    private readonly E2EAppFixture _fixture;
    private readonly ITestOutputHelper _output;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public StaticShellTests(E2EAppFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await _fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _browser = await _fixture.NewBrowserContextAsync(MixEnum.Phoenix);
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "NAV-001")]
    [Trait("Verifies", "PAGE-001")]
    public async Task TheNavAndTitleAreInTheHtmlBeforeAnyCircuit()
    {
        var response = await _page.APIRequest.GetAsync($"{_fixture.BaseUrl}/TierLists");
        var html = await response.TextAsync();

        Assert.Contains("shell-appbar", html);
        Assert.Contains("bottom-nav", html);
        Assert.Contains("<title>", html);
        Assert.DoesNotContain("var(--mud-", html);
    }

    [Fact]
    public async Task TheSearchIslandOpensItsPopover()
    {
        var watch = new PageErrorWatch(_page, _output);

        await _page.GotoAsync("/TierLists");

        var search = _page.Locator("header .appbar-search input");
        await Expect(search).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

        await search.ClickAsync();
        await search.PressSequentiallyAsync("Conflict", new LocatorPressSequentiallyOptions { Delay = 60 });

        await Expect(_page.Locator(".mud-popover-open").First)
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 30_000 });
        await Expect(_page.Locator(".mud-popover-open").GetByText("Conflict").First).ToBeVisibleAsync();

        watch.AssertNoSeamFault();
    }

    [Fact]
    [Trait("Verifies", "NAV-015")]
    public async Task TheMobileSearchSheetOpensFocusedOnItsField()
    {
        var watch = new PageErrorWatch(_page, _output);

        await _page.SetViewportSizeAsync(390, 844);
        await _page.GotoAsync("/TierLists");

        var field = _page.Locator("[data-search-sheet] input");
        await Expect(field).ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 60_000 });

        await _page.Locator("[data-search-btn]").ClickAsync();

        await Expect(_page.Locator("[data-search-sheet]")).ToHaveClassAsync(new Regex(@"\bopen\b"));
        await Expect(field).ToBeFocusedAsync();
        watch.AssertNoSeamFault();
    }

    public static readonly TheoryData<string, string> StaticPagesAndTheirTabs = new()
    {
        { "/Charts/phoenix/conflict/s20", "Conflict S20 | PIU Scores" },
        { "/Charts", "Song List and Charts — Phoenix | PIU Scores" },
        { "/TierLists", "PIU Tier List" },
        { "/TierLists/Single/20", "S20 Tier List — Phoenix | PIU Scores" },
        { "/WeeklyCharts", "Weekly Charts | PIU Scores" },
        { "/MixChanges", "Mix Changes" },
        { "/PumbilityCalculator", "PUMBILITY Calculator — Phoenix | PIU Scores" },
        { "/PhoenixCalculator", "Phoenix Score Calculator — Phoenix | PIU Scores" },
        { "/MarchOfMurlocs", "PIU Scores" },
        { "/MarchOfMurlocs/Rules", "March of Murlocs · How March of Murlocs works | PIU Scores" },
        { "/Leaderboards", "Overview · PIU Scores Leaderboards" },
        { "/Leaderboards/Rankings", "Rankings · PIU Scores Leaderboards" },
        { "/Leaderboards/Challenges", "Weekly & Daily · PIU Scores Leaderboards" },
        { "/Leaderboards/Numbers", "By the Numbers · PIU Scores Leaderboards" },
        { "/Leaderboards/Numbers/TimePlayed", "By the Numbers · PIU Scores Leaderboards" },
        { "/Leaderboards/HowItsCounted", "How It's Counted · PIU Scores Leaderboards" },
        { "/not-found", "PIU Scores" },
        { "/this-route-does-not-exist", "PIU Scores" }
    };

    [Theory]
    [MemberData(nameof(StaticPagesAndTheirTabs))]
    [Trait("Verifies", "PAGE-007")]
    public async Task APageThatResumesKeepsItsTabsTitle(string address, string title)
    {
        await _fixture.Seed.SeedToggleAsync("Leaderboards", "Live");
        await _fixture.Seed.SeedNumberAsync(await _fixture.Seed.SeedUserAsync("PLAYERONE"), "TimePlayed", 5_400);
        await _page.AddInitScriptAsync("""
            addEventListener('DOMContentLoaded', () => document.querySelector('head > title').dataset.first = '');
            """);
        await _page.GotoAsync(address);
        await Expect(_page.Locator("title[data-first]"))
            .ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveTitleAsync(title, new PageAssertionsToHaveTitleOptions { Timeout = 60_000 });

        await _page.EvaluateAsync("""
            new Promise(settled => {
                let quiet = setTimeout(settled, 500);
                new MutationObserver(() => {
                    clearTimeout(quiet);
                    quiet = setTimeout(settled, 500);
                }).observe(document, { subtree: true, childList: true, attributes: true, characterData: true });
            })
            """);

        await _page.EvaluateAsync("document.querySelector('head > title').dataset.beforeThePause = ''");
        Assert.True(await _page.EvaluateAsync<bool>("Blazor.pauseCircuit()"), "the page was not paused");
        Assert.True(await _page.EvaluateAsync<bool>("Blazor.resumeCircuit()"), "the page did not resume");

        await Expect(_page.Locator("title[data-before-the-pause]"))
            .ToHaveCountAsync(0, new LocatorAssertionsToHaveCountOptions { Timeout = 60_000 });
        await Expect(_page).ToHaveTitleAsync(title, new PageAssertionsToHaveTitleOptions { Timeout = 60_000 });
    }

    private sealed class PageErrorWatch
    {
        private readonly ConcurrentQueue<string> _seen = new();
        private readonly ITestOutputHelper _output;

        public PageErrorWatch(IPage page, ITestOutputHelper output)
        {
            _output = output;
            page.PageError += (_, error) => _seen.Enqueue("PAGEERROR " + error);
            page.Console += (_, message) =>
            {
                if (message.Type == "error") _seen.Enqueue("CONSOLE " + message.Text);
            };
        }

        public void AssertNoSeamFault()
        {
            var seen = _seen.ToArray();
            foreach (var entry in seen) _output.WriteLine(entry);

            var faults = seen
                .Where(e => SeamFaults.Any(f => e.Contains(f, StringComparison.OrdinalIgnoreCase)))
                .ToArray();

            Assert.True(faults.Length == 0,
                "The island could not reach its Mud providers:\n\n"
                + string.Join("\n\n", faults)
                + "\n\nEverything the page reported:\n"
                + string.Join("\n", seen));
        }
    }
}
