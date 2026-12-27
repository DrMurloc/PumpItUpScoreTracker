using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class MenuAndBoxTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string NotesWhatComes = """
        (() => {
          const nameOf = at => at === window ? 'the window' : at === document ? 'the page' : at.id ? `#${at.id}` : `${at.cloneNode(false).outerHTML.slice(0, 80)} in #${at.closest('[id]')?.id}`;
          const note = (what, at) => { sessionStorage.saw = `${sessionStorage.saw ?? ''}${new Date().toISOString().slice(14, 23)} ${what}, ${nameOf(at)}\n`; };
          for (const type of ['pointerdown', 'pointerup', 'pointercancel', 'click', 'beforetoggle', 'toggle', 'focusin', 'scroll', 'resize', 'pagehide'])
            addEventListener(type, e => {
              note(e.newState ? `${type} to ${e.newState}` : type, e.target);
              if (type === 'click') setTimeout(() => { if (e.defaultPrevented) note('that click was prevented', e.target); });
            }, true);
        })();
        """;

    private ILocator Open => Page.Locator(".piu-float:popover-open");

    [Theory]
    [Trait("Verifies", "LIB-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMenuAnswersTheKeyboard(Engine engine)
    {
        await OpenAsync("Live", engine);
        await Button("Your comment").FocusAsync();

        foreach (var (key, on) in new[]
                 {
                     ("ArrowDown", "Edit"), ("ArrowDown", "Copy link"), ("ArrowDown", "Report"), ("ArrowDown", "Delete"), ("ArrowDown", "Edit"), ("ArrowUp", "Delete"),
                     ("Home", "Edit"), ("End", "Delete"), ("c", "Copy link"), ("d", "Delete"), ("Escape", "Your comment"), ("Enter", "Edit"), ("Escape", "Your comment"), ("Space", "Edit")
                 })
        {
            await Page.Keyboard.PressAsync(key);
            await ExpectFocusAsync(on);
        }

        await Page.Keyboard.PressAsync("Tab");
        await Expect(Open).ToHaveCountAsync(0);
        await ExpectFocusAsync("compete");

        await PressAsync("sort");
        await ExpectFocusAsync("BPM");
        await Expect(Open).ToHaveCountAsync(1);
        await PressAsync("more");
        await Expect(Page.Locator(".piu-pop:popover-open")).ToHaveCountAsync(1);
        await Expect(Open).ToHaveCountAsync(1);
    }

    [Theory]
    [Trait("Verifies", "LIB-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALinkInAMenuNeedsNoConnectionAndOpensANewTabWhenAsked(Engine engine)
    {
        await OpenAsync("Plain", engine);
        await PressAsync("compete");
        var rivals = Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = "Rivals" });

        var tab = await Page.Context.RunAndWaitForPageAsync(() => rivals.ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] }));
        await Expect(tab).ToHaveURLAsync($"{Line.Address}Lab/Plain?rivals");
        await tab.CloseAsync();

        await PressAsync("compete");
        await rivals.ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Plain?rivals");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARowShutsTheMenuAndActsAndOneThatIsOffStays(Engine engine)
    {
        await OpenAsync("Live", engine);
        await Button("Your comment").ClickAsync();
        await StillAsync(Open);
        await Row("Report").ClickAsync(new LocatorClickOptions { Force = true });
        await FramesAsync(5);
        await Expect(Open).ToHaveCountAsync(1);

        await Row("Edit").ClickAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Box("done")).ToHaveTextAsync("0 filled, 1 done");

        await Button("Your comment").ClickAsync();
        await Row("Delete").ClickAsync();
        await ExpectOpenAsync("words");
        await Expect(Open).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocusAsync("Your comment");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatARowCopiedShowsOnTheMenusButtonForAMoment(Engine engine)
    {
        await OpenAsync("Plain", engine, before: page => page.Clock.InstallAsync(), ownClipboard: true);
        await StopTheClockAsync();
        var (button, tip) = (Button("Your comment"), Page.Locator(".piu-tip[data-said]:popover-open"));
        var width = (await button.BoundingBoxAsync())!.Width;
        await button.ClickAsync();
        await Row("Copy link").ClickAsync();

        await Expect(tip).ToHaveTextAsync("Copied");
        await Expect(button.Locator("svg[data-tick]")).ToBeVisibleAsync();
        await Expect(button.Locator("svg:not([data-tick])")).ToBeHiddenAsync();
        await Page.Clock.RunForAsync(1_000);
        await Expect(Page.Locator("body > .piu-hide[role=status]")).ToHaveTextAsync("Copied");
        Assert.Equal(width, (await button.BoundingBoxAsync())!.Width);
        if (engine == Engine.Chrome)
        {
            await Page.Context.GrantPermissionsAsync(["clipboard-read"]);
            Assert.Equal("https://example.com/odin", await Page.EvaluateAsync<string>("navigator.clipboard.readText()").WaitAsync(LongerThanItEverTakes));
        }

        await Page.Clock.RunForAsync(1_000);
        await Expect(tip).ToHaveCountAsync(0);
        await Expect(button.Locator("svg[data-tick]")).ToHaveCountAsync(0);
        await Expect(button.Locator("svg")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABoxStaysThroughRedrawsAndThePageHearsItOpen(Engine engine)
    {
        await OpenAsync("Live", engine);
        await Box("more").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("done")).ToHaveTextAsync("1 filled, 0 done");
        var ticks = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("ticks => +document.querySelector('#ticks').textContent > ticks + 1 && document.querySelector('#in-box').textContent === `tick ${document.querySelector('#ticks').textContent}`", ticks);
        await Expect(Open).ToHaveCountAsync(1);
        await Expect(Box("more")).ToHaveAttributeAsync("aria-expanded", "true");

        await Page.Keyboard.PressAsync("Tab");
        await ExpectFocusAsync("Rest");
        await Expect(Open).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Box("more")).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(Box("done")).ToHaveTextAsync("1 filled, 0 done");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABoxThatGrowsStaysInTheWindow(Engine engine)
    {
        await OpenAsync("Plain", engine);
        await Page.EvaluateAsync("scrollTo(0, 0); document.querySelector('main').style.paddingTop = `${innerHeight - document.querySelector('#more').getBoundingClientRect().bottom - 130}px`");
        await PressAsync("more");
        await StillAsync(Open);
        var button = (await Box("more").BoundingBoxAsync())!;
        Assert.True((await Open.BoundingBoxAsync())!.Y > button.Y);

        await Open.Locator(".in").EvaluateAsync("into => into.insertAdjacentHTML('beforeend', '<p style=\"height: 240px\"></p>')");

        await Page.WaitForFunctionAsync("top => { const box = document.querySelector('.piu-float:popover-open').getBoundingClientRect(); return box.height > 240 && box.bottom <= top && box.top >= 0; }", (double)button.Y);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneAWideBoxAndALongMenuComeUpFromTheFoot(Engine engine)
    {
        await OpenAsync("Live", engine, phone: true, before: page => page.AddInitScriptAsync(NotesWhatComes));
        foreach (var (opener, name, kind) in new[] { ("wide", "Your peers", "dialog"), ("sort", "Sort by", "menu") })
        {
            await PressAsync(opener);
            await ExpectItCameUpAsync(kind);
            await StillAsync(Open);
            var sheet = (await Open.BoundingBoxAsync())!;
            Assert.Equal((0, 390, 800), (sheet.X, sheet.Width, Math.Round(sheet.Y + sheet.Height)));
            await Expect(Open).ToHaveAttributeAsync("aria-label", name);
            if (kind == "dialog") await Expect(Open.GetByText(name)).ToBeVisibleAsync();

            var press = (await Box("press").BoundingBoxAsync())!;
            await Page.Touchscreen.TapAsync(press.X + 10, press.Y + 10);
            await Expect(Open).ToHaveCountAsync(0);
            await Expect(Box("count")).ToContainTextAsync("pressed 0");
        }

        await PressAsync("compete");
        await StillAsync(Open);
        Assert.InRange((await Open.BoundingBoxAsync())!.Width, 100, 300);
        await Page.Keyboard.PressAsync("Escape");
        await PressAsync("press");
        await Expect(Box("count")).ToContainTextAsync("pressed 1");
    }

    private async Task ExpectItCameUpAsync(string kind)
    {
        try
        {
            await Expect(Open).ToHaveAttributeAsync("role", kind);
        }
        catch (PlaywrightException problem)
        {
            Assert.Fail($"{problem.Message}\nWhat the page saw:\n{await Page.EvaluateAsync<string>("sessionStorage.saw ?? 'nothing at all'")}");
        }
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneAPullTakesItDownAgain(Engine engine)
    {
        await OpenAsync("Live", engine, phone: true);
        foreach (var opener in new[] { "wide", "sort" })
        {
            await PressAsync(opener);
            await Expect(Page.Locator("[data-sheet]:popover-open")).ToHaveCountAsync(1);
            await StillAsync(Open);
            var top = (await Open.BoundingBoxAsync())!.Y;

            await PullDownFromAsync(top + 10, 150);

            await Expect(Open).ToHaveCountAsync(0);
        }
    }

    [Theory]
    [InlineData(false, Engine.Chrome)]
    [InlineData(true, Engine.Chrome)]
    [InlineData(false, Engine.Safari)]
    [InlineData(true, Engine.Safari)]
    public async Task AMenuInADialogIsTheFirstToGo(bool phone, Engine engine)
    {
        await OpenAsync("Live", engine, phone);
        await OpenDialogAsync("side");
        await Button("In here").ClickAsync();
        await ExpectFocusAsync("BPM");

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Open).ToHaveCountAsync(0);
        await ExpectFocusAsync("In here");
        await ExpectOpenAsync("side");

        await Button("In here").ClickAsync();
        await StillAsync(Open);
        var title = (await Page.Locator("#side h2").BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(title.X + 5, phone ? 20 : title.Y + 5);
        await Expect(Open).ToHaveCountAsync(0);
        await FramesAsync(5);
        await ExpectOpenAsync("side");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("side");
    }

    private ILocator Row(string words) => Page.GetByRole(AriaRole.Menuitem, new PageGetByRoleOptions { Name = words });
}
