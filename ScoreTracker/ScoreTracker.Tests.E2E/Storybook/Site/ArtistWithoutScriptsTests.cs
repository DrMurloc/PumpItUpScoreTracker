using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class ArtistWithoutScriptsTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [Trait("Verifies", "ARTIST-009")]
    [InlineData(Engine.Chrome)]
    public async Task AllTheirSongsShowAndNothingAsksForMore(Engine engine)
    {
        var page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { JavaScriptEnabled = false }, _ => { });
        await StorybookFixture.OpenWithItsFilesAsync(page, () => page.GotoAsync("/Lab/SongArtist?Show=All"));

        await Expect(page.Locator(".piu-songcard:visible")).ToHaveCountAsync(60);
        await Expect(page.Locator(".piu-more:visible")).ToHaveCountAsync(0);
        await page.CloseAsync();
    }
}
