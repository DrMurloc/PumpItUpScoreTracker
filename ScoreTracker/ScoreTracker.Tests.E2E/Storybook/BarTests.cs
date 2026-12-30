using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class BarTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Fact]
    [Trait("Verifies", "STORY-010")]
    [Trait("Verifies", "STORY-011")]
    [Trait("Verifies", "STORY-012")]
    public async Task AnotherMixAPhonesRoomAndLongWordsHoldOnEveryPageUntilTheyAreTurnedOffAndAreNobodyElsesBusiness()
    {
        var page = await storybook.OpenAsync("/Components/Text");
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        var (green, around) = (await GroundAsync(page), await WidthOfAsync(page, "main"));
        var cookies = (await page.Context.CookiesAsync()).Select(cookie => cookie.Name);
        var asked = new List<string>();
        page.Request += (_, request) => asked.Add(request.Url);

        await Button("RISE").ClickAsync();
        await Button("Phone, 390").ClickAsync();
        await page.WaitForFunctionAsync("[...document.querySelectorAll('.ex-stage')].every(stage => stage.getBoundingClientRect().width <= 390)");
        await TurnLongWordsAsync();

        var grey = await GroundAsync(page);
        Assert.NotEqual(green, grey);
        Assert.Equal(around, await WidthOfAsync(page, "main"));
        await Expect(page.Locator("#hard-btn b")).ToHaveTextAsync("1");
        Assert.Empty(asked);
        Assert.Equal(cookies, (await page.Context.CookiesAsync()).Select(cookie => cookie.Name));

        await page.AddInitScriptAsync("new MutationObserver((_, watch) => { if (!document.body) return; window.firstMix = document.documentElement.dataset.mix; watch.disconnect(); }).observe(document, { childList: true, subtree: true })");
        await page.GotoAsync("/Components/Panel");
        var heading = page.Locator("#waiting-and-nothing .piu-panel h2").First;
        Assert.Equal("rise", await page.EvaluateAsync<string>("window.firstMix"));
        Assert.Equal(grey, await GroundAsync(page));
        await Expect(page.Locator(".seg-mix [aria-pressed=true]")).ToHaveTextAsync("RISE");
        Assert.True(await WidthOfAsync(page, ".ex-stage") <= 390);
        await Expect(heading).Not.ToHaveTextAsync("Peers");

        await Button("Full width").ClickAsync();
        await TurnLongWordsAsync();
        await page.WaitForFunctionAsync("document.querySelector('.ex-stage').getBoundingClientRect().width > 390");
        await Expect(heading).ToHaveTextAsync("Peers");
        await Expect(page.Locator("#hard-btn b")).ToBeHiddenAsync();
        return;

        ILocator Button(string name) => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = name, Exact = true });

        async Task TurnLongWordsAsync()
        {
            await Button("Hard cases").ClickAsync();
            await page.Locator("#hard label").Filter(new LocatorFilterOptions { HasText = "Long words" }).ClickAsync();
            await page.Keyboard.PressAsync("Escape");
            await Expect(page.Locator("#hard")).ToBeHiddenAsync();
        }
    }

    private static Task<string> GroundAsync(IPage page) => page.EvaluateAsync<string>("getComputedStyle(document.body).backgroundColor");

    private static Task<double> WidthOfAsync(IPage page, string part) => page.EvaluateAsync<double>("part => document.querySelector(part).getBoundingClientRect().width", part);
}
