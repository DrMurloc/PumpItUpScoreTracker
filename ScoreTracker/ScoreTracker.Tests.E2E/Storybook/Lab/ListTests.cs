using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class ListTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string WhatTheBarSays = """
        window.said = id => { const bar = document.querySelector(`#${id} > .piu-listbar`); return bar && `${bar.querySelector('.order').textContent.trim()}: ${[...bar.querySelectorAll('.piu-chip')].filter(chip => chip.checkVisibility()).map(chip => chip.textContent.trim()).join(', ')}`; };
        """;

    private const string AtFirst = "PUMBILITY, highest first: Level: S22, Not passed, Artist: USAO";

    private ILocator Panel => Box("taken").Locator("dialog[data-filters]");

    private ILocator InPanel(string field) => Panel.Locator($"[data-field={field}] input");

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [Trait("Verifies", "LIB-025")]
    [InlineData(Engine.Chrome, "Level", "Level, hardest first: Level: S22, Not passed, Artist: USAO", "Level down, level passed artist")]
    [InlineData(Engine.Chrome, "Remove: Not passed", "PUMBILITY, highest first: Level: S22, Artist: USAO", "PUMBILITY down, level artist")]
    public async Task AnotherOrderAndAFilterThatGoesShowBeforeTheServerHasAnsweredAndGoBackWhenThePageDoesNotTakeThem(Engine engine, string pick, string says, string holds)
    {
        await OpenListsAsync(engine);
        Line.Hold();
        foreach (var bar in new[] { "taken", "refused" })
        {
            await PickAsync(bar, pick);
            await ExpectSaidAsync(bar, says);
            await Expect(Box($"{bar}-holds")).ToHaveTextAsync("PUMBILITY down, level passed artist");
        }

        Line.LetGo();
        await Expect(Box("taken-holds")).ToHaveTextAsync(holds);
        await ExpectSaidAsync("refused", AtFirst);
        Assert.Equal([says], await FramesAsync("taken"));
        Assert.Equal([AtFirst], await FramesAsync("refused"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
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
    [Trait("Verifies", "LIB-025")]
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

        await Page.ReloadAsync();
        await Button("Take it off").ClickAsync();
        await Expect(Box("charts")).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("document.activeElement.contains(document.getElementById('charts')) && document.activeElement !== document.body");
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
    public async Task OnAPhoneFiltersAndTheOrderAreInTheDockAndDoTheSame(Engine engine)
    {
        await OpenAsync("Lists", engine, phone: true);
        await Expect(Page.Locator(".piu-dock .side > .piu-btn")).ToHaveTextAsync(["Filters3", "PUMBILITY, highest first"]);
        await Page.GotoAsync("/Lab/LiveLists");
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

        await Page.Keyboard.PressAsync("Escape");
        await Page.SetViewportSizeAsync(1280, 800);
        await Page.AddStyleTagAsync(new PageAddStyleTagOptions { Content = "#taken { max-width: 20rem }" });
        await Expect(order).ToBeHiddenAsync();
        await Expect(Box("taken").Locator(".piu-listbar .order")).ToBeVisibleAsync();
        await Expect(Box("taken").Locator(".piu-listbar > .piu-btn")).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-017")]
    [InlineData(Engine.Chrome)]
    public async Task OnAPlainPageTheyAreLinksThatOpenInANewTabAndBackUndoesThem(Engine engine)
    {
        const string atFirst = "PUMBILITY, highest first: Level: S22, Not passed", pick = "Remove: Level: S22", address = "?on=passed", says = "PUMBILITY, highest first: Not passed";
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

    private Task<string[]> FramesAsync(string id) => WatchTwoRedrawsAsync($"said('{id}')");
}
