using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class BoxTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Sixteen = "theendoftheworld";
    private const int MostAMessageCarries = 16_000;

    private static readonly TimeSpan HalfOfASlowLine = TimeSpan.FromMilliseconds(150);

    private ILocator In(string box) => Page.Locator($"#{box} :is(input, textarea)");

    private ILocator Name => Page.Locator("#login input[name=username]");

    private ILocator Password => Page.Locator("#login input[name=password]");

    private ILocator Tick => Page.Locator("#login input[type=checkbox]");

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    public async Task LettersTypedWhileThePageIsStillBusyWithTheOnesBeforeAreAllThereAndThePageHasThemToo(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        foreach (var box in new[] { "slow", "finder" })
        {
            await In(box).ClickAsync();
            Server.Waits();
            foreach (var letters in Sixteen.Chunk(4))
            {
                Server.AnswersSoFar();
                await TypeWhileItIsDrawnAgainAsync(new string(letters));
                await Server.IsAskedAsync();
            }

            await Expect(In(box)).ToHaveValueAsync(Sixteen);
            Server.Answers();
            await RedrawAsync();
            await Expect(In(box)).ToHaveValueAsync(Sixteen);
        }

        await Expect(Box("page-slow")).ToHaveTextAsync($"[{Sixteen}]");
        await Expect(Box("page-finder")).ToHaveTextAsync($"[{Sixteen}]");
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    public async Task APageThatWritesTheTextItsOwnWayWaitsUntilTheBoxIsLeft(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await TypeAsync("trimmed", "bay ");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY]");
        await RedrawAsync();
        await Page.Keyboard.TypeAsync("ara");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.TypeAsync("e");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY AREA]");
        await RedrawAsync();
        await Page.Keyboard.TypeAsync("!");
        await Expect(In("trimmed")).ToHaveValueAsync("bay are!a");

        await In("link").ClickAsync();
        await Expect(In("trimmed")).ToHaveValueAsync("BAY ARE!A");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY ARE!A]");
        await RedrawAsync();
        await Expect(In("trimmed")).ToHaveValueAsync("BAY ARE!A");

        await In("trimmed").FillAsync("");
        await Page.Keyboard.TypeAsync("bay");
        await Page.Keyboard.PressAsync("ControlOrMeta+a");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY]");
        await RedrawAsync();
        await Page.Keyboard.TypeAsync("x");
        await Expect(In("trimmed")).ToHaveValueAsync("x");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[X]");
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    public async Task AnAnswerThatWasOnItsWayBeforeTheFirstLetterMovesNeitherTheLettersNorTheCursor(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        Line.EachWay = TimeSpan.FromSeconds(1);
        await In("loaded").ClickAsync();
        await Page.Keyboard.TypeAsync("bay");
        await Page.Keyboard.PressAsync("Home");
        await In("loaded").EvaluateAsync("box => { box.value = 'what was saved'; box.dataset.put = '2'; }");
        await Page.Keyboard.TypeAsync("x");

        await Expect(In("loaded")).ToHaveValueAsync("xbay");
        await Expect(Box("page-loaded")).ToHaveTextAsync("[xbay]");
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task AKoreanLetterIsNotDoubledWhenThePageAnswersInTheMiddleOfIt()
    {
        await OpenAsync("LiveBoxes", Engine.Chrome);
        Line.EachWay = TimeSpan.FromSeconds(1);
        await Page.EvaluateAsync("window.told = 0; document.addEventListener('change', () => { window.told++; })");
        await In("trimmed").ClickAsync();
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);

        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "한 " });
        await Page.WaitForFunctionAsync("window.told === 1");
        await ComposeAsync(keyboard, "ㄱ");
        await Expect(Box("page-trimmed")).Not.ToHaveTextAsync("[]");
        await ComposeAsync(keyboard, "구");
        await ComposeAsync(keyboard, "국");
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "국" });

        await Expect(In("trimmed")).ToHaveValueAsync("한 국");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[한 국]");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task EnterBringsThePageTheLastLettersFirstAndCountsOnceHoweverLongItIsHeld(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await TypeAsync("sends", "good game");
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.UpAsync("Enter");
        await Expect(Box("sent")).ToHaveTextAsync("good game.");
        await Expect(In("sends")).ToHaveValueAsync("");
        await Expect(In("sends")).ToBeFocusedAsync();

        await Page.Keyboard.TypeAsync("well played");
        await RedrawAsync();
        await Expect(In("sends")).ToHaveValueAsync("well played");
        await Expect(Box("sent")).ToHaveTextAsync("good game.");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("sent")).ToHaveTextAsync("good game.well played.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EscapeAndTheXEmptyASearchAndNoOtherKeyIsTaken(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Page.EvaluateAsync("addEventListener('keydown', e => { window.wasTaken = e.defaultPrevented; })");
        await In("song").PressAsync("Escape");
        await Expect(In("song")).ToHaveValueAsync("");
        await Expect(Box("page-song")).ToHaveTextAsync("[]");
        Assert.True(await WasTakenAsync());

        await In("song").PressAsync("Escape");
        Assert.False(await WasTakenAsync());
        foreach (var box in new[] { "song", "slow", "note" })
        foreach (var key in new[] { "/", "Tab", "ArrowDown", "ArrowUp", "ArrowLeft", "ArrowRight", "Enter" })
        {
            await In(box).PressAsync(key);
            Assert.False(await WasTakenAsync(), $"{key} in {box}");
        }

        await In("slow").PressAsync("Escape");
        Assert.False(await WasTakenAsync());
        await Expect(In("slow")).ToHaveValueAsync("/");
        await Expect(Box("page-song")).ToHaveTextAsync("[/]");
        await Page.Locator("#song").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Clear" }).ClickAsync();
        await Expect(In("song")).ToHaveValueAsync("");
        await Expect(In("song")).ToBeFocusedAsync();
        await Expect(Box("page-song")).ToHaveTextAsync("[]");
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    public async Task ALongPasteThatNoMessageCanCarryStaysWholeSaysByHowMuchAndKeepsTheConnection(Engine engine)
    {
        const string box = "loaded";
        await OpenAsync("LiveBoxes", engine);
        await PasteAsync(box, new string('x', MostAMessageCarries));
        await Expect(Box($"page-{box}")).ToHaveTextAsync($"[{new string('x', MostAMessageCarries)}]");

        await PasteAsync(box, new string('y', 40_000));
        await RedrawAsync();
        await Expect(Page.Locator($"#{box} > .error")).ToHaveCountAsync(0);
        await In("link").ClickAsync();
        await Expect(Page.Locator($"#{box} > .error")).ToHaveTextAsync("That’s 24,000 letters too many.");
        await Expect(In(box)).ToHaveValueAsync(new string('y', 40_000));
        await Expect(Box($"page-{box}")).ToHaveTextAsync($"[{new string('x', MostAMessageCarries)}]");

        await PasteAsync(box, new string('한', 6_000));
        await Expect(Page.Locator($"#{box} > .error")).ToHaveTextAsync("That’s 667 letters too many.");
        await PasteAsync(box, "한국");
        await Expect(Page.Locator($"#{box} > .error")).ToHaveCountAsync(0);
        await Expect(Box($"page-{box}")).ToHaveTextAsync("[한국]");

        await PasteAsync("cards", new string('9', 40_000));
        await In("link").ClickAsync();
        await Expect(Page.Locator("#cards > .error")).ToContainTextAsync("letters too many.");
        Assert.Equal(53_333, (await In("cards").InputValueAsync()).Length);
        await RedrawAsync();
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.drops"));
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    public async Task PastedOverItsMostThePageHearsEnoughToSayNoAndCanStillEmptyTheBox(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        await PasteAsync("note", new string('y', 48));
        await Expect(Page.Locator("#note .count")).ToHaveTextAsync("12 left");
        await PasteAsync("note", new string('y', 40_000));
        await Expect(Page.Locator("#note .count")).ToHaveTextAsync("39,940 over");
        await Expect(Box("page-note")).ToHaveTextAsync($"[{new string('y', MostAMessageCarries)}]");
        await In("link").ClickAsync();
        await RedrawAsync();
        await Expect(In("note")).ToHaveValueAsync(new string('y', 40_000));
        await Expect(Page.Locator("#note .count")).ToHaveTextAsync("39,940 over");

        await PressAsync("empty");
        await Expect(In("note")).ToHaveValueAsync("");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.drops"));
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    public async Task ATextThatIsTooLongIsNotSentWhenTheLineIsBackEither(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        await TypeAsync("loaded", "before");
        await Expect(Box("page-loaded")).ToHaveTextAsync("[before]");
        await LoseTheLineAsync();
        await PasteAsync("loaded", new string('y', 40_000));
        await PasteAsync("note", new string('y', 40_000));

        await BringTheLineBackAsync();
        await Expect(Page.Locator("#loaded > .error")).ToHaveTextAsync("That’s 24,000 letters too many.");
        await Expect(Box("page-note")).ToHaveTextAsync($"[{new string('y', MostAMessageCarries)}]");
        await RedrawAsync();
        await Expect(In("loaded")).ToHaveValueAsync(new string('y', 40_000));
        await Expect(Box("page-loaded")).ToHaveTextAsync("[before]");
        await Expect(Offline).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ASecretIsNeverInTheHtmlAndTheEyeClosesWhenAnotherOneComes(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Expect(In("secret")).ToHaveValueAsync(Boxes.Kept);
        await Page.Locator("#secret").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show" }).ClickAsync();
        await Expect(In("secret")).ToHaveAttributeAsync("type", "text");
        await Expect(Page.Locator("#secret button svg:visible")).ToHaveCountAsync(1);
        Assert.DoesNotContain(Boxes.Kept, await Page.ContentAsync(), StringComparison.Ordinal);
        await RedrawAsync();
        await Expect(In("secret")).ToHaveAttributeAsync("type", "text");

        await PressAsync("another");
        await Expect(In("secret")).ToHaveValueAsync("another one");
        await Expect(In("secret")).ToHaveAttributeAsync("type", "password");
        await Expect(Page.Locator("#secret button")).ToHaveAttributeAsync("aria-label", "Show");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task EnterGoesFromTheNameToThePasswordAndThenToThePageWhichEmptiesThePasswordAlone(Engine engine)
    {
        var fromTheServer = new List<byte>();
        await OpenAsync("LiveBoxes", engine, before: page =>
        {
            page.WebSocket += (_, socket) => socket.FrameReceived += (_, frame) => { lock (fromTheServer) fromTheServer.AddRange(frame.Binary ?? []); };
            return Task.CompletedTask;
        });
        Line.EachWay = HalfOfASlowLine;

        await Name.FillAsync("NARAE");
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.UpAsync("Enter");
        await Expect(Password).ToBeFocusedAsync();
        await Page.Keyboard.TypeAsync("stepmania");
        await Expect(Box("login-is")).ToHaveTextAsync("NARAE, 9 letters, forgotten, entered 0");
        await Page.Keyboard.TypeAsync("5");
        Assert.DoesNotContain("stepmania", await Page.ContentAsync(), StringComparison.Ordinal);
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Box("login-is")).ToHaveTextAsync("NARAE, 0 letters, forgotten, entered 1");
        await Expect(Password).ToHaveValueAsync("");
        await Expect(Name).ToHaveValueAsync("NARAE");
        await Expect(Page.Locator("#login > .error")).ToHaveTextAsync("piugame.com said no.");
        await Expect(Page.Locator("#login [aria-invalid=true]")).ToHaveCountAsync(2);
        lock (fromTheServer)
        {
            Assert.True(Holds("NARAE"));
            Assert.False(Holds("stepmania"));
        }

        await Password.PressSequentiallyAsync("again");
        await Expect(Page.Locator("#login > .error")).ToHaveCountAsync(0);
        await PressAsync("import");
        await Expect(Box("login-is")).ToHaveTextAsync("NARAE, 0 letters, forgotten, entered 2");
        await Expect(Password).ToHaveValueAsync("");
        await Name.FillAsync("NARAE2");
        await Expect(Box("login-is")).ToHaveTextAsync("NARAE2, 0 letters, forgotten, entered 2");
        return;

        bool Holds(string words) => fromTheServer.ToArray().AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(words)) >= 0;
    }

    [Fact]
    public async Task GoInTheMiddleOfAWordGoesOnFromBothBoxesTheWayAndroidsKeyboardsSendIt()
    {
        await OpenAsync("LiveBoxes", Engine.Chrome, phone: true);
        Line.EachWay = HalfOfASlowLine;
        await Name.FillAsync("");
        await Page.EvaluateAsync("window.sent = []; document.addEventListener('keydown', key => window.sent.push(`${key.key} ${key.keyCode} ${key.isComposing}`), true)");
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);

        await ComposeAsync(keyboard, "NARAE");
        await PressGoAsync();
        await Expect(Password).ToBeFocusedAsync();
        await Expect(Name).ToHaveValueAsync("NARAE");
        await Page.Locator("#login [data-reveal]").TapAsync();
        await Password.TapAsync();
        await ComposeAsync(keyboard, "stepmania");
        await PressGoAsync();

        await Expect(Box("login-is")).ToHaveTextAsync("NARAE, 0 letters, forgotten, entered 1");
        await Expect(Box("came")).ToHaveTextAsync("9 letters came");
        await Expect(Password).ToHaveValueAsync("");
        Assert.Equal(["Enter 13 true", "Enter 13 true"], await Page.EvaluateAsync<string[]>("window.sent"));
        return;

        Task PressGoAsync() => keyboard.SendAsync("Input.dispatchKeyEvent",
            new Dictionary<string, object> { ["type"] = "rawKeyDown", ["key"] = "Enter", ["code"] = "Enter", ["windowsVirtualKeyCode"] = 13 });
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ALoginThatAPasswordManagerFilledInIsHeardAndCanBeEmptiedWithoutTheReaderEverBeingInTheBoxes(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Page.EvaluateAsync("""
            () => { for (const [name, text] of [['username', 'NARAE'], ['password', 'stepmania']]) {
              const box = document.querySelector(`#login input[name=${name}]`); box.value = text; for (const type of ['input', 'change']) box.dispatchEvent(new Event(type, { bubbles: true })); } }
            """);
        await Expect(Box("login-is")).ToHaveTextAsync("NARAE, 9 letters, forgotten, entered 0");

        await PressAsync("import");
        await Expect(Box("login-is")).ToHaveTextAsync("NARAE, 0 letters, forgotten, entered 1");
        await Expect(Password).ToHaveValueAsync("");
        await RedrawAsync();
        await Expect(Password).ToHaveValueAsync("");
        await Expect(Name).ToHaveValueAsync("NARAE");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task TheTickTellsThePageAtOnceAndStaysEmptyUntilThePageSaysYes(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Page.EvaluateAsync("""
            () => { const tick = document.querySelector('#login input[type=checkbox]'); window.wasTicked = false;
              const look = () => { window.wasTicked ||= tick.checked; if (!window.looked) requestAnimationFrame(look); }; look(); }
            """);
        await Password.FillAsync("stepmania");
        await Page.GetByText("Remember my password on this device").ClickAsync();
        await Expect(Box("login-is")).ToHaveTextAsync("TWISTR, 9 letters, forgotten, entered 0, asks");
        await RedrawAsync();
        Assert.False(await Page.EvaluateAsync<bool>("() => { window.looked = true; return window.wasTicked; }"));
        await Expect(Password).ToHaveValueAsync("stepmania");

        await PressAsync("yes");
        await Expect(Tick).ToBeCheckedAsync();
        await Expect(Page.GetByText("A sealed copy stays on this device")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Used to sign in, never stored")).ToBeHiddenAsync();

        await Tick.PressAsync("Space");
        await Expect(Box("login-is")).ToHaveTextAsync("TWISTR, 9 letters, forgotten, entered 0");
        await Expect(Tick).Not.ToBeCheckedAsync();
        await Tick.PressAsync("Space");
        await Expect(Tick).ToBeCheckedAsync();
        await Expect(Box("login-is")).ToHaveTextAsync("TWISTR, 9 letters, remembered, entered 0");
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    public async Task WhatIsTypedWhileTheLineIsDownStaysAndThePageHearsItOnceTheLineIsBack(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await TypeAsync("sends", "one");
        await TypeAsync("slow", "before ");
        await LoseTheLineAsync();
        await Page.Keyboard.TypeAsync("and after");
        await In("day").FillAsync("2026-10-28");
        await Page.Locator("#cards [data-nudge='1']").ClickAsync();
        await Page.Locator("#cards [data-nudge='1']").ClickAsync();
        await In("loaded").FillAsync(Sixteen);
        await In("sends").FillAsync("one, two");
        await Page.Keyboard.PressAsync("Enter");
        await Password.FillAsync("stepmania");

        await BringTheLineBackAsync();
        await Expect(Box("page-slow")).ToHaveTextAsync("[before and after]");
        await Expect(Box("page-cards")).ToHaveTextAsync("[9]");
        await Expect(Box("page-day")).ToHaveTextAsync("[2026-10-28]");
        await Expect(Box("page-sends")).ToHaveTextAsync("[one, two]");
        await Expect(Box("page-loaded")).ToHaveTextAsync($"[{Sixteen}]");
        await Expect(In("loaded")).ToHaveValueAsync(Sixteen);
        await Expect(Box("login-is")).ToHaveTextAsync("TWISTR, 9 letters, forgotten, entered 0");
        await RedrawAsync();
        await Expect(In("slow")).ToHaveValueAsync("before and after");
        await Expect(In("cards")).ToHaveValueAsync("9");
        await Expect(In("day")).ToHaveValueAsync("2026-10-28");
        await Expect(Box("sent")).ToHaveTextAsync("");
        await In("sends").PressAsync("Enter");
        await Expect(Box("sent")).ToHaveTextAsync("one, two.");
        await Expect(In("sends")).ToHaveValueAsync("");
    }

    private static Task ComposeAsync(ICDPSession keyboard, string text) => keyboard.SendAsync("Input.imeSetComposition",
        new Dictionary<string, object> { ["text"] = text, ["selectionStart"] = text.Length, ["selectionEnd"] = text.Length });

    private Task<bool> WasTakenAsync() => Page.EvaluateAsync<bool>("window.wasTaken");

    private async Task PasteAsync(string box, string text)
    {
        await In(box).FocusAsync();
        await Page.Keyboard.PressAsync("ControlOrMeta+a");
        await Page.Keyboard.InsertTextAsync(text);
    }

    private async Task OpenOnASlowLineAsync(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        Line.EachWay = HalfOfASlowLine;
    }

    private async Task TypeAsync(string box, string text)
    {
        await In(box).ClickAsync();
        await Page.Keyboard.TypeAsync(text);
    }
}
