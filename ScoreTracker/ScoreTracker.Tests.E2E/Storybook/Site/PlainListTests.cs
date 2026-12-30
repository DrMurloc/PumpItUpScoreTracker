using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class PlainListTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WhatShows = """
        window.seen = [];
        (function look() {
          const shows = what => !!document.querySelector(what)?.getClientRects().length;
          if (document.querySelector('[data-plain-list]')) {
            const now = [shows('[data-plain-list]') && 'plain', shows('#waiting') && 'waiting', shows('.read') && 'list'].filter(Boolean).join('+') || 'nothing';
            if (seen.at(-1) !== now) seen.push(now);
          }
          requestAnimationFrame(look);
        })();
        """;

    private ILocator Plain => Page.Locator("[data-plain-list]");

    private ILocator Live => Page.Locator(".live");

    private ILocator Reading => Page.Locator("[data-plain-list][data-reading]");

    private Task ScrollToAsync(int down) => Page.EvaluateAsync("down => scrollTo(0, down)", down);

    private async Task OpenAndReadAsync(string page, Engine engine)
    {
        Server.Waits();
        await OpenAsync(page, engine, before: opened => opened.AddInitScriptAsync(WhatShows));
        await Expect(Plain).ToBeVisibleAsync();
        Server.Answers();
        await Page.WaitForFunctionAsync("seen.at(-1) === 'list'");
    }

    private Task<string[]> SeenAsync() => Page.EvaluateAsync<string[]>("window.seen");

    [Theory]
    [Trait("Verifies", "MIXDIFF-016")]
    [Trait("Verifies", "CHARTS-025")]
    [Trait("Verifies", "TIERS-028")]
    [InlineData(Engine.Chrome, "LivePlainList")]
    [InlineData(Engine.Chrome, "LivePlainListOfTiers")]
    [InlineData(Engine.Chrome, "LivePlainListOfMixChanges")]
    public async Task ThePageTakesThePlainListsPlaceWithNothingInBetween(Engine engine, string page)
    {
        await OpenAndReadAsync(page, engine);
        await FramesAsync(2);
        Assert.Equal(["plain", "list"], await SeenAsync());
    }

    [Theory]
    [Trait("Verifies", "CHARTS-025")]
    [Trait("Verifies", "TIERS-028")]
    [InlineData(Engine.Chrome, "LivePlainList")]
    [InlineData(Engine.Chrome, "LivePlainListOfTiers")]
    [InlineData(Engine.Chrome, "LivePlainListOfMixChanges")]
    public async Task OnceGoneItStaysAwayAlsoWhileAResumedPageReadsAgain(Engine engine, string page)
    {
        await OpenAndReadAsync(page, engine);
        await Page.EvaluateAsync("Blazor.pauseCircuit()");
        Server.Waits();
        await Page.EvaluateAsync("Blazor.resumeCircuit()");
        await Page.WaitForFunctionAsync("seen.at(-1) !== 'list'");
        Server.Answers();
        await Page.WaitForFunctionAsync("seen.at(-1) === 'list'");
        Assert.DoesNotContain("plain", (await SeenAsync()).Skip(1).SelectMany(shown => shown.Split('+')));
    }

    [Theory]
    [Trait("Verifies", "MIXDIFF-016")]
    [Trait("Verifies", "TIERS-028")]
    [InlineData(Engine.Chrome, "LivePlainList")]
    [InlineData(Engine.Chrome, "LivePlainListOfTiers")]
    [InlineData(Engine.Chrome, "LivePlainListOfMixChanges")]
    [InlineData(Engine.Safari, "LivePlainList")]
    public async Task SomeoneReadingItKeepsItUntilTheyAreBackAtItsTopAndAReloadStartsThere(Engine engine, string page)
    {
        Server.Waits();
        await OpenAsync(page, engine, true);
        await ScrollToAsync(300);
        await Expect(Reading).ToBeVisibleAsync();
        var row = Plain.Locator("li").Nth(PlainLists.Songs / 2);
        var before = (await row.BoundingBoxAsync())!.Y;

        Server.Answers();
        await Expect(Page.Locator("[data-island-ready]")).ToHaveCountAsync(1);
        await FramesAsync(2);
        await Expect(Live).ToBeHiddenAsync();
        Assert.Equal(before, (await row.BoundingBoxAsync())!.Y, 1.0);
        await ScrollToAsync(100_000);
        await Expect(Plain.Locator("li").Last).ToBeInViewportAsync();
        await Expect(Live).ToBeHiddenAsync();

        await ScrollToAsync(0);
        await Expect(Live).ToBeVisibleAsync();
        await Expect(Plain).ToBeHiddenAsync();

        await ScrollToAsync(300);
        Assert.Equal(300, await Page.EvaluateAsync<int>("Math.round(scrollY)"));
        await Page.ReloadAsync();
        await Expect(Live).ToBeVisibleAsync();
        await FramesAsync(5);
        Assert.Equal(0, await Page.EvaluateAsync<int>("Math.round(scrollY)"));
    }

    [Theory]
    [Trait("Verifies", "CHARTS-025")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    public async Task AReaderWhoGetsToItsEndGetsTheLiveOneAndKeepsTheirPlace(Engine engine, bool isThereBeforeTheLiveOneIs)
    {
        Server.Waits();
        await OpenAsync("LivePlainListToTheEnd", engine, true);
        if (!isThereBeforeTheLiveOneIs)
        {
            await ScrollToAsync(300);
            await Expect(Reading).ToBeVisibleAsync();
            Server.Answers();
            await Expect(Page.Locator("[data-island-ready]")).ToHaveCountAsync(1);
            await FramesAsync(2);
            await Expect(Live).ToBeHiddenAsync();
        }

        var (href, top) = await ScrollToItsEndAsync();
        if (isThereBeforeTheLiveOneIs)
        {
            await FramesAsync(2);
            await Expect(Plain).ToBeVisibleAsync();
            Server.Answers();
        }

        await Expect(Plain).ToBeHiddenAsync();
        await Expect(Page.Locator("#pager")).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("([href, top]) => Math.abs(document.querySelector(`.live a[href='${href}']`).closest('li').getBoundingClientRect().top - top) < 10", new[] { href, top });
    }

    private async Task<(string Href, string Top)> ScrollToItsEndAsync()
    {
        var place = await Page.EvaluateAsync<string[]>("""
            () => {
              scrollTo(0, document.documentElement.scrollHeight);
              const bar = document.querySelector('[data-panel=bar]').getBoundingClientRect().bottom, row = [...document.querySelectorAll('[data-plain-list] li')].find(each => each.getBoundingClientRect().top >= bar);
              return [row.querySelector('a').getAttribute('href'), `${row.getBoundingClientRect().top}`];
            }
            """);
        return (place[0], place[1]);
    }
}
