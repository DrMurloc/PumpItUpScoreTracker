using Microsoft.Playwright;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class MixChangesTests : IAsyncLifetime
{
    private const string Pair = "/MixChanges/phoenix/phoenix-2";

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public MixChangesTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        for (var i = 0; i < 60; i++)
            await _fixture.Seed.SeedChartOnAnotherMixAsync(
                await _fixture.Seed.SeedPhoenixChartAsync($"Song {i:00}", 20, "Double"), MixEnum.Phoenix2, 21);
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        await _page.SetViewportSizeAsync(390, 844);
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "MIXDIFF-004")]
    [Trait("Verifies", "MIXDIFF-016")]
    public async Task TheTabsTakeTheListsPlaceWithNeitherBothNorNothingOnScreen()
    {
        await _page.AddInitScriptAsync("""
            window.seen = [];
            (function look() {
                const shows = s => !!document.querySelector(s)?.getClientRects().length;
                if (document.querySelector('.mc-lists')) {
                    const now = [shows('.mc-lists') && 'lists', shows('.mc-tabs') && 'tabs'].filter(Boolean).join('+') || 'nothing';
                    if (window.seen.at(-1) !== now) window.seen.push(now);
                }
                requestAnimationFrame(look);
            })();
            """);

        await _page.GotoAsync(Pair);

        await Expect(_page.Locator(".mc-tabs"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".mc-lists")).ToBeHiddenAsync();
        await Expect(_page.Locator(".mc-lookup input")).ToBeVisibleAsync();
        await _page.WaitForFunctionAsync("window.seen.at(-1) === 'tabs'");
        Assert.Equal(new[] { "lists", "tabs" }, await _page.EvaluateAsync<string[]>("window.seen"));
    }

    [Fact]
    [Trait("Verifies", "MIXDIFF-004")]
    [Trait("Verifies", "MIXDIFF-016")]
    public async Task SomeoneReadingTheListKeepsItUntilTheyAreBackAtItsTop()
    {
        var hold = new TaskCompletionSource();
        await _page.RouteAsync("**/_blazor/negotiate**", async route =>
        {
            await hold.Task;
            await route.ContinueAsync();
        });
        await _page.GotoAsync(Pair);
        await _page.EvaluateAsync("window.scrollTo(0, 900)");
        await Expect(_page.Locator(".mc-lists[data-reading]")).ToBeVisibleAsync();
        var row = _page.Locator("a[href='/Charts/phoenix-2/song-30/d21']");
        var before = (await row.BoundingBoxAsync())!.Y;

        hold.SetResult();

        await Expect(_page.Locator("[data-island-ready]"))
            .ToBeAttachedAsync(new LocatorAssertionsToBeAttachedOptions { Timeout = 60_000 });
        await Expect(_page.Locator(".mc-tabs")).ToBeHiddenAsync();
        Assert.Equal(900, await _page.EvaluateAsync<int>("Math.round(window.scrollY)"));
        Assert.Equal(before, (await row.BoundingBoxAsync())!.Y, 1.0);

        await _page.EvaluateAsync("window.scrollTo(0, 0)");

        await Expect(_page.Locator(".mc-tabs")).ToBeVisibleAsync();
        await Expect(_page.Locator(".mc-lists")).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "MIXDIFF-016")]
    public async Task AReloadStartsAtTheTop()
    {
        await _page.GotoAsync(Pair);
        await ShowsTheTabsAtTheTop();

        await _page.EvaluateAsync("window.scrollTo(0, 500)");
        await _page.ReloadAsync();
        await ShowsTheTabsAtTheTop();
    }

    private async Task ShowsTheTabsAtTheTop()
    {
        await Expect(_page.Locator(".mc-tabs"))
            .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });
        Assert.Equal(0, await _page.EvaluateAsync<int>("Math.round(window.scrollY)"));
        Assert.True(await _page.EvaluateAsync<int>("document.documentElement.scrollHeight - window.innerHeight") > 500);
    }
}
