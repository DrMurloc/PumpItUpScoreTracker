using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ChoiceTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WhatASetShows = """
        window.shown = id => {
          const set = document.getElementById(id), list = set.querySelector('select'), slides = [...set.querySelectorAll('input[type=range]')], tab = set.querySelector('[role=tab][aria-selected=true]');
          if (tab) return tab.firstChild.textContent.trim(); if (list) return list.value; if (slides.length) return slides.map(slide => slide.value).join(' to ');
          return [...set.querySelectorAll('input:checked')].map(box => box.type === 'radio' ? box.value : box.closest('.piu-chip')?.textContent.trim() ?? 'on').join(', ');
        };
        """;

    private const string FramesUntilItRedrewThreeTimes = """
        id => new Promise(done => {
          const seen = [], ticks = document.getElementById('ticks'), from = +ticks.textContent;
          const look = () => { const now = shown(id); if (seen.at(-1) !== now) seen.push(now); if (+ticks.textContent > from + 3) done(seen); else requestAnimationFrame(look); }; look();
        })
        """;

    public static TheoryData<Engine, string, string, string, string> EveryKind => Both([
        ("taken", "Weekly", "Weekly", "Weekly"), ("chips", "Remix", "Arcade, Remix", "Arcade, Remix"), ("card", "Weekly", "Weekly", "Weekly"), ("switch", "", "on", "True"), ("box", "", "on", "True"),
        ("list", "Weekly", "Weekly", "Weekly"), ("span", "ArrowRight", "20 to 65", "20 to 65"), ("mix", "XX", "XX", "XX"), ("cells", "Phoenix", "Phoenix", "Phoenix"), ("tab", "Comments", "Comments", "comments")
    ]);

    public static TheoryData<Engine, string, string, string, string> EveryRefusal => Both([
        ("refused", "Weekly", "Weekly", "Daily"), ("stubborn", "Remix", "Arcade, Remix", "Arcade"), ("broken", "", "on", ""), ("shut", "Weekly", "Weekly", "Daily"), ("fixed", "ArrowRight", "20 to 65", "20 to 60"),
        ("held", "XX", "XX", "Phoenix2"), ("kept", "Comments", "Comments", "Scores")
    ]);

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [MemberData(nameof(EveryKind))]
    public async Task APickShowsBeforeTheServerHasAnswered(Engine engine, string id, string pick, string shows, string holds)
    {
        await OpenChoicesAsync(engine);
        Line.Hold();

        await PickAsync(id, pick);
        await ExpectShownAsync(id, shows);
        Assert.NotEqual(holds, await Box($"{id}-holds").TextContentAsync());

        Line.LetGo();
        await Expect(Box($"{id}-holds")).ToHaveTextAsync(holds);
        Assert.Equal([shows], await FramesAsync(id));
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [MemberData(nameof(EveryRefusal))]
    public async Task OneThatIsRefusedGoesBackAndWhereThePageSaysWhyItStandsThere(Engine engine, string id, string pick, string shows, string back)
    {
        await OpenChoicesAsync(engine);
        Line.Hold();
        await PickAsync(id, pick);
        await ExpectShownAsync(id, shows);

        Line.LetGo();
        await ExpectShownAsync(id, back);

        if (id is "refused" or "broken" or "shut") await Expect(Box(id).GetByRole(AriaRole.Alert)).ToHaveTextAsync(Choices.Failed);
        Assert.Equal([back], await FramesAsync(id));
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task QuickChangesOfMindEndOnTheLastOneAndNeverFlickBack(Engine engine)
    {
        await OpenChoicesAsync(engine);

        foreach (var period in new[] { "Weekly", "Monthly", "Daily", "Monthly" }) await PickAsync("taken", period);
        Assert.Equal(["Monthly"], await FramesAsync("taken"));
        await Expect(Box("taken-holds")).ToHaveTextAsync("Monthly");

        foreach (var type in new[] { "Remix", "Full song", "Arcade", "Remix" }) await PickAsync("chips", type);
        Assert.Equal(["Full song"], await FramesAsync("chips"));
        await Expect(Box("chips-holds")).ToHaveTextAsync("Full song");
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APageThatTakesItsTimeOverAPickKeepsItOnThroughEveryRedraw(Engine engine)
    {
        await OpenChoicesAsync(engine);

        await PickAsync("slow", "Weekly");
        Assert.Equal(["Weekly"], await FramesAsync("slow"));
        await Expect(Box("slow-holds")).ToHaveTextAsync("Weekly");

        await PickAsync("slow", "Monthly");
        await PickAsync("slow", "Daily");
        Assert.Equal(["Daily"], await FramesAsync("slow"));
        await Expect(Box("slow-holds")).ToHaveTextAsync("Daily");
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APickThatWentDownWithTheLineIsTakenBackOnceTheLineIsBack(Engine engine)
    {
        await OpenChoicesAsync(engine);
        Line.Hold();
        foreach (var (id, pick) in new[] { ("taken", "Weekly"), ("chips", "Remix"), ("switch", ""), ("list", "Weekly"), ("cells", "Phoenix") }) await PickAsync(id, pick);

        Line.Cut();
        await Expect(Page.Locator("html[data-offline]")).ToHaveCountAsync(1);
        await ExpectShownAsync("taken", "Weekly");
        Line.Restore();
        await Expect(Page.Locator("html[data-offline]")).ToHaveCountAsync(0);

        foreach (var (id, holds) in new[] { ("taken", "Daily"), ("chips", "Arcade"), ("switch", ""), ("list", "Daily"), ("cells", "Phoenix2") }) await ExpectShownAsync(id, holds);
        await PickAsync("taken", "Monthly");
        await Expect(Box("taken-holds")).ToHaveTextAsync("Monthly");
        await ExpectShownAsync("taken", "Monthly");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AllAndNoneTurnTheWholeSetAndTheLastOneOfASetThatNeedsOneStays(Engine engine)
    {
        await OpenChoicesAsync(engine);
        await Box("chips").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "All" }).ClickAsync();
        await ExpectShownAsync("chips", "Arcade, Short cut, Full song, Remix");
        await Expect(Box("chips-holds")).ToHaveTextAsync("Arcade, Full song, Remix, Short cut");
        await Box("chips").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "None" }).ClickAsync();
        await Expect(Box("chips-holds")).ToHaveTextAsync("");
        await ExpectShownAsync("chips", "");

        await PickAsync("last", "Remix");
        await PickAsync("last", "Arcade");
        await Expect(Box("last").GetByRole(AriaRole.Status)).ToHaveTextAsync("One of them stays on.");
        await Expect(Box("last").Locator(".help")).ToBeHiddenAsync();
        await Expect(Box("last-holds")).ToHaveTextAsync("Arcade");
        Assert.Equal(["Arcade"], await FramesAsync("last"));

        await PickAsync("last", "Remix");
        await Expect(Box("last").Locator(".help")).ToHaveTextAsync("A draw needs one.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APartOfAPageKeepsWhatWasTypedInItAndTheOldOneStaysUntilTheNewOneIsThere(Engine engine)
    {
        await OpenChoicesAsync(engine);
        await Box("tab-scores").FillAsync("Typed");
        Line.Hold();

        await PickAsync("tab", "Comments");
        await Expect(Box("tab").GetByRole(AriaRole.Tab, new LocatorGetByRoleOptions { Name = "Comments" })).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(Box("tab-scores")).ToBeVisibleAsync();
        await Expect(Box("tab").Locator("[role=tabpanel][inert][data-load=replacing]")).ToHaveCountAsync(1);

        Line.LetGo();
        await Expect(Box("tab-comments")).ToBeVisibleAsync();
        await Expect(Box("tab-scores")).ToBeHiddenAsync();
        await PickAsync("tab", "Scores");
        await Expect(Box("tab-scores")).ToHaveValueAsync("Typed");
        await Expect(Box("tab-scores")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowsGoRoundTheTabsAndTheTabKeyGoesIntoTheOpenPart(Engine engine)
    {
        await OpenChoicesAsync(engine);
        await Box("tab").GetByRole(AriaRole.Tab, new LocatorGetByRoleOptions { Name = "Scores" }).FocusAsync();

        foreach (var (key, tab) in new[] { ("ArrowLeft", "Stats"), ("ArrowRight", "Scores"), ("End", "Stats"), ("Home", "Scores"), ("ArrowRight", "Comments") })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(Box("tab").GetByRole(AriaRole.Tab, new LocatorGetByRoleOptions { Name = tab })).ToBeFocusedAsync();
            await ExpectShownAsync("tab", tab);
        }

        await Expect(Box("tab-comments")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Tab");
        await ExpectFocusAsync("tab-comments");
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome, "row", "Weekly", "Weekly", "Daily")]
    [InlineData(Engine.Safari, "row", "Weekly", "Weekly", "Daily")]
    [InlineData(Engine.Chrome, "rowed", "", "on", "")]
    [InlineData(Engine.Safari, "rowed", "", "on", "")]
    public async Task ARowThatCouldNotSaveGoesBackSaysSoAndTriesTheSamePickAgain(Engine engine, string id, string pick, string shows, string back)
    {
        await OpenChoicesAsync(engine);
        var says = Box(id).GetByRole(AriaRole.Status);

        await PickAsync(id, pick);
        await ExpectShownAsync(id, shows);
        await Expect(says).ToHaveTextAsync("Saving");
        await Expect(Box(id).GetByRole(AriaRole.Alert)).ToHaveTextAsync("That didn’t save. Try again");
        await ExpectShownAsync(id, back);

        await Box(id).GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Try again" }).ClickAsync();
        await ExpectShownAsync(id, shows);
        await Expect(says).ToHaveTextAsync("Saved");
        await Expect(Box(id).Locator(".said")).ToBeHiddenAsync();
        await ExpectShownAsync(id, shows);
        await Expect(Box(id).GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AHandleStaysUnderTheHandThroughEveryRedrawAndIsHeardOnceItIsLetGo(Engine engine)
    {
        await OpenChoicesAsync(engine);
        await Box("span").ScrollIntoViewIfNeededAsync();
        var (hand, track) = (await Box("span").Locator("[data-thumb=to] + .hand").BoundingBoxAsync(), await Box("span").Locator(".track").BoundingBoxAsync());
        var (x, y) = (hand!.X + hand.Width / 2, hand.Y + hand.Height / 2);

        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(track!.X + track.Width - 1, y, new MouseMoveOptions { Steps = 5 });
        await ExpectShownAsync("span", "20 to 100");
        Assert.Equal(["20 to 100"], await FramesAsync("span"));
        await Expect(Box("span").Locator("output")).ToHaveTextAsync("20 to 100");
        await Expect(Box("span-holds")).ToHaveTextAsync("20 to 60");

        await Page.Mouse.UpAsync();
        await Expect(Box("span-holds")).ToHaveTextAsync("20 to 100");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheKeysMoveAHandleAStepTenStepsOrToTheOther(Engine engine)
    {
        await OpenChoicesAsync(engine);
        await Box("span").Locator("[data-thumb=from]").FocusAsync();

        foreach (var (key, shows) in new[] { ("ArrowRight", "25 to 60"), ("ArrowLeft", "20 to 60"), ("End", "60 to 60"), ("PageDown", "10 to 60"), ("Home", "0 to 60") })
        {
            await Page.Keyboard.PressAsync(key);
            await ExpectShownAsync("span", shows);
        }

        await Expect(Box("span-holds")).ToHaveTextAsync("0 to 60");
    }

    [Fact]
    public async Task AFingerThatScrollsThePageOverASliderDoesNotMoveIt()
    {
        await OpenChoicesAsync(Engine.Chrome, phone: true);
        await Page.EvaluateAsync("document.querySelector('#span .track').scrollIntoView({ block: 'center', behavior: 'instant' })");
        var track = (await Box("span").Locator(".track").BoundingBoxAsync())!;
        var was = await Page.EvaluateAsync<double>("scrollY");

        await PullDownFromAsync(track.Y + track.Height / 2, 200);

        Assert.True(await Page.EvaluateAsync<double>("scrollY") < was - 60, "the page didn't scroll");
        await ExpectShownAsync("span", "20 to 60");
        await Expect(Box("span-holds")).ToHaveTextAsync("20 to 60");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheOlderMixesOpenInTheListAndTheKeysAndALetterFindOne(Engine engine)
    {
        await OpenChoicesAsync(engine);
        await Box("mix").Locator(".open").ClickAsync();
        await Box("mix").Locator("[data-more]").ClickAsync();
        await Expect(Box("mix").Locator("[data-mix-is=Prime2]")).ToBeVisibleAsync();
        await Box("mix").Locator("[data-mix-is=Prime2]").ClickAsync();
        await Expect(Box("mix-holds")).ToHaveTextAsync("Prime2");
        await Expect(Box("mix").Locator(".mixes:popover-open")).ToHaveCountAsync(0);

        await Box("mix").Locator(".open").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocusAsync("Prime 2");
        await Page.Keyboard.PressAsync("x");
        await ExpectFocusAsync("XX");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("mix-holds")).ToHaveTextAsync("XX");
        await Page.WaitForFunctionAsync("document.activeElement.matches('#mix .open')");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheNameInFrontOfAListOpensItToo(Engine engine)
    {
        await OpenChoicesAsync(engine, before: page => page.AddInitScriptAsync("const open = HTMLSelectElement.prototype.showPicker; HTMLSelectElement.prototype.showPicker = function () { window.opened = this.closest('[id=inline]') !== null; return open?.call(this); }"));

        await Box("inline").Locator(".label").ClickAsync();

        await Page.WaitForFunctionAsync("window.opened === true");
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPageWithoutAConnectionThePicksOfTheReaderStay(Engine engine)
    {
        await OpenAsync("Choices", engine, before: page => page.AddInitScriptAsync(WhatASetShows));

        foreach (var (id, pick, shows) in new[] { ("taken", "Weekly", "Weekly"), ("chips", "Remix", "Arcade, Remix"), ("switch", "", "on"), ("list", "Weekly", "Weekly"), ("span", "ArrowRight", "20 to 65"), ("mix", "XX", "XX"), ("tab", "Comments", "Comments") })
        {
            await PickAsync(id, pick);
            await ExpectShownAsync(id, shows);
        }

        await Expect(Box("span").Locator("output")).ToHaveTextAsync("20 to 65");
        await Expect(Box("tab-comments")).ToBeVisibleAsync();
        await Expect(Box("tab-scores")).ToBeHiddenAsync();
    }

    private Task OpenChoicesAsync(Engine engine, bool phone = false, Func<IPage, Task>? before = null) => OpenAsync("LiveChoices", engine, phone, async page =>
    {
        await page.AddInitScriptAsync(WhatASetShows);
        if (before != null) await before(page);
    });

    private async Task PickAsync(string id, string pick)
    {
        var set = Box(id);
        switch (id)
        {
            case "list" or "shut":
                await set.Locator("select").SelectOptionAsync(pick);
                break;
            case "span" or "fixed":
                await set.Locator("[data-thumb=to]").PressAsync(pick);
                break;
            case "mix" or "held":
                await set.Locator(".open").ClickAsync();
                await set.Locator($"[data-mix-is={pick}]").ClickAsync();
                break;
            case "tab" or "kept":
                await set.GetByRole(AriaRole.Tab, new LocatorGetByRoleOptions { Name = pick }).ClickAsync();
                break;
            case "cells":
                await set.Locator($"label:has([value={pick}])").ClickAsync();
                break;
            default:
                await set.Locator(pick.Length == 0 ? "label:has(input)" : $"label:has-text('{pick}')").ClickAsync();
                break;
        }
    }

    private async Task ExpectShownAsync(string id, string shows)
    {
        try
        {
            await Page.WaitForFunctionAsync("([id, shows]) => shown(id) === shows", new[] { id, shows }, new PageWaitForFunctionOptions { Timeout = 15000 });
        }
        catch (TimeoutException)
        {
            Assert.Equal(shows, await Page.EvaluateAsync<string>("shown", id));
        }
    }

    private Task<string[]> FramesAsync(string id) => Page.EvaluateAsync<string[]>(FramesUntilItRedrewThreeTimes, id);

    private static TheoryData<Engine, string, string, string, string> Both((string Id, string Pick, string Shows, string Then)[] all)
    {
        var data = new TheoryData<Engine, string, string, string, string>();
        foreach (var engine in new[] { Engine.Chrome, Engine.Safari })
            foreach (var (id, pick, shows, then) in all) data.Add(engine, id, pick, shows, then);
        return data;
    }
}
