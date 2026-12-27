using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ListTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WhatTheBarSays = """
        window.said = id => { const bar = document.querySelector(`#${id} > .piu-listbar`); return bar && `${bar.querySelector('.order').textContent.trim()}: ${[...bar.querySelectorAll('.piu-chip')].filter(chip => chip.checkVisibility()).map(chip => chip.textContent.trim()).join(', ')}`; };
        """;

    private const string UntilItRedrewThreeTimes = """
        id => new Promise(done => {
          const seen = [], ticks = document.getElementById('ticks'), from = +ticks.textContent;
          const look = () => { const now = said(id); if (seen.at(-1) !== now) seen.push(now); if (+ticks.textContent > from + 3) done(seen); else requestAnimationFrame(look); }; look();
        })
        """;

    private const string AtFirst = "PUMBILITY, highest first: Level: S22, Not passed, Artist: USAO";

    private ILocator Panel => Box("taken").Locator("dialog[data-filters]");

    private ILocator InPanel(string field) => Panel.Locator($"[data-field={field}] input");

    public static TheoryData<Engine, string, string, string, string> EveryPick
    {
        get
        {
            var all = new TheoryData<Engine, string, string, string, string>();
            foreach (var engine in Enum.GetValues<Engine>())
            {
                all.Add(engine, "taken", "Level", "Level, hardest first: Level: S22, Not passed, Artist: USAO", "Level down, level passed artist");
                all.Add(engine, "slow", "Play order", "Play order, first to last: Level: S22, Not passed, Artist: USAO", "Played up, level passed artist");
                all.Add(engine, "taken", "Remove: Not passed", "PUMBILITY, highest first: Level: S22, Artist: USAO", "PUMBILITY down, level artist");
                all.Add(engine, "slow", "Clear all", "PUMBILITY, highest first: ", "PUMBILITY down, ");
            }

            return all;
        }
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [Trait("Verifies", "LIB-025")]
    [MemberData(nameof(EveryPick))]
    public async Task AnotherOrderAndAFilterThatGoesShowBeforeTheServerHasAnswered(Engine engine, string id, string pick, string says, string holds)
    {
        await OpenListsAsync(engine);
        Line.Hold();

        await PickAsync(id, pick);
        await ExpectSaidAsync(id, says);
        await Expect(Box($"{id}-holds")).ToHaveTextAsync("PUMBILITY down, level passed artist");

        Line.LetGo();
        await Expect(Box($"{id}-holds")).ToHaveTextAsync(holds);
        Assert.Equal([says], await FramesAsync(id));
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome, "Level", "Level, hardest first: Level: S22, Not passed, Artist: USAO")]
    [InlineData(Engine.Safari, "Level", "Level, hardest first: Level: S22, Not passed, Artist: USAO")]
    [InlineData(Engine.Chrome, "Remove: Level: S22", "PUMBILITY, highest first: Not passed, Artist: USAO")]
    [InlineData(Engine.Safari, "Remove: Level: S22", "PUMBILITY, highest first: Not passed, Artist: USAO")]
    [InlineData(Engine.Chrome, "Clear all", "PUMBILITY, highest first: ")]
    [InlineData(Engine.Safari, "Clear all", "PUMBILITY, highest first: ")]
    public async Task WhatThePageDoesNotTakeGoesBack(Engine engine, string pick, string says)
    {
        await OpenListsAsync(engine);
        Line.Hold();
        await PickAsync("refused", pick);
        await ExpectSaidAsync("refused", says);

        Line.LetGo();
        await ExpectSaidAsync("refused", AtFirst);
        Assert.Equal([AtFirst], await FramesAsync("refused"));
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatWentDownWithTheLineIsBackOnceTheLineIsBack(Engine engine)
    {
        await OpenListsAsync(engine);
        Line.Hold();
        await PickAsync("taken", "Level");
        await PickAsync("taken", "Remove: Not passed");
        await ExpectSaidAsync("taken", "Level, hardest first: Level: S22, Artist: USAO");

        await LoseTheLineAsync();
        await BringTheLineBackAsync();

        await ExpectSaidAsync("taken", AtFirst);
        await PickAsync("taken", "Remove: Not passed");
        await Expect(Box("taken-holds")).ToHaveTextAsync("PUMBILITY down, level artist");
    }

    [Theory]
    [Trait("Verifies", "LIB-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFilterThatIsPutBackOnWhileThePageStillCountsIsThereAtOnceAndStaysUnderTheKeyboard(Engine engine)
    {
        await OpenListsAsync(engine);
        await PickAsync("late", "Remove: Level: S22");
        await Expect(Box("late-holds")).ToHaveTextAsync("PUMBILITY down, passed artist");

        await PressAsync("put-back");
        await ExpectSaidAsync("late", AtFirst);
        var level = Box("late").Locator("[aria-label='Remove: Level: S22']");
        await level.FocusAsync();
        await Box("counted").EvaluateAsync("by => by.click()");

        Assert.Equal([AtFirst], await FramesAsync("late"));
        await Expect(level).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task MoreFiltersNoLongerCountsADayANumberATextAndANameThatWereTakenOff(Engine engine)
    {
        await OpenListsAsync(engine);
        var more = Box("typed").Locator("summary > .piu-count");
        await Expect(more).ToHaveTextAsync("4");

        foreach (var (gone, left) in new[] { ("Day", "3"), ("Speed", "2"), ("Name", "1") })
        {
            await Box("typed").Locator($"[aria-label='Remove: {gone}']").ClickAsync();
            await Expect(more).ToHaveTextAsync(left);
        }

        await Box("typed").Locator("[aria-label='Remove: Artist']").ClickAsync();
        await Expect(more).ToHaveAttributeAsync("hidden", "");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheSameOrderAgainTurnsItRoundAndOneThatGoesOneWayStaysAsItIs(Engine engine)
    {
        await OpenListsAsync(engine);
        await PickAsync("taken", "Level");
        await PickAsync("taken", "Level");
        await Expect(Box("taken-holds")).ToHaveTextAsync("Level up, level passed artist");
        await ExpectSaidAsync("taken", "Level, easiest first: Level: S22, Not passed, Artist: USAO");

        await Box("taken").Locator(".order").PressAsync("Enter");
        await Expect(Box("taken").GetByRole(AriaRole.Menuitemradio, new LocatorGetByRoleOptions { Name = "Level" })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("taken-holds")).ToHaveTextAsync("Played up, level passed artist");
        await ExpectFocusAsync("Play order, first to last");
        await PickAsync("taken", "Play order");
        Assert.Equal(["Play order, first to last: Level: S22, Not passed, Artist: USAO"], await FramesAsync("taken"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheKeyboardGoesOnFromTheFilterThatWentToTheNextAndFromTheLastToFilters(Engine engine)
    {
        await OpenListsAsync(engine);
        foreach (var (gone, next) in new[] { ("Remove: Not passed", "Remove: Artist: USAO"), ("Remove: Artist: USAO", "Remove: Level: S22"), ("Remove: Level: S22", "Filters") })
        {
            await PickAsync("taken", gone);
            await ExpectFocusAsync(next);
        }

        await Expect(Box("taken-holds")).ToHaveTextAsync("PUMBILITY down, ");
        await Expect(Box("taken").Locator(".piu-listbar .piu-count")).ToHaveCountAsync(0);
        await ExpectFocusAsync("Filters");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheWordsOfAFilterOpenThePanelAtItsFieldAndThatOneUnderMoreFiltersToo(Engine engine)
    {
        await OpenListsAsync(engine);
        await WordsAsync("Level: S22");
        await Expect(InPanel("level")).ToBeFocusedAsync();
        await Expect(Panel.Locator("details")).Not.ToHaveAttributeAsync("open", "");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocusAsync("Level: S22");

        await WordsAsync("Artist: USAO");
        await Expect(InPanel("artist")).ToBeFocusedAsync();
        await Expect(InPanel("artist")).ToBeInViewportAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APickInThePanelShowsAtOnceTheBarFollowsAndTheKeyboardIsNeverLost(Engine engine)
    {
        await OpenListsAsync(engine);
        await WordsAsync("Artist: USAO");
        var more = Panel.Locator("summary > .piu-count");
        await Expect(more).ToHaveTextAsync("1");
        Line.Hold();
        await InPanel("artist").PressAsync("Space");
        await Expect(InPanel("artist")).Not.ToBeCheckedAsync();
        await Expect(more).ToBeHiddenAsync();

        Line.LetGo();
        await Expect(Panel.Locator(".foot > [data-kind=primary]")).ToHaveTextAsync("Show 44 charts");
        await ExpectSaidAsync("taken", "PUMBILITY, highest first: Level: S22, Not passed");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectFocusAsync("Filters");

        await Page.Keyboard.PressAsync("Enter");
        await Panel.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Clear all" }).ClickAsync();
        await Expect(Panel.Locator(".foot > [data-kind=primary]")).ToHaveTextAsync("Show 60 charts");
        await Expect(InPanel("level")).Not.ToBeCheckedAsync();
        await Expect(Panel.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Clear all" })).ToBeDisabledAsync();
        await ExpectFocusAsync("Show 60 charts");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task MoreFiltersIsOpenAgainTheNextTimeOnThisDevice(Engine engine)
    {
        await OpenListsAsync(engine);
        await Box("taken").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Filters" }).First.ClickAsync();
        await Expect(InPanel("artist")).ToBeHiddenAsync();
        await Panel.Locator("summary").ClickAsync();
        await Expect(InPanel("artist")).ToBeVisibleAsync();

        await Page.ReloadAsync();
        await Box("taken").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Filters" }).First.ClickAsync();
        await Expect(InPanel("artist")).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithNothingLeftOnePressBringsBackTheMostAndTheKeyboardStaysWithTheList(Engine engine)
    {
        await OpenListsAsync(engine);
        var empty = Page.Locator(".piu-empty");
        await Expect(empty).ToContainTextAsync("Without “Level: S22” there are 48.");

        await empty.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Take it off" }).ClickAsync();
        await Expect(Box("charts")).ToBeVisibleAsync();
        await Expect(Box("taken-holds")).ToHaveTextAsync("PUMBILITY down, passed artist");
        await Page.WaitForFunctionAsync("document.activeElement.contains(document.getElementById('charts')) && document.activeElement !== document.body");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneFiltersAndTheOrderAreInTheDockAndDoTheSame(Engine engine)
    {
        await OpenListsAsync(engine, phone: true);
        var (order, filters) = (Page.Locator(".piu-dock .order"), Page.Locator(".piu-dock").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Filters" }));
        await Expect(order).ToBeInViewportAsync();
        await Expect(Box("taken").Locator(".order")).ToBeHiddenAsync();
        await Expect(filters.Locator(".piu-count")).ToHaveTextAsync("3");

        await order.ClickAsync();
        await StillAsync(Box("taken").Locator("[role=menu]"));
        Line.Hold();
        await Box("taken").GetByRole(AriaRole.Menuitemradio, new LocatorGetByRoleOptions { Name = "Level" }).ClickAsync();
        await Expect(order).ToHaveTextAsync("Level, hardest first");
        Line.LetGo();
        await Expect(Box("taken-holds")).ToHaveTextAsync("Level down, level passed artist");
        await Expect(order).ToHaveTextAsync("Level, hardest first");

        await PickAsync("taken", "Remove: Artist: USAO");
        await Expect(filters.Locator(".piu-count")).ToHaveTextAsync("2");
        await filters.ClickAsync();
        await Expect(InPanel("level")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAWidePageWithoutItsDockTheyStayInTheBarHoweverNarrowItsColumnIs(Engine engine)
    {
        await OpenAsync("Lists", engine);
        await Page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "#taken { max-width: 20rem }" });

        await Expect(Page.Locator(".piu-dock .order")).ToBeHiddenAsync();
        await Expect(Box("taken").Locator(".piu-listbar .order")).ToBeVisibleAsync();
        await Expect(Box("taken").Locator(".piu-listbar > .piu-btn")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneTheyAreInTheDockOnAPlainPageToo(Engine engine)
    {
        await OpenAsync("Lists", engine, phone: true);

        await Expect(Page.Locator(".piu-dock .order")).ToBeInViewportAsync();
        await Expect(Page.Locator(".piu-dock .side > .piu-btn")).ToHaveTextAsync(["Filters3", "PUMBILITY, highest first"]);
        await Expect(Box("taken").Locator(".order")).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-017")]
    [InlineData(Engine.Chrome, "Level", "?sort=Level-down", "Level, hardest first: Level: S22, Not passed")]
    [InlineData(Engine.Safari, "Level", "?sort=Level-down", "Level, hardest first: Level: S22, Not passed")]
    [InlineData(Engine.Chrome, "Remove: Level: S22", "?on=passed", "PUMBILITY, highest first: Not passed")]
    [InlineData(Engine.Safari, "Remove: Level: S22", "?on=passed", "PUMBILITY, highest first: Not passed")]
    [InlineData(Engine.Chrome, "Clear all", "?on=", "PUMBILITY, highest first: ")]
    [InlineData(Engine.Safari, "Clear all", "?on=", "PUMBILITY, highest first: ")]
    public async Task OnAPlainPageTheyAreLinksThatOpenInANewTabAndBackUndoesThem(Engine engine, string pick, string address, string says)
    {
        const string atFirst = "PUMBILITY, highest first: Level: S22, Not passed";
        await OpenAsync("Lists", engine, before: page => page.Context.AddInitScriptAsync(WhatTheBarSays));
        var tab = await Page.Context.RunAndWaitForPageAsync(() => PickAsync("links", pick, new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] }));
        await Expect(tab).ToHaveURLAsync($"{Line.Address}Lab/Lists{address}");
        await ExpectSaidAsync("links", says, tab);
        await tab.CloseAsync();
        await ExpectSaidAsync("links", atFirst);

        await Page.EvaluateAsync("""
            document.addEventListener('click', e => e.isTrusted && setTimeout(() => {
              const before = said('links'); dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })); sessionStorage.setItem('said', `${before}, then ${said('links')}`);
            }));
            """);
        await PickAsync("links", pick);
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Lists{address}");
        await ExpectSaidAsync("links", says);
        Assert.Equal($"{says}, then {atFirst}", await Page.EvaluateAsync<string>("sessionStorage.getItem('said')"));

        await Page.GoBackAsync();
        await ExpectSaidAsync("links", atFirst);
    }

    private Task OpenListsAsync(Engine engine, bool phone = false) => OpenAsync("LiveLists", engine, phone, page => page.AddInitScriptAsync(WhatTheBarSays));

    private async Task PickAsync(string id, string pick, LocatorClickOptions? how = null)
    {
        var bar = Box(id);
        if (pick.StartsWith("Remove", StringComparison.Ordinal) || pick == "Clear all")
        {
            await bar.Locator(pick == "Clear all" ? ".on > .piu-btn" : $"[aria-label='{pick}']").ClickAsync(how);
            return;
        }

        await bar.Locator(".order").ClickAsync();
        await StillAsync(bar.Locator("[role=menu]"));
        await bar.Locator($"[role=menuitemradio]:has(.by:text-is('{pick}'))").ClickAsync(how);
    }

    private Task WordsAsync(string words) => Box("taken").Locator($".piu-chip > .words > button:has-text('{words}')").ClickAsync();

    private Task ExpectSaidAsync(string id, string says, IPage? on = null) => (on ?? Page).WaitForFunctionAsync("([id, says]) => said(id) === says", new[] { id, says });

    private Task<string[]> FramesAsync(string id) => Page.EvaluateAsync<string[]>(UntilItRedrewThreeTimes, id).WaitAsync(LongerThanItEverTakes);
}
