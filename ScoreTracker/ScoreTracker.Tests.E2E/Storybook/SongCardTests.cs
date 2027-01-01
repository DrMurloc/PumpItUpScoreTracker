using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class SongCardTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnTheArtistsNameOpensTheSongAndSoDoTheBubblesOfARow(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/SongCard", 1280, engine);

        Assert.Equal(["a.name"], await PressedAtAsync(page.Locator(".piu-songcard > .who > .by:not(:has(a), .live *)")));
        Assert.Equal(["a.name"], await PressedAtAsync(page.Locator(".piu-songrow > .who > .by, .piu-songrow .pair")));
        Assert.Equal(["a.piu-link"], await PressedAtAsync(page.Locator(".piu-songcard > .who > .by > a")));
    }

    private static Task<string[]> PressedAtAsync(ILocator parts) => parts.EvaluateAllAsync<string[]>("""
        parts => [...new Set(parts.map(part => { part.scrollIntoView({ block: 'center', behavior: 'instant' });
          const { left, top, width, height } = part.getBoundingClientRect(), at = document.elementFromPoint(left + width / 2, top + height / 2); return `${at.localName}.${at.classList[0]}`; }))]
        """);
}
