using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class BoxTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Sixteen = "theendoftheworld";
    private const int MostAMessageCarries = 16_000;
    private const float TwelveASecond = 1000f / 12;

    private static readonly TimeSpan HalfOfASlowLine = TimeSpan.FromMilliseconds(150);

    private ILocator In(string box) => Page.Locator($"#{box} :is(input, textarea)");

    private ILocator Name => Page.Locator("#login input[name=username]");

    private ILocator Password => Page.Locator("#login input[name=password]");

    private ILocator Tick => Page.Locator("#login input[type=checkbox]");

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData("song", Engine.Chrome)]
    [InlineData("song", Engine.Safari)]
    [InlineData("slow", Engine.Chrome)]
    [InlineData("slow", Engine.Safari)]
    [InlineData("note", Engine.Chrome)]
    [InlineData("note", Engine.Safari)]
    public async Task SixteenLettersAtTwelveASecondAreAllThereOnASlowLineAndThePageHasThemToo(string box, Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await In(box).FillAsync("");

        await TypeAsync(box, Sixteen);
        await Expect(In(box)).ToHaveValueAsync(Sixteen);
        await Expect(Box($"page-{box}")).ToHaveTextAsync($"[{Sixteen}]");

        await TicksAsync(3);
        await Expect(In(box)).ToHaveValueAsync(Sixteen);
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APageThatWritesTheTextItsOwnWayWaitsUntilTheBoxIsLeft(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await TypeAsync("trimmed", "bay ");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY]");
        await TicksAsync(2);
        await Page.Keyboard.TypeAsync("ara");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.TypeAsync("e");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY AREA]");
        await TicksAsync(2);
        await Page.Keyboard.TypeAsync("!");
        await Expect(In("trimmed")).ToHaveValueAsync("bay are!a");

        await In("link").ClickAsync();
        await Expect(In("trimmed")).ToHaveValueAsync("BAY ARE!A");
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY ARE!A]");
        await TicksAsync(2);
        await Expect(In("trimmed")).ToHaveValueAsync("BAY ARE!A");
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData("Home", "xbay", Engine.Chrome)]
    [InlineData("Home", "xbay", Engine.Safari)]
    [InlineData("ControlOrMeta+a", "x", Engine.Chrome)]
    [InlineData("ControlOrMeta+a", "x", Engine.Safari)]
    public async Task TheNextLetterGoesWhereTheReaderMovedTheCursorThoughThePageAnsweredInBetween(string key, string text, Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await TypeAsync("trimmed", "bay");
        await Page.Keyboard.PressAsync(key);
        await Expect(Box("page-trimmed")).ToHaveTextAsync("[BAY]");
        await Page.Keyboard.TypeAsync("x");

        await Expect(In("trimmed")).ToHaveValueAsync(text);
        await Expect(Box("page-trimmed")).ToHaveTextAsync($"[{text.ToUpperInvariant()}]");
        await In("link").ClickAsync();
        await Expect(In("trimmed")).ToHaveValueAsync(text.ToUpperInvariant());
    }

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatThePageLoadsComesUnlessSomeoneIsTypingThere(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await PressAsync("load");
        await Expect(In("loaded")).ToHaveValueAsync("what was saved");

        await In("loaded").FillAsync("");
        await Expect(Box("page-loaded")).ToHaveTextAsync("[]");
        await PressAsync("load");
        await TypeAsync("loaded", Sixteen);
        await Expect(Box("page-loaded")).ToHaveTextAsync($"[{Sixteen}]");
        await In("link").ClickAsync();
        await TicksAsync(2);
        await Expect(In("loaded")).ToHaveValueAsync(Sixteen);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsWrongIsSaidOnLeavingAndGoesOnceItIsRight(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        var error = Page.Locator("#link > .error");
        await TypeAsync("link", "example.com");
        await Expect(Box("page-link")).ToHaveTextAsync("[example.com]");
        await TicksAsync(3);
        await Expect(error).ToHaveCountAsync(0);

        await In("note").ClickAsync();
        await Expect(error).ToHaveTextAsync("Start it with https://.");
        await Expect(In("link")).ToHaveValueAsync("example.com");
        await Expect(In("link")).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(Page.Locator("#link > .help")).ToBeHiddenAsync();

        await In("link").PressAsync("Home");
        await Page.Keyboard.TypeAsync("https:/");
        await Expect(Box("page-link")).ToHaveTextAsync("[https:/example.com]");
        await Expect(error).ToBeVisibleAsync();
        await Page.Keyboard.TypeAsync("/");
        await Expect(error).ToHaveCountAsync(0);
        await Expect(In("link")).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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

        await Page.Keyboard.TypeAsync("well played", new KeyboardTypeOptions { Delay = TwelveASecond });
        await TicksAsync(2);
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
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATextThatIsTooLongIsKeptAndSaysByHowMuch(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        var count = Page.Locator("#note .count");
        var pasted = string.Concat(Enumerable.Repeat("count eights ", 6));
        await Expect(count).ToBeHiddenAsync();

        await In("note").FillAsync(pasted[..47]);
        await Expect(count).ToBeHiddenAsync();
        await Page.Keyboard.TypeAsync("x");
        await Expect(count).ToHaveTextAsync("12 \u2060left");
        await In("note").FillAsync(pasted);
        await Expect(count).ToHaveTextAsync("18 over");
        await Expect(count).ToHaveAttributeAsync("data-over", "");
        await Expect(Page.Locator("#note [data-aloud]")).ToHaveTextAsync("18 over");
        await Expect(Box("page-note")).ToHaveTextAsync($"[{pasted}]");
        await TicksAsync(2);
        await Expect(In("note")).ToHaveValueAsync(pasted);
        await Expect(count).ToHaveTextAsync("18 over");

        await PressAsync("empty");
        await Expect(In("note")).ToHaveValueAsync("");
        await Expect(In("song")).ToHaveValueAsync("");
        await Expect(count).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData("loaded", Engine.Chrome)]
    [InlineData("loaded", Engine.Safari)]
    [InlineData("song", Engine.Chrome)]
    [InlineData("song", Engine.Safari)]
    public async Task ALongPasteThatNoMessageCanCarryStaysWholeSaysByHowMuchAndKeepsTheConnection(string box, Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        await NoteEachDropAsync();
        await PasteAsync(box, new string('x', MostAMessageCarries));
        await Expect(Box($"page-{box}")).ToHaveTextAsync($"[{new string('x', MostAMessageCarries)}]");

        await PasteAsync(box, new string('y', 40_000));
        await TicksAsync(3);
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
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.drops"));
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task PastedOverItsMostThePageHearsEnoughToSayNoAndCanStillEmptyTheBox(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        await NoteEachDropAsync();
        await PasteAsync("note", new string('y', 40_000));
        await Expect(Page.Locator("#note .count")).ToHaveTextAsync("39,940 over");
        await Expect(Box("page-note")).ToHaveTextAsync($"[{new string('y', MostAMessageCarries)}]");
        await In("link").ClickAsync();
        await TicksAsync(2);
        await Expect(In("note")).ToHaveValueAsync(new string('y', 40_000));
        await Expect(Page.Locator("#note .count")).ToHaveTextAsync("39,940 over");

        await PressAsync("empty");
        await Expect(In("note")).ToHaveValueAsync("");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.drops"));
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATextThatIsTooLongIsNotSentWhenTheLineIsBackEither(Engine engine)
    {
        await OpenAsync("LiveBoxes", engine);
        await TypeAsync("loaded", "before");
        await Expect(Box("page-loaded")).ToHaveTextAsync("[before]");
        Line.Cut();
        await Expect(Page.Locator("#components-reconnect-modal.components-reconnect-show, #components-reconnect-modal.components-reconnect-retrying")).ToHaveCountAsync(1);
        await PasteAsync("loaded", new string('y', 40_000));
        await PasteAsync("note", new string('y', 40_000));

        Line.Restore();
        await Expect(Page.Locator("#loaded > .error")).ToHaveTextAsync("That’s 24,000 letters too many.");
        await Expect(Box("page-note")).ToHaveTextAsync($"[{new string('y', MostAMessageCarries)}]");
        await NoteEachDropAsync();
        await TicksAsync(3);
        await Expect(In("loaded")).ToHaveValueAsync(new string('y', 40_000));
        await Expect(Box("page-loaded")).ToHaveTextAsync("[before]");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.drops"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASecretIsNeverInTheHtmlAndTheEyeClosesWhenAnotherOneComes(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Expect(In("secret")).ToHaveValueAsync(Boxes.Kept);
        await Page.Locator("#secret").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show" }).ClickAsync();
        await Expect(In("secret")).ToHaveAttributeAsync("type", "text");
        await Expect(Page.Locator("#secret button svg:visible")).ToHaveCountAsync(1);
        Assert.DoesNotContain(Boxes.Kept, await Page.ContentAsync(), StringComparison.Ordinal);
        await TicksAsync(2);
        await Expect(In("secret")).ToHaveAttributeAsync("type", "text");

        await PressAsync("another");
        await Expect(In("secret")).ToHaveValueAsync("another one");
        await Expect(In("secret")).ToHaveAttributeAsync("type", "password");
        await Expect(Page.Locator("#secret button")).ToHaveAttributeAsync("aria-label", "Show");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
        await Page.Keyboard.TypeAsync("stepmania", new KeyboardTypeOptions { Delay = TwelveASecond });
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GoInTheMiddleOfAWordGoesOnFromBothBoxesTheWayAndroidsKeyboardsSendIt(bool isShown)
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
        if (isShown) await Page.Locator("#login [data-reveal]").TapAsync();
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
    [InlineData(Engine.Safari)]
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
        await TicksAsync(2);
        await Expect(Password).ToHaveValueAsync("");
        await Expect(Name).ToHaveValueAsync("NARAE");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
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
        await TicksAsync(2);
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
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsTypedWhileTheLineIsDownStaysAndThePageHearsItOnceTheLineIsBack(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await TypeAsync("sends", "one");
        await TypeAsync("slow", "before ");
        Line.Cut();
        await Expect(Page.Locator("#components-reconnect-modal.components-reconnect-show, #components-reconnect-modal.components-reconnect-retrying")).ToHaveCountAsync(1);
        await Page.Keyboard.TypeAsync("and after");
        await In("loaded").FillAsync(Sixteen);
        await In("sends").FillAsync("one, two");
        await Page.Keyboard.PressAsync("Enter");
        await Password.FillAsync("stepmania");

        Line.Restore();
        await Expect(Box("page-slow")).ToHaveTextAsync("[before and after]", new LocatorAssertionsToHaveTextOptions { Timeout = 20_000 });
        await Expect(Box("page-sends")).ToHaveTextAsync("[one, two]");
        await Expect(Box("page-loaded")).ToHaveTextAsync($"[{Sixteen}]");
        await Expect(In("loaded")).ToHaveValueAsync(Sixteen);
        await Expect(Box("login-is")).ToHaveTextAsync("TWISTR, 9 letters, forgotten, entered 0");
        await TicksAsync(2);
        await Expect(In("slow")).ToHaveValueAsync("before and after");
        await Expect(Box("sent")).ToHaveTextAsync("");
        await In("sends").PressAsync("Enter");
        await Expect(Box("sent")).ToHaveTextAsync("one, two.");
        await Expect(In("sends")).ToHaveValueAsync("");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsDiscardedInADialogIsGoneForThePageTooAndThePageCanWriteThereAgain(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await OpenAsksAsync();
        await Page.Keyboard.TypeAsync("count eights");
        await Expect(Box("page-comment")).ToHaveTextAsync("[count eights]");
        await Page.Keyboard.PressAsync("Escape");
        await Page.Locator("#asks [data-discard]").ClickAsync();
        await ExpectClosedAsync("asks");
        await Expect(Box("page-comment")).ToHaveTextAsync("[]");

        await PressAsync("another-chart");
        await OpenAsksAsync();
        await Expect(In("comment")).ToHaveValueAsync("the other chart's");
        return;

        async Task OpenAsksAsync()
        {
            await PressAsync("open-asks");
            await ExpectOpenAsync("asks");
            await Expect(In("comment")).ToBeFocusedAsync();
        }
    }

    private static Task ComposeAsync(ICDPSession keyboard, string text) => keyboard.SendAsync("Input.imeSetComposition",
        new Dictionary<string, object> { ["text"] = text, ["selectionStart"] = text.Length, ["selectionEnd"] = text.Length });

    private Task<bool> WasTakenAsync() => Page.EvaluateAsync<bool>("window.wasTaken");

    private Task NoteEachDropAsync() => Page.EvaluateAsync("window.drops = 0; new MutationObserver(() => { window.drops++; }).observe(document.getElementById('components-reconnect-modal'), { attributes: true, attributeFilter: ['class'] })");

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
        await Page.Keyboard.TypeAsync(text, new KeyboardTypeOptions { Delay = TwelveASecond });
    }

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
