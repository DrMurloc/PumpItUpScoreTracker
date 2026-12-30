using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class RecapWithoutScriptsTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [Trait("Verifies", "DECK-016")]
    [Trait("Verifies", "Y26-021")]
    [Trait("Verifies", "Y26-024")]
    [InlineData(Engine.Chrome)]
    public async Task TheSlidesStandFinishedOneUnderTheOtherAndTheMachineTurnsWithALamp(Engine engine)
    {
        var page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { JavaScriptEnabled = false, ViewportSize = new ViewportSize { Width = 390, Height = 844 } }, _ => { });
        await StorybookFixture.OpenWithItsFilesAsync(page, () => page.GotoAsync("/Lab/Recap"));

        Assert.Equal(0, await page.EvaluateAsync<int>("document.getAnimations().length"));
        Assert.Equal(["opening", "people", "places", "numbers", "set", "ending"], await page.EvaluateAsync<string[]>("""
            () => [...document.querySelectorAll('.s')].filter((slide, i, all) => slide.clientHeight > 0 && (i === 0 || slide.offsetTop >= all[i - 1].offsetTop + all[i - 1].offsetHeight - 1)).map(slide => slide.dataset.s)
            """));
        await page.Locator(".numbers .lps label").Nth(1).ClickAsync();
        await Expect(page.Locator(".numbers .two")).ToBeVisibleAsync();
        await Expect(page.Locator(".numbers .one")).ToBeHiddenAsync();
        Assert.Equal(await page.Locator(".set .st").CountAsync(), await page.EvaluateAsync<int>("""
            () => {
              const set = document.querySelector('.set'); set.style.contentVisibility = 'visible';
              const steps = [...set.querySelectorAll('.st')].map(step => step.querySelector('.c > span').getBoundingClientRect()), slide = set.getBoundingClientRect();
              return steps.filter((step, i) => step.height > 10 && step.right <= innerWidth + 1 && step.bottom <= slide.bottom && (i === 0 || step.top >= steps[i - 1].bottom)).length;
            }
            """));
        await page.CloseAsync();
    }
}
