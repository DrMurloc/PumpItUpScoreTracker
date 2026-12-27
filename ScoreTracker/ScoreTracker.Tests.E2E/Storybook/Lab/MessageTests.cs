using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class MessageTests(StorybookFixture storybook) : LabTest(storybook)
{
    private static readonly string[] Rivals = ["TWISTR", "BRACKETS", "Rocío"];

    private ILocator Messages => Page.Locator(".piu-toast:not([data-gone])");

    private ILocator Undo => Messages.Locator(".act");

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeRivalsQuicklyAreOneMessageAndItsUndoBringsAllThreeBack(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await Expect(Page.Locator(".piu-toasts")).ToHaveCountAsync(0);

        foreach (var rival in Rivals) await PressAsync($"remove-{rival}");
        await Expect(Messages).ToHaveTextAsync(["Removed 3 rivalsUndo"]);
        await Expect(Box("rivals")).ToHaveTextAsync("");
        await Undo.ClickAsync();

        await Expect(Box("rivals")).ToHaveTextAsync("TWISTR, BRACKETS, Rocío");
        await Expect(Messages).ToHaveTextAsync(["All 3 are back"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task AMessageStandsAboveEveryOpenDialogAndCanBePressedThere(Engine engine, bool phone)
    {
        await OpenOnASlowMachineAsync(engine, phone);
        await OpenDialogAsync("box");
        await PressAsync("undo-inside");
        await ExpectItCanBePressedAsync();

        await OpenDialogAsync("inner");
        await ExpectItCanBePressedAsync();
        await PressAsync("undo-deeper");
        await Expect(Messages).ToHaveCountAsync(2);
        await Undo.Last.ClickAsync();
        await Expect(Messages.Last).ToHaveTextAsync("The set is back");
        await ExpectOpenAsync("inner");

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("inner");
        await OpenDialogAsync("next");
        await Undo.ClickAsync();
        await Expect(Box("saved")).ToHaveTextAsync("2");
        await ExpectOpenAsync("next");
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenItsDialogClosesTheMessageGoesOnInThePage(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await OpenDialogAsync("box");
        await PressAsync("undo-inside");
        await ExpectItCanBePressedAsync();

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("box");
        await ExpectItCanBePressedAsync();
        await Undo.ClickAsync();

        await Expect(Box("saved")).ToHaveTextAsync("1");
        await Expect(Messages).ToHaveTextAsync(["The set is back"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItStaysEightSecondsLongerUnderAMouseOrWithTheFocusAndAFailureStays(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();
        foreach (var (press, messages) in new[] { ("fail", 1), ("say", 2) })
        {
            await PressAsync(press);
            for (var wait = 0; wait < 300 && await Messages.CountAsync() < messages; wait++) await Page.Clock.RunForAsync(100);
            await Expect(Messages).ToHaveCountAsync(messages);
        }

        await Messages.Last.HoverAsync();
        await Page.Clock.RunForAsync(9_000);
        await Expect(Messages).ToHaveCountAsync(2);
        await Page.Mouse.MoveAsync(700, 300);
        await Messages.Last.GetByRole(AriaRole.Button).FocusAsync();
        await Page.Clock.RunForAsync(9_000);
        await Expect(Messages).ToHaveCountAsync(2);
        await Box("words-typed").FocusAsync();
        await Page.Clock.RunForAsync(7_000);
        await Expect(Messages).ToHaveCountAsync(2);
        await Page.Clock.RunForAsync(1_500);

        await Expect(Messages).ToHaveTextAsync(["Couldn’t save the draw.Try again"]);
        await Undo.ClickAsync();
        await Expect(Messages).ToHaveCountAsync(0);
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeInOneGoAreOneMessageAndItGoesWhenThePageTakesItAway(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();

        await PressAsync("pull");
        for (var wait = 0; wait < 300 && await Messages.CountAsync() < 1; wait++) await Page.Clock.RunForAsync(100);
        await Expect(Messages).ToHaveTextAsync(["Switched off 3Undo"]);
        await PressAsync("take-away");

        await Expect(Messages).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeStayAtMostAndAFailureIsTheLastToMakeRoom(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);

        foreach (var press in new[] { "fail", "say", "go", "remove-TWISTR" }) await PressAsync(press);

        await Expect(Messages).ToHaveTextAsync(["Couldn’t save the draw.Try again", "Import finished.See them", "Removed TWISTR from your rivalsUndo"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EscapeClosesTheMessageTheFocusIsInAndNothingAroundIt(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await OpenDialogAsync("words");
        await Box("comment").FillAsync("The last run is all drills");
        await PressAsync("undo-typed");
        await Undo.FocusAsync();

        await Page.Keyboard.PressAsync("Escape");

        await Expect(Messages).ToHaveCountAsync(0);
        await ExpectOpenAsync("words");
        await Expect(Page.Locator("#words[data-asking]")).ToHaveCountAsync(0);
        await Expect(Box("comment")).ToHaveValueAsync("The last run is all drills");
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneItLeavesTheDialogsOwnButtonsFreeAlsoWhenTheyAsk(Engine engine)
    {
        const string standsClear = "() => { const last = [...document.querySelectorAll('.piu-toast:not([data-gone])')].at(-1)?.getBoundingClientRect(); return last && last.bottom <= document.querySelector('#edits > .foot').getBoundingClientRect().top; }";
        await OpenOnASlowMachineAsync(engine, phone: true);
        await Page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = ".piu-dock { display: none }" });
        await PressAsync("edit");
        await ExpectOpenAsync("edits");
        await StillAsync(Box("edits"));
        await PressAsync("undo-editing");
        await ExpectItCanBePressedAsync();
        await Page.WaitForFunctionAsync(standsClear);

        await Box("edits").Locator("[data-ask]").ClickAsync();
        await Expect(Page.Locator("#edits .ask")).ToBeVisibleAsync();
        await StillAsync(Page.Locator("#edits > .foot"));
        await Page.WaitForFunctionAsync(standsClear);
        await Page.Locator("#edits [data-no]").ClickAsync();
        await PressAsync("save-edits");

        await ExpectClosedAsync("edits");
        await ExpectItCanBePressedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheKeyboardGetsToUndoFromTheNextRowOnceItsOwnHasGone(Engine engine, bool beforeTheMessage)
    {
        await OpenOnASlowMachineAsync(engine);
        if (beforeTheMessage) await PressAsync("goes-first");
        await Box("delete-Warm-up").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Messages).ToHaveTextAsync(["Deleted Warm-upUndo"]);
        await Expect(Box("delete-Doubles")).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Tab");
        await Expect(Undo).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Messages).ToHaveTextAsync(["Warm-up is back"]);
        await Expect(Box("delete-Warm-up")).ToBeVisibleAsync();
        await Expect(Box("delete-Doubles")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AfterTheLastRowTheKeyboardGoesOnFromWhatIsStillThereAndAHeldEnterDeletesOnlyOne(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await Box("delete-Warm-up").FocusAsync();
        await Page.Keyboard.DownAsync("Enter");
        await Expect(Box("delete-Doubles")).ToBeFocusedAsync();
        for (var held = 0; held < 10; held++) await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.UpAsync("Enter");

        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("delete-Finals")).ToBeFocusedAsync();
        await Expect(Messages).ToHaveTextAsync(["Deleted Warm-upUndo", "Deleted DoublesUndo"]);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("sets")).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("document.activeElement !== document.body");

        await Page.Keyboard.PressAsync("Tab");
        await Expect(Undo.First).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task WhatTheServerSaysWhileTheLineIsDownShowsOnceItIsBackAndOnlyOnce(Engine engine, bool itsAnswerGotLost)
    {
        var moment = Guid.NewGuid().ToString();
        await OpenOnASlowMachineAsync(engine, moment: moment);
        await PressAsync("later");
        await Expect(Box("begun")).ToHaveTextAsync("1");
        if (itsAnswerGotLost) Line.Hold(onlyWhatIsSent: true);
        else await LoseTheLineAsync();
        await Moment.Of(moment).LetItComeAsync();
        await Expect(Messages).ToHaveCountAsync(itsAnswerGotLost ? 1 : 0);
        if (itsAnswerGotLost) await LoseTheLineAsync();

        await BringTheLineBackAsync();

        await Expect(Messages).ToHaveTextAsync(["Import finished.See them", "Deleted a setUndo"], new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnUndoThatGotLostWithTheLineCanBePressedAgain(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await PressAsync("remove-TWISTR");
        await Expect(Messages).ToHaveCountAsync(1);
        Line.Hold();
        await Undo.ClickAsync();
        await Expect(Undo).ToHaveAttributeAsync("aria-busy", "true");
        await LoseTheLineAsync();
        await BringTheLineBackAsync();

        await Expect(Undo).Not.ToHaveAttributeAsync("aria-busy", "true");
        await Expect(Box("rivals")).ToHaveTextAsync("BRACKETS, Rocío");
        await Undo.ClickAsync();
        await Expect(Box("rivals")).ToHaveTextAsync("TWISTR, BRACKETS, Rocío");
        await Expect(Messages).ToHaveTextAsync(["TWISTR is your rival again"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnUndoTheServerRanWhileTheLineWasDownMakesRoomForWhatIsBack(Engine engine)
    {
        var moment = Guid.NewGuid().ToString();
        await OpenOnASlowMachineAsync(engine, moment: moment);
        await PressAsync("undo");
        await Undo.ClickAsync();
        await Expect(Box("begun")).ToHaveTextAsync("1");

        await LoseTheLineAsync();
        await Moment.Of(moment).LetItComeAsync();
        await BringTheLineBackAsync();

        await Expect(Messages).ToHaveTextAsync(["The set is back"], new LocatorAssertionsToHaveTextOptions { Timeout = 60_000 });
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Fact]
    public async Task ThePictureOfAMessageIsWhatTheScriptDraws()
    {
        const string drawn = """
            all => all.map(message => {
              const said = part => {
                if (part.nodeType === 3) return part.data.trim();
                if (part.nodeType !== 1 || part.matches('.life')) return '';
                const attributes = [...part.attributes].filter(({ name }) => !/^(style|href|type|data-live|data-local)$/.test(name) && !(name === 'data-size' && part.localName === 'svg')).map(({ name, value }) => `${name}=${value}`).sort().join(' ');
                return `<${part.matches('.act') ? 'act' : part.localName} ${attributes}>${[...part.childNodes].map(said).join('')}</>`;
              };
              return said(message);
            })
            """;
        await OpenOnASlowMachineAsync(Engine.Chrome);
        await Page.GotoAsync("/Components/Toast");
        var examples = Page.Locator(".live:not([inert]) .pg-kinds > li");
        await Expect(examples).ToHaveCountAsync(4);

        var pictures = await examples.Locator(".piu-toast").EvaluateAllAsync<string[]>(drawn);
        var real = new List<string>();
        foreach (var example in await examples.AllAsync())
        {
            await example.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show it" }).ClickAsync();
            var message = Page.Locator(".piu-toasts > .piu-toast:not([data-gone])");
            await Expect(message).ToHaveCountAsync(1);
            real.AddRange(await message.EvaluateAllAsync<string[]>(drawn));
            await message.GetByLabel("Dismiss").ClickAsync();
            await Expect(message).ToHaveCountAsync(0);
        }

        Assert.All(real.Zip(pictures), pair => Assert.Equal(pair.First, pair.Second));
    }

    private Task OpenOnASlowMachineAsync(Engine engine, bool phone = false, string? moment = null)
    {
        return OpenAsync(moment == null ? "LiveAnswers" : $"LiveAnswers?moment={moment}", engine, phone, page => page.AddInitScriptAsync(MessagesStandAHundredTimesLonger));
    }

    private async Task ExpectItCanBePressedAsync()
    {
        await Expect(Undo.Last).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("""
            () => { const at = [...document.querySelectorAll('.piu-toast:not([data-gone]) .act')].at(-1).getBoundingClientRect(); return document.elementFromPoint(at.left + at.width / 2, at.top + at.height / 2)?.closest('.act') !== null; }
            """);
    }
}
