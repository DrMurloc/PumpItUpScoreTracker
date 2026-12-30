using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class RecapSheetTests(StorybookFixture storybook) : RecapTest(storybook)
{
    private ILocator TheBoard => Sheet.Locator(".open:visible h3");

    private ILocator Rest => Sheet.Locator("[data-list]").Locator("button, p");

    [Theory]
    [Trait("Verifies", "DECK-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APageBehindASlideCoversTheScreenAndClosesThreeWaysToTheSlideItCameFrom(Engine engine)
    {
        await OpenRecapAsync(engine, width: 390, height: 844, before: FromAnotherPageAsync);
        await GoToAsync(People);

        foreach (var closes in new Func<Task>[] { () => Sheet.Locator(".x").ClickAsync(), () => Page.Keyboard.PressAsync("Escape"), () => Page.GoBackAsync() })
        {
            await DoorOf(People).ClickAsync();
            await Page.WaitForFunctionAsync("""
                () => {
                  const { left, top, width, height } = document.querySelector('dialog')?.getBoundingClientRect() ?? {};
                  return left === 0 && Math.abs(top) < 1 && width >= innerWidth && Math.abs(height - innerHeight) < 1;
                }
                """);
            await Page.Keyboard.PressAsync("ArrowDown");
            await closes();
            await Expect(Sheet).ToHaveCountAsync(0);
            await ExpectSlideAsync(People);
            await Page.WaitForFunctionAsync("!history.state?.sheets?.length");
            await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Recap/");
        }

        await Expect(Page.Locator(".people .wall li")).ToHaveClassAsync("lit");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "DECK-018")]
    [Trait("Verifies", "DECK-030")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TwoPagesDeepAReloadKeepsBothAlsoOneThatHasToBeAskedForAndBackLeadsOutOneAtATime(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(People);
        await DoorOf(People).ClickAsync();
        await Rest.Filter(new LocatorFilterOptions { HasText = "WREN" }).ClickAsync();
        await ExpectWrensPageAsync();

        await Page.ReloadAsync();
        await ExpectWrensPageAsync();
        await Expect(Sheet).ToHaveCountAsync(2);
        await Page.GoBackAsync();
        await Expect(Sheet).ToHaveCountAsync(1);
        await Expect(SheetCalled("People")).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await Expect(Sheet).ToHaveCountAsync(0);
        await ExpectSlideAsync(People);

        async Task ExpectWrensPageAsync()
        {
            await Expect(SheetCalled("WREN")).ToBeVisibleAsync();
            await Expect(SheetCalled("WREN").Locator(".badge")).ToHaveTextAsync(["Pump Mashter 49 of 718", "Pump Mashter"]);
        }
    }

    [Theory]
    [Trait("Verifies", "DECK-018")]
    [InlineData(Engine.Chrome)]
    public async Task TheBoardsOpenOnTheKindTheDoorNamesAlsoAfterAReloadAndAnotherBoardOpensWhereItIsChosen(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(Places);

        await DoorOf(Places).ClickAsync();
        await Expect(TheBoard).ToHaveTextAsync("Days");
        await Page.ReloadAsync();
        await Expect(TheBoard).ToHaveTextAsync("Days");
        await Sheet.Locator("label.line:visible").Filter(new LocatorFilterOptions { HasText = "Steps" }).ClickAsync();
        await Expect(TheBoard).ToHaveTextAsync("Steps");
        await Sheet.Locator(".x").ClickAsync();
        await Expect(Sheet).ToHaveCountAsync(0);
        await ExpectSlideAsync(Places);
    }

    [Theory]
    [Trait("Verifies", "DECK-030")]
    [InlineData(Engine.Chrome)]
    public async Task WhatAListLeavesOutComesWhereItStandsTheKeyboardGoesOnThereAndSomebodyFromItOpensLikeAnybody(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(People);
        await DoorOf(People).ClickAsync();
        await Expect(Rest).ToHaveTextAsync(["KESTREL", "WREN", "and 2 more"]);
        await StillAsync(Sheet);
        await Rest.Last.FocusAsync();
        await Page.EvaluateAsync("() => { const list = document.querySelector('dialog [data-list]'); list.scrollIntoView({ block: 'center', behavior: 'instant' }); window.stoodAt = list.getBoundingClientRect().top; }");

        await Page.Keyboard.PressAsync("Enter");
        await ExpectEverybodyAsync();
        Assert.Equal(await Page.EvaluateAsync<double>("window.stoodAt"), await Page.EvaluateAsync<double>("document.querySelector('dialog [data-list]').getBoundingClientRect().top"));
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Rest.Filter(new LocatorFilterOptions { HasText = "DUNLIN" })).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Enter");
        await Expect(SheetCalled("DUNLIN")).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await Expect(Sheet).ToHaveCountAsync(1);
        await ExpectEverybodyAsync();

        Task ExpectEverybodyAsync() => Expect(Rest).ToHaveTextAsync(["KESTREL", "WREN", "and 2 more", "DUNLIN", "LINNET"]);
    }

    [Theory]
    [Trait("Verifies", "DECK-030")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutAnAnswerTheButtonStaysAndWorksTheNextTime(Engine engine)
    {
        await OpenRecapAsync(engine);
        await GoToAsync(People);
        await DoorOf(People).ClickAsync();
        await Page.Context.SetOfflineAsync(true);
        await Rest.Last.ClickAsync();
        await Rest.Nth(1).ClickAsync();
        await Expect(Sheet.Locator("[aria-busy]")).ToHaveCountAsync(0);
        await Expect(Rest).ToHaveTextAsync(["KESTREL", "WREN", "and 2 more"]);
        await Expect(Sheet).ToHaveCountAsync(1);

        await Page.Context.SetOfflineAsync(false);
        await Rest.Last.ClickAsync();
        await Expect(Rest).ToHaveCountAsync(5);
        await Rest.Nth(1).ClickAsync();
        await Expect(SheetCalled("WREN")).ToBeVisibleAsync();
    }
}
