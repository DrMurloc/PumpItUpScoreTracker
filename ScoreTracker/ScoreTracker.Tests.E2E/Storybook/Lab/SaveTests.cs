using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class SaveTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Bar => Box("bar");

    private ILocator Name => Page.Locator("#name input");

    private ILocator Cards => Page.Locator("#cards input");

    private ILocator Best => Page.Locator("#month input");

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
        await RedrawAsync();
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
    [InlineData("#name input", Engine.Chrome)]
    [InlineData("#public input", Engine.Chrome)]
    public async Task ALinkWaitsUntilTheServerHasHeardOfTheFirstChangeAndThenAsks(string field, Engine engine)
    {
        await OpenWithTimeToWaitAsync(engine);
        Line.Hold();
        await Page.Locator(field).FocusAsync();
        await Page.Keyboard.PressAsync(field == "#name input" ? "2" : "Space");

        await PressAsync("away");
        await FramesAsync(5);
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
        Line.LetGo();

        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        await Expect(Bar.Locator(".ask > b")).ToHaveTextAsync("Leave without saving 1 change?");
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackWaitsForItTooAndClosingTheTabBringsUpTheBrowsersQuestion(Engine engine)
    {
        await OpenWithTimeToWaitAsync(engine);
        var asked = NoteWhatTheBrowserAsks();
        await Name.ClickAsync();
        Line.Hold();
        await Page.Keyboard.PressAsync("2");

        await Page.EvaluateAsync("() => { setTimeout(() => { location.href = '/Lab/Plain'; }); }");
        await FramesAsync(5);
        await BackAsync();
        await FramesAsync(5);
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
        Line.LetGo();

        await Expect(Bar).ToHaveAttributeAsync("data-state", "asking");
        Assert.Equal(["beforeunload"], asked);
        await Bar.Locator("[data-go]").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
        Assert.Single(asked);
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    public async Task LettersThatCameToNothingHoldNobody(Engine engine)
    {
        await OpenWithTimeToWaitAsync(engine);
        var asked = NoteWhatTheBrowserAsks();
        await Name.ClickAsync();
        Line.Hold();
        await Page.Keyboard.PressAsync("2");
        await Page.Keyboard.PressAsync("Backspace");
        await PressAsync("away");
        await FramesAsync(5);
        Line.LetGo();

        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain");
        Assert.Empty(asked);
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
    public async Task LeavingByTheBrowserItselfBringsUpItsOwnQuestionOnlyWhileSomethingWaits(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        var asked = NoteWhatTheBrowserAsks();
        await Name.ClickAsync();
        await ChangeTheNameAsync();

        await Page.EvaluateAsync("() => { setTimeout(() => { location.href = '/Lab/Plain'; }); }");
        await RedrawAsync();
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
    public async Task ANumberPastItsLimitStopsTheSaveAndGetsTheCursor(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await ChangeTheNameAsync();
        await Cards.FillAsync("60");

        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
        await Expect(Cards).ToBeFocusedAsync();
        await Expect(Page.Locator("#cards > .error")).ToHaveTextAsync("Pick 30 or fewer.");
        await RedrawAsync();
        await Expect(Saved).ToHaveTextAsync("Score Bot, 7, True, saved 0");

        await Cards.FillAsync("6");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("2 changes");
        await Best.FillAsync("20");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
        await Expect(Best).ToBeFocusedAsync();
        await RedrawAsync();
        await Expect(Saved).ToHaveTextAsync("Score Bot, 7, True, saved 0");

        await Best.FillAsync("3");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("2 changes");
        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Saved).ToHaveTextAsync("Score Bot 2, 6, True, saved 1");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    public async Task AMistakeThatOnlySavingFindsGetsTheCursor(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await Name.FillAsync(Forms.Taken);
        await Cards.FillAsync("8");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("2 changes");

        await Bar.Locator("[data-save]").ClickAsync();

        await Expect(Page.Locator("#name > .error")).ToHaveTextAsync("That name is taken.");
        await Expect(Name).ToBeFocusedAsync();
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
        await Expect(Saved).ToHaveTextAsync("Score Bot, 7, True, saved 0");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    public async Task EnterSavesWhatWasJustTypedAndWhatIsTypedMeanwhileIsStillAChange(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
        Server.Waits();
        await Name.FillAsync("Bot");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Bar).ToHaveAttributeAsync("data-state", "saving");
        await Server.IsAskedAsync();
        await Cards.FillAsync("8");
        await Expect(Box("page-form")).ToHaveTextAsync("Bot, 8, 3, True");
        Server.Answers();
        await Expect(Saved).ToHaveTextAsync("Bot, 7, True, saved 1");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("1 change");

        await Cards.PressAsync("Enter");
        await Expect(Saved).ToHaveTextAsync("Bot, 8, True, saved 2");
        await Name.FillAsync("");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
        await Bar.Locator("[data-save]").ClickAsync();
        await Expect(Name).ToBeFocusedAsync();
        await RedrawAsync();
        await Expect(Saved).ToHaveTextAsync("Bot, 8, True, saved 2");
        await Expect(Bar.Locator("[data-fix]")).ToHaveTextAsync("1 thing to fix");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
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

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    public async Task UndoPutsBackWhatThePageNeverHeardToo(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await ChangeTheNameAsync();
        await Cards.FillAsync("60");
        await Best.FillAsync("20");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Page.Locator("#month > .error")).ToHaveTextAsync("Pick 9 or fewer.");

        await Bar.Locator("[data-undo]").ClickAsync();

        await Expect(Name).ToHaveValueAsync("Score Bot");
        await Expect(Cards).ToHaveValueAsync("7");
        await Expect(Best).ToHaveValueAsync("3");
        await Expect(Page.Locator(".error")).ToHaveCountAsync(0);
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
    }

    [Theory]
    [Trait("Verifies", "LIB-021")]
    [InlineData(Engine.Chrome)]
    public async Task WithoutTheLineUndoPutsEverythingBackAtOnceAndThePageHearsOfItLater(Engine engine)
    {
        await OpenAsync("LiveForms", engine);
        await ChangeTheNameAsync();
        await Page.Locator("#public input").PressAsync("Space");
        await Cards.FillAsync("9");
        await Expect(Box("page-form")).ToHaveTextAsync("Score Bot 2, 9, 3, False");
        await LoseTheLineAsync();

        await Bar.Locator("[data-undo]").ClickAsync();
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
        await Expect(Name).ToHaveValueAsync("Score Bot");
        await Expect(Cards).ToHaveValueAsync("7");
        await Expect(Page.Locator("#public input")).ToBeCheckedAsync();
        await Expect(Box("page-form")).ToHaveTextAsync("Score Bot 2, 9, 3, False");
        await Name.FillAsync("Bot 9");

        await BringTheLineBackAsync();
        await Expect(Box("page-form")).ToHaveTextAsync("Bot 9, 7, 3, True");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("1 change");
        await Expect(Page.Locator("#public input")).ToBeCheckedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task OnAPhoneItStandsAtTheFootAndNeverLiesOverTheBoxYoureIn(Engine engine)
    {
        await OpenAsync("LiveForms", engine, phone: true);
        Assert.Equal("", await DockAsync());
        await ChangeTheNameAsync();
        await StillAsync(Bar.Locator(".in"));

        var bar = (await Bar.Locator(".in").BoundingBoxAsync())!;
        Assert.Equal((await Page.Locator("div.piu-page").BoundingBoxAsync())!.Width, bar.Width);
        Assert.Equal(Math.Round(800 - bar.Y), Math.Round(double.Parse((await DockAsync()).Replace("px", ""), System.Globalization.CultureInfo.InvariantCulture)));
        await Page.Locator("#end input").FocusAsync();
        await Page.WaitForFunctionAsync("() => document.querySelector('#end input').getBoundingClientRect().bottom <= document.querySelector('#bar .in').getBoundingClientRect().top");

        await Bar.Locator("[data-undo]").ClickAsync();
        await Expect(Bar).ToHaveAttributeAsync("data-state", "none");
        await Page.WaitForFunctionAsync("() => document.documentElement.style.getPropertyValue('--dock') === ''");
    }

    private Task OpenWithTimeToWaitAsync(Engine engine) => OpenAsync("LiveForms", engine, before: async page =>
    {
        await FromAnotherPageAsync(page);
        await page.AddInitScriptAsync(MessagesStandAHundredTimesLonger);
    });

    private List<string> NoteWhatTheBrowserAsks()
    {
        var asked = new List<string>();
        Page.Dialog += async (_, dialog) =>
        {
            asked.Add(dialog.Type);
            await dialog.DismissAsync();
        };
        return asked;
    }

    private Task<string> DockAsync() => Page.EvaluateAsync<string>("() => document.documentElement.style.getPropertyValue('--dock')");

    private async Task ChangeTheNameAsync()
    {
        await Name.FillAsync("Score Bot 2");
        await Expect(Bar.Locator(".words")).ToHaveTextAsync("1 change");
    }
}
