using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class BarTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [Trait("Verifies", "STORY-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherMixRecolorsThePageIsRememberedAndIsNobodyElsesBusiness(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Button", engine: engine);
        await Expect(page.Locator(".live[aria-busy]")).ToHaveCountAsync(0);
        var green = await GroundAsync(page);
        var cookies = (await page.Context.CookiesAsync()).Select(cookie => cookie.Name);
        var asked = new List<string>();
        page.Request += (_, request) => asked.Add(request.Url);

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "RISE", Exact = true }).ClickAsync();

        var grey = await GroundAsync(page);
        Assert.NotEqual(green, grey);
        Assert.Empty(asked);
        Assert.Equal(cookies, (await page.Context.CookiesAsync()).Select(cookie => cookie.Name));

        await page.AddInitScriptAsync("new MutationObserver((_, watch) => { if (!document.body) return; window.firstMix = document.documentElement.dataset.mix; watch.disconnect(); }).observe(document, { childList: true, subtree: true })");
        await page.GotoAsync("/Components/Text");
        Assert.Equal("rise", await page.EvaluateAsync<string>("window.firstMix"));
        Assert.Equal(grey, await GroundAsync(page));
        await Expect(page.Locator(".seg-mix [aria-pressed=true]")).ToHaveTextAsync("RISE");
    }

    [Theory]
    [Trait("Verifies", "STORY-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AsWideAsAPhoneIsTheRoomOfAnExampleAndNotTheWindow(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/ListRow", engine: engine);
        var around = await WidthOfAsync(page, "main");
        var padding = await PaddingAsync(page);

        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Tablet, 768" }).ClickAsync();
        Assert.Equal("768px", await page.EvaluateAsync<string>("getComputedStyle(document.querySelector('.ex-stage')).maxWidth.replace('none', '')"));
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Phone, 390" }).ClickAsync();

        await page.WaitForFunctionAsync("[...document.querySelectorAll('.ex-stage')].every(stage => stage.getBoundingClientRect().width <= 390)");
        Assert.Equal(around, await WidthOfAsync(page, "main"));
        Assert.True(await PaddingAsync(page) < padding);

        await page.GotoAsync("/Components/Loading");
        Assert.True(await WidthOfAsync(page, ".ex-stage") <= 390);
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Full width" }).ClickAsync();
        await page.WaitForFunctionAsync("document.querySelector('.ex-stage').getBoundingClientRect().width > 600");
    }

    [Theory]
    [Trait("Verifies", "STORY-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LongWordsShowOnEveryPageUntilTheyAreTurnedOff(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/Panel", engine: engine);
        var heading = page.Locator("#waiting-and-nothing .piu-panel h2").First;
        await Expect(heading).ToHaveTextAsync("Peers");

        await TurnAsync(page, "Long words");

        await Expect(heading).Not.ToHaveTextAsync("Peers");
        await Expect(page.Locator("#hard-btn b")).ToHaveTextAsync("1");

        await page.GotoAsync("/Components/Text");
        var ladder = page.Locator(".pg-ladder");
        await Expect(page.Locator("#hard-btn b")).ToHaveTextAsync("1");
        await Expect(ladder).ToContainTextAsync("Cleaner - SHORT CUT -");
        await Expect(ladder).ToContainTextAsync("986,593");
        await Expect(ladder).Not.ToContainTextAsync("Where you gain");

        await TurnAsync(page, "Long words");

        await Expect(ladder).ToContainTextAsync("Where you gain");
        await Expect(page.Locator("#hard-btn b")).ToBeHiddenAsync();
    }

    private static async Task TurnAsync(IPage page, string hardCase)
    {
        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Hard cases" }).ClickAsync();
        await page.Locator("#hard label").Filter(new LocatorFilterOptions { HasText = hardCase }).ClickAsync();
        await page.Keyboard.PressAsync("Escape");
        await Expect(page.Locator("#hard")).ToBeHiddenAsync();
    }

    private static Task<string> GroundAsync(IPage page) => page.EvaluateAsync<string>("getComputedStyle(document.body).backgroundColor");

    private static Task<double> WidthOfAsync(IPage page, string part) => page.EvaluateAsync<double>("part => document.querySelector(part).getBoundingClientRect().width", part);

    private static Task<double> PaddingAsync(IPage page) => page.EvaluateAsync<double>("parseFloat(getComputedStyle(document.querySelector('.ex .piu-panel > .part')).paddingLeft)");
}
