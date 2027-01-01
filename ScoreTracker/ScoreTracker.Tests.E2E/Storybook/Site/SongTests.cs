using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class SongTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WhatLiesOverWhat = """
        () => { const boxes = [...document.querySelectorAll('.piu-songtrails .chart')].map(row => [...row.querySelectorAll('.who > small, .then, .me > b')].map(word => { const range = document.createRange(); range.selectNodeContents(word); const { left, right, top, bottom, width } = range.getBoundingClientRect(); return { said: word.textContent, left, right, top, bottom, width }; }).filter(word => word.width > 0));
          return boxes.flatMap(row => row.flatMap((one, at) => row.slice(at + 1).filter(other => Math.min(one.right, other.right) - Math.max(one.left, other.left) > 0 && Math.min(one.bottom, other.bottom) - Math.max(one.top, other.top) > 2).map(other => `${one.said} over ${other.said}`))); }
        """;

    [Theory]
    [Trait("Verifies", "MIXKIT-002")]
    [Trait("Verifies", "MIXKIT-005")]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Chrome, 960)]
    [InlineData(Engine.Chrome, 750)]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Chrome, 360)]
    [InlineData(Engine.Safari, 1280)]
    [InlineData(Engine.Safari, 390)]
    public async Task NoOldLevelsNameLiesOverTheStepArtistAndNoScoreOverTheNextOne(Engine engine, int width)
    {
        await OpenAsync("OldSongs", engine, before: page => page.SetViewportSizeAsync(width, 900));
        await Page.EvaluateAsync("document.fonts.ready.then(() => 0)");

        Assert.Empty(await Page.EvaluateAsync<string[]>(WhatLiesOverWhat));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-024")]
    [Trait("Verifies", "SONGPAGE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AfterASaveTheDrawingAloneIsDrawnAgainFromThePageAsItStandsNow(Engine engine)
    {
        await OpenAsync("Song", engine);
        var rows = await Page.Locator(".piu-songtrails .chart").CountAsync();
        await Page.EvaluateAsync("scrollTo({ top: 300, behavior: 'instant' }); document.querySelector('.sp-hero').dataset.still = 'here';");
        await Page.RouteAsync("**/Lab/Song*", async route =>
        {
            var answer = await route.FetchAsync();
            await route.FulfillAsync(new RouteFulfillOptions { Response = answer, Body = Regex.Replace(await answer.TextAsync(), "<[^>]*data-sp-yours[^>]*>", "$0<b id=\"anew\" style=\"position:absolute\">980,000</b>") });
        });

        await Page.EvaluateAsync("import(new URL('/js/song-page.js', location.href)).then(page => page.drawYoursAgain())");

        await Expect(Page.Locator("[data-sp-yours] #anew")).ToHaveTextAsync("980,000");
        await Expect(Page.Locator(".piu-songtrails .chart")).ToHaveCountAsync(rows);
        await Expect(Page.Locator("[data-still]")).ToHaveCountAsync(1);
        Assert.Equal(300, Math.Round(await Page.EvaluateAsync<double>("scrollY")));
    }
}
