using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DialogTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Alphabet = "abcdefghijklmnopqrstuvwxyz";

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    public async Task OnASlowLineItOpensOnThePressAndKeepsWhatIsTypedWhileThePageIsDrawnAgain(Engine engine)
    {
        await OpenAsync("Live", engine);

        Assert.True(await IsOpenBeforeThePressIsOverAsync("words"));
        await PressAsync("typing");
        var ticks = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.Keyboard.TypeAsync(Alphabet, new KeyboardTypeOptions { Delay = 45 });

        await Page.WaitForFunctionAsync("ticks => +document.querySelector('#ticks').textContent >= ticks", ticks + 2);
        await Expect(Box("typed")).ToHaveTextAsync(Alphabet);
        await Expect(Box("typing")).ToHaveValueAsync(Alphabet);
        await Expect(Box("typing")).ToBeFocusedAsync();
        await ExpectOpenAsync("words");
        await Expect(Box("heard")).ToHaveTextAsync("words opened.");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData("Plain", Engine.Chrome)]
    [InlineData("Live", Engine.Chrome)]
    [InlineData("Plain", Engine.Safari)]
    [InlineData("Live", Engine.Safari)]
    public async Task WhateverClosesItThePageBehindIsAsItWas(string page, Engine engine)
    {
        await OpenAsync(page, engine, before: FromAnotherPageAsync);
        if (page == "Live")
        {
            await PressAsync("press");
            await Expect(Box("count")).ToContainTextAsync("pressed 1");
        }

        var before = await LeaveSomethingBehindAsync();
        foreach (var (way, go) in WaysOut)
        {
            await OpenDialogAsync("words");
            await ExpectStepAsync();
            await go("words");
            await ExpectClosedAsync("words");
            Assert.Equal($"{way}: {before}", $"{way}: {await BehindAsync()}");
        }

        await OpenDialogAsync("words");
        await BackAsync();
        await ExpectClosedAsync("words");
        await Page.EvaluateAsync("history.forward()");
        await ExpectStepAsync();
        await Page.WaitForTimeoutAsync(300);
        Assert.Equal(before, await BehindAsync());
        Assert.Empty(Asked);
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithNothingTypedItClosesAndWithWordsInItEveryWayOutAsks(Engine engine)
    {
        await OpenAsync("Live", engine);
        foreach (var (_, go) in WaysOut)
        {
            await OpenDialogAsync("asks");
            await ExpectFocusAsync("comment");
            await go("asks");
            await ExpectClosedAsync("asks");
        }

        await OpenDialogAsync("asks");
        await Page.Keyboard.TypeAsync("half a comment");
        foreach (var (way, go) in WaysOut)
        {
            await go("asks");
            await ExpectFocusAsync("Keep editing");
            await Expect(Page.Locator("#asks .ask")).ToContainTextAsync("Discard this comment?");
            await ExpectOpenAsync("asks");
            await ExpectStepAsync();
            if (way == "Escape") await Page.Keyboard.PressAsync("Escape");
            else if (way == "Back") await Page.Locator("#beneath").ClickAsync();
            else await Button("Keep editing").ClickAsync();
            await ExpectFocusAsync("comment");
            await Expect(Page.Locator("#asks .ask")).ToBeHiddenAsync();
        }

        await Expect(Box("comment")).ToHaveValueAsync("half a comment");
        await Page.Keyboard.PressAsync("Escape");
        await Button("Discard").ClickAsync();
        await ExpectClosedAsync("asks");
        await Expect(Box("typed")).ToHaveTextAsync("");
        await OpenDialogAsync("asks");
        await Expect(Box("comment")).ToHaveValueAsync("");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("asks");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatLeadsOnInsideItAsksForTheWordsItWouldTakeAwayAndThenGoesThere(Engine engine)
    {
        await OpenAsync("LiveOnwards", engine);
        var (comment, answer) = (Page.Locator("#comment textarea"), Page.Locator("#answer textarea"));
        await OpenDialogAsync("chart");
        foreach (var id in new[] { "next", "cancel", "thread" }) await PressAsync(id);
        await Expect(Box("went")).ToHaveTextAsync("next. cancel. thread. ");

        await comment.ClickAsync();
        await Page.Keyboard.TypeAsync("half a comment");
        await Page.GetByRole(AriaRole.Tab, new PageGetByRoleOptions { Name = "Steps" }).ClickAsync();
        await Expect(comment).ToBeHiddenAsync();
        await PressAsync("next");
        await ExpectItAsksAsync();
        await Button("Keep editing").ClickAsync();
        await Expect(comment).ToBeFocusedAsync();
        await Expect(comment).ToHaveValueAsync("half a comment");
        await PressAsync("cancel");
        await Expect(Box("went")).ToHaveTextAsync("next. cancel. thread. cancel. ");

        await answer.ClickAsync();
        await Page.Keyboard.TypeAsync("half an answer");
        await PressAsync("thread");
        await ExpectItAsksAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(answer).ToBeFocusedAsync();
        await PressAsync("thread");
        await ExpectItAsksAsync();
        await Button("Discard").ClickAsync();
        await Expect(Box("went")).ToHaveTextAsync("next. cancel. thread. cancel. thread. ");
        await Expect(answer).ToHaveValueAsync("");
        await Expect(comment).ToHaveValueAsync("half a comment");

        await PressAsync("next");
        await ExpectItAsksAsync();
        await Button("Discard").ClickAsync();
        await Expect(Box("went")).ToHaveTextAsync("next. cancel. thread. cancel. thread. next. ");
        await Expect(comment).ToHaveValueAsync("");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("chart");

        async Task ExpectItAsksAsync()
        {
            await ExpectFocusAsync("Keep editing");
            await Expect(Page.Locator("#chart > .foot > .ask")).ToContainTextAsync("Discard this comment?");
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    public async Task WhatAFormInItIsSavingIsNotAskedForAndTheQuestionThatStandsThereGoes(Engine engine)
    {
        await OpenAsync("LiveSavesInADialog", engine);
        var (question, x) = (Page.Locator("#chart > .foot > .ask"), Page.Locator("#chart > .head > .piu-iconbtn"));
        await OpenDialogAsync("chart");
        await Page.Keyboard.TypeAsync("991204");
        Line.Hold();
        await Page.Locator("[data-saves]").ClickAsync();
        await x.ClickAsync();
        await Expect(question).ToBeVisibleAsync();
        await ExpectFocusAsync("Keep editing");

        Line.LetGo();
        await Expect(question).ToBeHiddenAsync();
        await ExpectOpenAsync("chart");
        await PressAsync("fail");
        await Expect(Page.Locator("#form [role=alert]")).ToBeVisibleAsync();
        await x.ClickAsync();
        await ExpectFocusAsync("Keep editing");
        await Button("Keep editing").ClickAsync();
        await Page.Locator("[data-saves]").ClickAsync();
        await Expect(Page.Locator("#form[aria-busy=true]")).ToBeVisibleAsync();

        await x.ClickAsync();

        await ExpectClosedAsync("chart");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALinkThatLeavesThePageAsksForHalfWrittenWordsAndOneThatLosesNothingDoesNot(Engine engine)
    {
        await OpenAsync("LiveOnwards", engine);
        await OpenDialogAsync("chart");
        await Box("player").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Lab/Rows$", RegexOptions.None, TimeSpan.FromSeconds(1)));

        await Page.GotoAsync("/Lab/LiveOnwards");
        await Expect(Box("ticks")).Not.ToHaveTextAsync("0");
        await Page.EvaluateAsync("""
            window.passed = [];
            document.addEventListener('click', e => { const link = e.target.closest('a'); if (link && (link.id !== 'player' || e.ctrlKey)) { e.preventDefault(); passed.push(link.id); } });
            """);
        await OpenDialogAsync("chart");
        var comment = Page.Locator("#comment textarea");
        await comment.ClickAsync();
        await Page.Keyboard.TypeAsync("half a comment");

        foreach (var id in new[] { "beside", "file", "here" }) await Box(id).ClickAsync();
        await Box("player").ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.Control] });
        Assert.Equal(["beside", "file", "here", "player"], await Page.EvaluateAsync<string[]>("passed"));
        await Expect(Page.Locator("#chart > .foot > .ask")).ToBeHiddenAsync();

        await Box("player").ClickAsync();
        await ExpectFocusAsync("Keep editing");
        await Button("Keep editing").ClickAsync();
        await Expect(comment).ToBeFocusedAsync();
        await Expect(comment).ToHaveValueAsync("half a comment");

        await Box("player").ClickAsync();
        await ExpectFocusAsync("Keep editing");
        await Button("Discard").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Lab/Rows$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData("Plain", Engine.Chrome)]
    [InlineData("Live", Engine.Chrome)]
    [InlineData("Plain", Engine.Safari)]
    [InlineData("Live", Engine.Safari)]
    public async Task OneThatOnlyItsButtonClosesStaysAndBackStaysOnThePage(string page, Engine engine)
    {
        await OpenAsync(page, engine);
        var before = await LeaveSomethingBehindAsync();
        await OpenDialogAsync("only");
        await Expect(Page.Locator("#only > .head > .piu-iconbtn")).ToBeHiddenAsync();

        for (var i = 0; i < 3; i++) await Page.Keyboard.PressAsync("Escape");
        await Page.Mouse.ClickAsync(5, 300);
        for (var i = 0; i < 3; i++) await BackAsync();
        await FramesAsync(5);
        await ExpectOpenAsync("only");
        Assert.Equal(before, await BehindAsync());

        await Button("Got it").ClickAsync();
        await ExpectClosedAsync("only");
        Assert.Equal(before, await BehindAsync());
        Assert.Empty(Asked);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItOpensOnItsTitleAndTheFocusComesBackToWhatOpenedIt(Engine engine)
    {
        await OpenAsync("Plain", engine);
        foreach (var open in new Func<Task>[] { () => Page.Keyboard.PressAsync("Enter"), () => PressAsync("open-side") })
        {
            await Box("open-side").FocusAsync();
            await open();
            await ExpectFocusAsync("side-t");
            await Page.Keyboard.PressAsync("Escape");
            await ExpectFocusAsync("open-side");
            await Box("word").FocusAsync();
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task OneGivesWayToTheNextAndComesBackAsItWas(Engine engine)
    {
        await OpenAsync("Live", engine);
        await OpenDialogAsync("one");
        await Box("open-two").ScrollIntoViewIfNeededAsync();
        var at = await ScrolledAsync("one");
        Assert.True(at > 0);

        await PressAsync("open-two");
        await ExpectOpenAsync("two");
        await ExpectClosedAsync("one");
        await Page.Locator("#two [data-back]").ClickAsync();
        await ExpectOpenAsync("one");
        await ExpectClosedAsync("two");
        await ExpectFocusAsync("open-two");
        Assert.Equal(at, await ScrolledAsync("one"));
        await Expect(Box("heard")).ToHaveTextAsync("one opened. one closed. two opened. back. two closed. one opened.");

        await PressAsync("open-two");
        await ExpectOpenAsync("two");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("two");
        await ExpectClosedAsync("one");
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    public async Task ThePageOpensOneFromCodeClosesItAndLeadsToTheNext(Engine engine)
    {
        await OpenAsync("Live", engine);
        for (var i = 0; i < 2; i++)
        {
            await PressAsync("load");
            await ExpectOpenAsync("loaded");
            await Page.Keyboard.PressAsync("Escape");
            await Expect(Box("heard")).ToHaveTextAsync(string.Concat(Enumerable.Repeat("loaded closed. ", i + 1)).Trim());
        }

        await PressAsync("load");
        await PressAsync("go-on");
        await ExpectOpenAsync("next");
        await ExpectClosedAsync("loaded");
        await Page.Locator("#next [data-back]").ClickAsync();
        await ExpectOpenAsync("loaded");
        await ExpectClosedAsync("next");
        await PressAsync("save");
        await ExpectClosedAsync("loaded");
    }

    [Theory]
    [Trait("Verifies", "LIB-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneThatClosesInTheMomentItOpensCanBeOpenedAgain(Engine engine)
    {
        await OpenAsync("Live", engine);
        await Box("loaded").EvaluateAsync("box => new MutationObserver((_, watch) => { watch.disconnect(); box.close(); }).observe(box, { attributes: true, attributeFilter: ['open'] })");

        await PressAsync("load");
        await Expect(Box("heard")).ToHaveTextAsync("loaded closed.");

        await PressAsync("load");
        await ExpectOpenAsync("loaded");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABackInTheMomentThePageTakesTheDialogAwayLeavesThePageToo(Engine engine)
    {
        await OpenAsync("Live", engine, before: async page =>
        {
            await page.AddInitScriptAsync("{ const real = window.setTimeout; window.setTimeout = (what, ms, ...more) => real(what, ms || 300, ...more); }");
            await FromAnotherPageAsync(page);
        });
        await PressAsync("show");
        await ExpectOpenAsync("gone");
        await ExpectStepAsync();
        await Page.EvaluateAsync("""
            () => new MutationObserver((_, watch) => { if (document.getElementById('gone')) return; watch.disconnect(); history.back(); })
              .observe(document, { childList: true, subtree: true })
            """);

        await PressAsync("go");

        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AfterOneThePageTookAwayOneBackLeavesThePage(Engine engine)
    {
        await OpenAsync("Live", engine, before: FromAnotherPageAsync);
        await PressAsync("show");
        await ExpectOpenAsync("gone");
        await ExpectStepAsync();

        await PressAsync("go");

        await Expect(Box("gone")).ToHaveCountAsync(0);
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAddressThePageMadeWhileItWasOpenIsThePagesToHear(Engine engine)
    {
        await OpenAsync("Live", engine);
        await Page.EvaluateAsync("window.heard = []; addEventListener('popstate', () => { heard.push(location.search); })");
        await OpenDialogAsync("side");
        await ExpectStepAsync();
        await Page.EvaluateAsync("history.pushState(null, '', '/Lab/Live?type=d')");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("side");

        await Page.EvaluateAsync("history.back()");
        await Page.WaitForFunctionAsync("heard.length === 1 && heard[0] === ''");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    public async Task OnAPhoneItComesUpFromTheFootAndAPullClosesIt(Engine engine)
    {
        await OpenAsync("Live", engine, phone: true);
        foreach (var id in new[] { "one", "side" })
        {
            await OpenDialogAsync(id);
            var box = (await Box(id).BoundingBoxAsync())!;
            Assert.Equal((0, 390, 800), (box.X, box.Width, Math.Round(box.Y + box.Height)));
            Assert.Equal(390, await Box(id).EvaluateAsync<int>("box => box.scrollWidth"));

            await PullAsync(id, 40, 30);
            await FramesAsync(20);
            Assert.Equal(box.Y, (await Box(id).BoundingBoxAsync())!.Y, 1f);

            await PullAsync(id, id == "one" ? 40 : 5, 150);
            await ExpectClosedAsync(id);
        }

        await OpenDialogAsync("only");
        await PullAsync("only", 30, 150);
        await FramesAsync(5);
        await ExpectOpenAsync("only");
        Assert.Empty(Asked);
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    public async Task OnAPhoneTooOldToSayWhatIsDrawnAPullClosesItToo(Engine engine)
    {
        await OpenAsync("Plain", engine, phone: true, page => page.AddInitScriptAsync("delete Element.prototype.checkVisibility"));
        await OpenDialogAsync("side");

        await PullAsync("side", 40, 150);

        await ExpectClosedAsync("side");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneAPullWithWordsInItAsks(Engine engine)
    {
        await OpenAsync("Live", engine, phone: true);
        await OpenDialogAsync("asks");
        await Page.Keyboard.TypeAsync("half a comment");
        var foot = (await Box("asks").BoundingBoxAsync())!;

        await PullAsync("asks", 40, 200);

        await ExpectFocusAsync("Keep editing");
        await FramesAsync(20);
        var after = (await Box("asks").BoundingBoxAsync())!;
        Assert.Equal(foot.Y + foot.Height, after.Y + after.Height, 1f);
        await Expect(Box("comment")).ToHaveValueAsync("half a comment");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task OnAPhoneALongOneScrollsInsideAndThePageBehindStays(Engine engine)
    {
        await OpenAsync("Live", engine, phone: true);
        await OpenDialogAsync("long");
        var box = (await Box("long").BoundingBoxAsync())!;
        Assert.InRange(box.Y, 40, 200);

        await PullAsync("long", 400, -250);

        await Page.WaitForFunctionAsync("document.querySelector('#long > .body').scrollTop > 100");
        Assert.Equal(0, await Page.EvaluateAsync<int>("scrollY"));
        await ExpectOpenAsync("long");
        await Expect(Page.Locator("#long > .foot")).ToBeInViewportAsync();
        await Expect(Page.Locator("#long > .body")).ToHaveAttributeAsync("tabindex", "0");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task OnAPhoneItStandsOnTheKeyboard(Engine engine)
    {
        await OpenAsync("Live", engine, phone: true);
        await OpenDialogAsync("asks");

        await Page.EvaluateAsync("Object.defineProperty(visualViewport, 'height', { get: () => innerHeight - 336, configurable: true }); visualViewport.dispatchEvent(new Event('resize'))");
        Assert.Equal(800 - 336, await FootAsync());
        await Expect(Page.Locator("#asks > .foot")).ToBeInViewportAsync();

        await Page.EvaluateAsync("delete visualViewport.height; visualViewport.dispatchEvent(new Event('resize'))");
        Assert.Equal(800, await FootAsync());
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ABrowserThatKnowsNoCommandsOpensAndClosesItAllTheSame(Engine engine)
    {
        await OpenAsync("Live", engine, before: page => page.AddInitScriptAsync("""
            delete HTMLButtonElement.prototype.commandForElement;
            delete HTMLButtonElement.prototype.command;
            document.addEventListener('click', e => { if (e.target.closest('[command]')) e.preventDefault(); }, true);
            """));
        foreach (var (_, go) in WaysOut)
        {
            await OpenDialogAsync("asks");
            await go("asks");
            await ExpectClosedAsync("asks");
        }

        await OpenDialogAsync("asks");
        await Page.Keyboard.TypeAsync("half a comment");
        await Page.Locator("#asks > .foot > .piu-btn").ClickAsync();
        await ExpectFocusAsync("Keep editing");
    }

    private Task<bool> IsOpenBeforeThePressIsOverAsync(string id) => Page.EvaluateAsync<bool>(
        "id => { document.getElementById(`open-${id}`).click(); return document.getElementById(id).matches(':modal'); }", id);

    private async Task<string> LeaveSomethingBehindAsync()
    {
        await Box("word").FillAsync("typed here");
        await Page.Locator("#fold summary").ClickAsync();
        await Page.EvaluateAsync("window.stepsHeard = 0; addEventListener('popstate', () => { stepsHeard++; })");
        var behind = await BehindAsync();
        Assert.Contains("typed here, open, 0 steps heard", behind);
        return behind;
    }

    private Task<string> BehindAsync() => Page.EvaluateAsync<string>("""
        () => `${document.querySelector('#count').textContent}, ${document.querySelector('#word').value}, ${document.querySelector('#fold').open ? 'open' : 'shut'}, ${stepsHeard} steps heard, ${location.href}`
        """);

    private Task<int> ScrolledAsync(string id) => Page.Locator($"#{id} > .body").EvaluateAsync<int>("body => body.scrollTop");

    private Task<int> FootAsync() => Box("asks").EvaluateAsync<int>("box => Math.round(box.getBoundingClientRect().bottom)");
}
