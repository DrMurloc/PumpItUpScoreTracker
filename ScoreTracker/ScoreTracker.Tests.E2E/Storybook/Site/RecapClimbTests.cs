using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class RecapClimbTests(StorybookFixture storybook) : RecapTest(storybook)
{
    private const int TheTitle = -1;
    private const int Things = 115;
    private const string TheOpenOne = "[...document.querySelectorAll('.set .st')].findIndex(step => step.matches('.on') && step.style.getPropertyValue('--o') > .97)";
    private const string TheOpenOneOfItsKind = "[...document.querySelectorAll('.set .st')].filter(step => step.dataset.k === 'badge').findIndex(step => step.matches('.on') && step.style.getPropertyValue('--o') > .97)";
    private const string WhereItSaysYouAre = "Number(document.querySelector('.set .no .p0').textContent) - 1";

    private ILocator Steps => Page.Locator(".set .st");

    private ILocator Badges => Page.Locator(".set .kinds button").Nth(2);

    private Task UntilAsync(string isSo, int step = 0) => Page.WaitForFunctionAsync($"step => {isSo}", step);

    private Task ExpectOpenAsync(int step) => UntilAsync(step == TheTitle
        ? $"{TheOpenOne} === -1 && document.querySelector('.set .run').scrollTop < 1 && !document.querySelector('.set .deep')"
        : $"{TheOpenOne} === step && {WhereItSaysYouAre} === step", step);

    private async Task PressAsync(string key, int leadsTo)
    {
        await Page.Keyboard.PressAsync(key);
        await ExpectOpenAsync(leadsTo);
    }

    private async Task GoToTheEndAsync() => await Page.EvaluateAsync("() => document.querySelector('.set .run').scrollTo({ top: 1e6, behavior: 'instant' })");

    private Task<string> NameOfAsync(int step) => Steps.Nth(step).Locator("strong").EvaluateAsync<string>("name => name.textContent.trim()");

    private Task PressTheThingAsync(int step) => Steps.Nth(step).ClickAsync(new LocatorClickOptions { Position = new Position { X = 60, Y = 20 } });

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [Trait("Verifies", "Y26-021")]
    [InlineData(Engine.Chrome)]
    public async Task KeysGoThroughTheClimbFirstAndLeaveItOnlyAtItsEndsAndWhoHasTheOpenOneSitsInTheLight(Engine engine)
    {
        await OpenRecapAsync(engine, width: 390, height: 844);
        await GoToAsync(TheSet);
        await ExpectOpenAsync(TheTitle);

        await PressAsync("ArrowDown", 0);
        await Expect(Page.Locator(".set .w[data-q] b")).ToHaveTextAsync(["NIGHTJAR"]);
        await PressAsync("ArrowDown", 1);
        await Expect(Page.Locator(".set .w[data-q] b")).ToHaveTextAsync(["NIGHTJAR", "KESTREL"]);
        await Page.Locator(".set .all").ClickAsync(new LocatorClickOptions { Position = new Position { X = 20, Y = 10 } });
        await Expect(SheetCalled("Pump Mashter")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Sheet).ToHaveCountAsync(0);

        await PressAsync("PageDown", 7);
        await PressAsync("ArrowUp", 6);
        await PressAsync("PageUp", 0);
        await PressAsync("PageUp", TheTitle);
        await Page.Keyboard.PressAsync("ArrowUp");
        await ExpectSlideAsync(Numbers);

        await GoToAsync(TheSet);
        await GoToTheEndAsync();
        await ExpectOpenAsync(Things - 1);
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectSlideAsync(Ending);
        await Page.Keyboard.PressAsync("ArrowUp");
        await ExpectSlideAsync(TheSet);
        await ExpectOpenAsync(Things - 1);
    }

    [Theory]
    [Trait("Verifies", "DECK-017")]
    [Trait("Verifies", "Y26-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheClimbHasTheWheelFromItsTitleToItsFirstThingAndGivesItBackOnlyAtItsTop(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(TheSet);
        await Page.Mouse.MoveAsync(900, 400);

        await Page.Mouse.WheelAsync(0, 100);
        await ExpectOpenAsync(0);
        await ExpectSlideAsync(TheSet);
        await Page.Mouse.WheelAsync(0, 200);
        await UntilAsync($"{TheOpenOne} > 0");
        await Page.EvaluateAsync("() => document.querySelector('.set .st').click()");
        await ExpectOpenAsync(0);
        await Page.Mouse.WheelAsync(0, -100);
        await ExpectOpenAsync(TheTitle);
        await ExpectSlideAsync(TheSet);
        await Page.Mouse.WheelAsync(0, -100);
        await ExpectSlideAsync(Numbers);
    }

    [Theory]
    [Trait("Verifies", "DECK-018")]
    [Trait("Verifies", "Y26-021")]
    [InlineData(Engine.Chrome)]
    public async Task APressOpensAThingsPageAndClosingItLeadsToThatThingAlsoAfterAReloadAndOnAFold(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(TheSet);
        await PressAsync("PageDown", 5);

        await PressTheThingAsync(5);
        await Expect(SheetCalled(await NameOfAsync(5))).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await Expect(Sheet).ToHaveCountAsync(0);
        await ExpectOpenAsync(5);

        await PressTheThingAsync(7);
        await Expect(SheetCalled(await NameOfAsync(7))).ToBeVisibleAsync();
        await Page.ReloadAsync();
        await Expect(Sheet).ToBeVisibleAsync();
        await Sheet.Locator(".x").ClickAsync();
        await ExpectSlideAsync(TheSet);
        await ExpectOpenAsync(7);

        await Page.SetViewportSizeAsync(390, 844);
        await ExpectSlideAsync(TheSet);
        await ExpectOpenAsync(7);
        await Page.SetViewportSizeAsync(1280, 800);
        await ExpectOpenAsync(7);

        await Page.Locator(".set .sc").ClickAsync();
        await ExpectOpenAsync(Things / 2);
    }

    [Theory]
    [Trait("Verifies", "DECK-018")]
    [Trait("Verifies", "Y26-021")]
    [InlineData(Engine.Chrome)]
    public async Task APageThatComesOnceTheReaderHasClimbedOnStillLeadsToItsOwnThingAfterAReload(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(TheSet);
        await PressAsync("PageDown", 5);
        Line.Hold();
        await PressTheThingAsync(7);
        await ExpectOpenAsync(7);
        await GoToTheEndAsync();
        await ExpectOpenAsync(Things - 1);
        Line.LetGo();
        await Expect(SheetCalled(await NameOfAsync(7))).ToBeVisibleAsync();

        await Page.ReloadAsync();
        await Expect(Sheet).ToBeVisibleAsync();
        await Sheet.Locator(".x").ClickAsync();
        await ExpectSlideAsync(TheSet);
        await ExpectOpenAsync(7);
    }

    [Theory]
    [Trait("Verifies", "Y26-021")]
    [InlineData(Engine.Chrome)]
    public async Task OneKindAloneIsWhatIsClimbedAndAPageClosesOnTheSameThing(Engine engine)
    {
        await OpenRecapAsync(engine, width: 390, height: 844);
        await GoToAsync(TheSet);
        var badges = await Page.Locator(".set .st[data-k=badge]").CountAsync();

        await Badges.ClickAsync();
        await Expect(Page.Locator(".set .hd p:visible")).ToHaveTextAsync($"Badges: 1 of {badges}");
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectTheBadgeAsync(0);
        await GoToTheEndAsync();
        await ExpectTheBadgeAsync(badges - 1);
        await Page.Keyboard.PressAsync("PageUp");
        await ExpectTheBadgeAsync(badges - 7);
        var open = await Page.EvaluateAsync<int>(TheOpenOne);
        Assert.NotEqual(badges - 7, open);

        await PressTheThingAsync(open);
        await Expect(Sheet).ToBeVisibleAsync();
        await Page.ReloadAsync();
        await Expect(Sheet).ToBeVisibleAsync();
        await Sheet.Locator(".x").ClickAsync();
        await ExpectOpenAsync(open);

        Task ExpectTheBadgeAsync(int badge) => UntilAsync($"{TheOpenOneOfItsKind} === step && {WhereItSaysYouAre} === step", badge);
    }
}
