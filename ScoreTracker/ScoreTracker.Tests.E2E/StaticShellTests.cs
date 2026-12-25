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
    [Trait("Verifies", "SEARCH-001")]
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
    [Trait("Verifies", "SEARCH-001")]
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
