using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class MixWithoutScriptsTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [Trait("Verifies", "MIXPAGE-010")]
    [InlineData(Engine.Chrome)]
    public async Task EveryFolderAndEveryChartShowsAndTheOtherMixesAreLinks(Engine engine)
    {
        var page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { JavaScriptEnabled = false }, _ => { });
        await StorybookFixture.OpenWithItsFilesAsync(page, () => page.GotoAsync("/Lab/Mix"));

        await Expect(page.Locator(".mp-moves .mv:visible")).ToHaveCountAsync(45);
        await Expect(page.Locator(".mp-folder:visible")).ToHaveCountAsync(2);
        await Expect(page.Locator(".mp-others > a:visible")).ToHaveCountAsync(2);
        await Expect(page.Locator(":is(.piu-more, [data-mp-compares]):visible")).ToHaveCountAsync(0);
        await page.CloseAsync();
    }
}
