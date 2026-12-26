using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class SaveTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Bar => Box("bar");

    private ILocator Name => Page.Locator("#name input");

    private ILocator Cards => Page.Locator("#cards input");

    private ILocator Saved => Box("page-saved");

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALinkIsHeldUntilTheReaderHasAnswered(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await PressAsync("away");
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
        await Page.GotoAsync("/Lab/LiveForms");
        await ChangeTheNameAsync();

        await PressAsync("away");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        await Expect(Bar.Locator(".ask > b")).ToHaveTextAsync("Leave without saving 1 change?");
        await Expect(Button("Stay")).ToBeFocusedAsync();
        await TicksAsync(2);
        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "changed");
        await Expect(Box("away")).ToBeFocusedAsync();
        await Expect(Name).ToHaveValueAsync("Score Bot 2");

        await PressAsync("down");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "changed");
        await PressAsync("away");
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackIsHeldTooAndLeaveGoesWhereItWouldHaveGone(Engine engine)
    {
        await OpenAsync("LiveForms", engine, before: FromAnotherPageAsync);
        await ChangeTheNameAsync();

        await BackAsync();
        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        await Button("Stay").ClickAsync();
        await Expect(Bar).ToHaveAttributeAsync("data-state", "changed");
        await BackAsync();
        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnceItIsSavedOneBackLeavesThePage(Engine engine)
    {
        await OpenAsync("LiveForms", engine, before: FromAnotherPageAsync);
        await ChangeTheNameAsync();
        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Saved).ToHaveTextAsync("Score Bot 2, 7, True, saved 1");
        await Expect(Bar.Locator(".in")).ToBeHiddenAsync();

        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LeavingByTheBrowserItselfBringsUpItsOwnQuestionOnlyWhileSomethingWaits(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        var asked = new List<string>();
        Page.Dialog += async (_, dialog) =>
        {
            asked.Add(dialog.Type);
            await dialog.DismissAsync();
        };
        await Name.ClickAsync();
        await ChangeTheNameAsync();

        await Page.EvaluateAsync("() => { setTimeout(() => { location.href = '/Lab/Plain'; }); }");
        await TicksAsync(3);
        Assert.Equal(["beforeunload"], asked);
        await Expect(Name).ToHaveValueAsync("Score Bot 2");
        await Bar.Locator("[data-undo]").ClickAsync();
        await Expect(Name).ToHaveValueAsync("Score Bot");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
        await PressAsync("away");
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
        Assert.Single(asked);
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task InADialogTheQuestionIsInTheDialog(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await ChangeTheNameAsync();
        await OpenDialogAsync("more");

        await PressAsync("inside");
        var question = Page.Locator("#more [data-copied]");
        await Expect(question.Locator(".ask")).ToBeVisibleAsync();
        await Expect(question.Locator("[data-stay]")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(question).ToHaveCountAsync(0);
        await ExpectOpenAsync("more");
        await Expect(Box("inside")).ToBeFocusedAsync();

        await PressAsync("inside");
        await question.Locator("[data-go]").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenTheServerWantsToGoItAsksTheSameWay(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await ChangeTheNameAsync();

        await PressAsync("go");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        await Button("Stay").ClickAsync();
        await Expect(Bar).ToHaveAttributeAsync("data-state", "changed");
        await PressAsync("go");
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ANumberPastItsLimitStopsTheSaveAndGetsTheCursor(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await ChangeTheNameAsync();
        await Cards.FillAsync("60");

        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
        await Expect(Cards).ToBeFocusedAsync();
        await Expect(Page.Locator("#cards > .error")).ToHaveTextAsync("Pick 30 or fewer.");
        await TicksAsync(2);
        await Expect(Saved).ToHaveTextAsync("Score Bot, 7, True, saved 0");

        await Cards.FillAsync("6");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("2 changes");
        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Saved).ToHaveTextAsync("Score Bot 2, 6, True, saved 1");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EnterSavesWhatWasJustTypedAndWhatIsTypedMeanwhileIsStillAChange(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
        await Name.FillAsync("Bot");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "saving");
        await Cards.FillAsync("8");
        await Expect(Saved).ToHaveTextAsync("Bot, 7, True, saved 1");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("1 change");

        await Cards.PressAsync("Enter");
        await Expect(Saved).ToHaveTextAsync("Bot, 8, True, saved 2");
        await Name.FillAsync("");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
        await TicksAsync(3);
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASaveThatThrowsLosesNothingAndTryAgainSaves(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await PressAsync("fail");
        await Page.Locator("#public input").PressAsync("Space");
        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("That didn’t save. Your changes are still here.");

        await Button("Try again").ClickAsync();
        await Expect(Saved).ToHaveTextAsync("Score Bot, 7, False, saved 1");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
    }

    private async Task ChangeTheNameAsync()
    {
        await Name.FillAsync("Score Bot 2");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("1 change");
    }

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
