using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

[Collection("Storybook")]
public sealed class MarksTests(StorybookFixture storybook) : LabTest(storybook)
{
    private static readonly Regex TheSecondOnes = new("/(d22|aa|fg|song-B|face-B|pumbility_22)\\.png$", RegexOptions.None, TimeSpan.FromSeconds(1));

    [Theory]
    [Trait("Verifies", "GAMELIB-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APictureThatDoesNotComeLeavesItsWordsInItsRoomUntilTheNextOneDoes(Engine engine)
    {
        await OpenAsync("LiveMarks", engine, before: page => page.RouteAsync(TheSecondOnes, route => route.AbortAsync()));
        var all = Page.Locator("#marks img");
        var lost = Page.Locator("#marks img[data-lost]");
        await Expect(all).ToHaveCountAsync(7);
        await Page.WaitForFunctionAsync("[...document.querySelectorAll('#marks img')].every(picture => picture.naturalWidth)");
        await Expect(lost).ToHaveCountAsync(0);
        var pictures = await RoomsAsync();
        Assert.All(pictures, room => Assert.StartsWith("a picture ", room));

        await PressAsync("next");
        await Expect(lost).ToHaveCountAsync(7);
        Assert.Equal(pictures.Select(room => room.Replace("a picture ", "words ")), await RoomsAsync());
        Assert.Equal(["D22", "B", "AA", "FG", "AA", "B", "2"], await Page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('#marks img')].map(picture => picture.parentElement.dataset.letter ?? picture.nextElementSibling.dataset.first ?? picture.nextElementSibling.textContent)
            """));

        await PressAsync("next");
        await Expect(lost).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("[...document.querySelectorAll('#marks img')].every(picture => picture.naturalWidth)");
        Assert.Equal(pictures, await RoomsAsync());
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatAPlayEarnedStaysOpenAndMakesRoomWhenItsWordsGetLonger(Engine engine)
    {
        await OpenAsync("LiveMarks", engine);
        await PressAsync("earned");
        var list = Page.Locator(".piu-pop:popover-open ul.piu-earned");
        await Expect(list).ToContainTextAsync("In your PUMBILITY top 50");

        await Page.EvaluateAsync("document.querySelector('#longer').click()");

        await Expect(list).ToContainTextAsync("One of your first passes in this folder");
        Assert.Empty(await WhatKeptItsOldSizeAsync(list));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheNextNameInTheSameRowGetsTheRoomItNeeds(Engine engine)
    {
        await OpenAsync("LiveMarks", engine);
        var names = Page.Locator("#names");
        await Expect(names).ToContainTextAsync("A PLAYER");

        foreach (var next in new[] { "B with many more words in it PLAYER", "C PLAYER" })
        {
            await PressAsync("next");
            await Expect(names).ToContainTextAsync(next);
            Assert.Empty(await WhatKeptItsOldSizeAsync(names));
        }
    }

    private static Task<string[]> WhatKeptItsOldSizeAsync(ILocator drawn) => drawn.EvaluateAsync<string[]>("""
        drawn => {
          const parts = [drawn, ...drawn.querySelectorAll('*')], sizes = () => parts.map(part => { const at = part.getBoundingClientRect(); return `${at.width.toFixed()} by ${at.height.toFixed()}`; });
          const now = sizes(); drawn.style.display = 'none'; drawn.parentElement.getBoundingClientRect(); drawn.style.display = '';
          const afresh = sizes(); return parts.map((part, i) => now[i] === afresh[i] ? '' : `${now[i]}, and ${afresh[i]} drawn afresh: ${part.outerHTML}`).filter(Boolean);
        }
        """);

    private Task<string[]> RoomsAsync() => Page.EvaluateAsync<string[]>("""
        () => [...document.querySelectorAll('#marks img')].map(picture => {
          const isThere = picture.checkVisibility(), words = picture.closest('.piu-face') ?? picture.nextElementSibling, both = isThere && !words.matches('.piu-face') && words.checkVisibility();
          const line = picture.closest('p'), from = line.getBoundingClientRect(), next = line.querySelector(':scope > b').getBoundingClientRect();
          const round = number => (Math.round(number * 10) / 10 + 0).toFixed(1);
          const shows = isThere ? picture : words, at = shows.getBoundingClientRect(), larger = parseFloat(getComputedStyle(shows).scale) || 1, width = at.width / larger, height = at.height / larger;
          return `${both ? 'both' : isThere ? 'a picture' : 'words'} at ${round(at.x + (at.width - width) / 2 - from.x)}, ${round(at.y + (at.height - height) / 2 - from.y)}, ${round(width)} by ${round(height)}, with more at ${round(next.x - from.x)}, ${round(next.y - from.y)}`;
        })
        """);
}
