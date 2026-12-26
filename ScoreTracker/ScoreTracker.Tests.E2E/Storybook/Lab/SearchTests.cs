using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class SearchTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const float TwelveASecond = 1000f / 12;
    private const float SlowerThanItAsks = 300;

    private ILocator Chart => In("chart");

    private ILocator Marked => Page.Locator("#chart [role=option][aria-selected=true]");

    private ILocator Open => Page.Locator("#chart[data-open]");

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task SixteenLettersAtTwelveASecondAreAllThereOnASlowLine(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("theendoftheworld", new KeyboardTypeOptions { Delay = TwelveASecond });
        await Expect(Chart).ToHaveValueAsync("theendoftheworld");
        await Expect(Page.Locator("#chart [role=status]:not([hidden])").First).ToHaveTextAsync("No chart called “theendoftheworld”");
        await TicksAsync(2);
        await Expect(Chart).ToHaveValueAsync("theendoftheworld");
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnswersInAnyOrderNeverPutTheListBackToFewerLetters(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await NoteEachAnswerAsync();
        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("paradox", new KeyboardTypeOptions { Delay = SlowerThanItAsks });
        await Expect(Box("chart")).ToHaveAttributeAsync("data-found", "paradox");
        await TicksAsync(4);

        var shown = await Page.EvaluateAsync<string[]>("window.shown");
        Assert.Equal(shown.OrderBy(words => words.Length), shown);
        Assert.Equal("paradox", shown[^1]);
        await Expect(Names).ToHaveTextAsync(["Paradoxx", "Paradoxx"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EnterWaitsForTheAnswerToWhatIsInTheBoxAndMoreLettersTakeItBack(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("odin", new KeyboardTypeOptions { Delay = TwelveASecond });
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
        await Expect(Chart).ToHaveValueAsync("Odin");
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Chart).ToBeFocusedAsync();

        await Page.Keyboard.TypeAsync("al");
        await Page.Keyboard.PressAsync("Enter");
        await Page.Keyboard.TypeAsync("tale d");
        await Expect(Box("chart")).ToHaveAttributeAsync("data-found", "altale d");
        await TicksAsync(2);
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-chart")).ToHaveTextAsync("[Altale], told 2");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheRowSomebodyMarkedStaysMarkedWhenTheNextAnswerComes(Engine engine)
    {
        await OpenAsync("LiveSearches", engine);
        await Chart.ClickAsync();
        await Expect(Names).ToHaveTextAsync(["Odin", "Altale", "Altale"]);
        await Page.Keyboard.TypeAsync("s");
        await Expect(Box("chart")).ToHaveAttributeAsync("data-found", "s");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowDown");
        var marked = await Marked.GetAttributeAsync("data-name");
        await TicksAsync(2);
        await Expect(Marked).ToHaveAttributeAsync("data-name", marked!);
        await Expect(Chart).ToHaveAttributeAsync("aria-activedescendant", (await Marked.GetAttributeAsync("id"))!);

        await Page.Keyboard.PressAsync("ArrowUp");
        await Page.Keyboard.PressAsync("ArrowUp");
        await Page.Keyboard.PressAsync("ArrowUp");
        await Expect(Marked).ToHaveAttributeAsync("data-name", (await Page.Locator("#chart [role=option]").Last.GetAttributeAsync("data-name"))!);
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-chart")).ToHaveTextAsync("[See], told 1");
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EscapeShutsTheListThenPutsBackWhatWasPickedAndNoLateAnswerOpensItAgain(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Chart.ClickAsync();
        await Names.First.ClickAsync();
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");

        await Page.Keyboard.TypeAsync("al");
        await Expect(Box("chart")).ToHaveAttributeAsync("data-found", "al");
        await Page.Keyboard.TypeAsync("t");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Open).ToHaveCountAsync(0);
        await TicksAsync(4);
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Chart).ToHaveValueAsync("alt");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Chart).ToHaveValueAsync("Odin");
        await TicksAsync(3);
        await Expect(Chart).ToHaveValueAsync("Odin");
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LeavingTakesTheOnlyMatchAndWithMoreItSaysHowManyFit(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("odi", new KeyboardTypeOptions { Delay = TwelveASecond });
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
        await Expect(Chart).ToHaveValueAsync("Odin");
        await Expect(Chart).Not.ToBeFocusedAsync();

        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("altale", new KeyboardTypeOptions { Delay = TwelveASecond });
        await Box("own").ClickAsync();
        await Expect(Page.Locator("#chart > .loose")).ToHaveTextAsync("2 fit. Pick one, or clear the box.");
        await Expect(Chart).ToHaveValueAsync("altale");
        await Expect(Open).ToHaveCountAsync(0);
        await Page.Locator("#chart [data-clear]").ClickAsync();
        await Expect(Box("page-chart")).ToHaveTextAsync("[], told 2");
        await Expect(Page.Locator("#chart > .loose")).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatWasTypedWithoutTheLineIsLookedForOnceItIsBackAndNothingIsPickedByItself(Engine engine)
    {
        await OpenAsync("LiveSearches", engine);
        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("al");
        await Expect(Box("chart")).ToHaveAttributeAsync("data-found", "al");
        await Page.Keyboard.TypeAsync("t");
        await LoseTheLineAsync();
        await Expect(Page.Locator("#chart [data-line-down]")).ToBeVisibleAsync();
        await Expect(Page.Locator("#chart .list")).ToBeHiddenAsync();
        await Chart.FillAsync("odin");
        await Page.Keyboard.PressAsync("Enter");

        await BringTheLineBackAsync();
        await Expect(Box("chart")).ToHaveAttributeAsync("data-found", "odin");
        await Expect(Names).ToHaveTextAsync(["Odin"]);
        await Expect(Page.Locator("#chart [data-line-down]")).ToBeHiddenAsync();
        await TicksAsync(3);
        await Expect(Box("page-chart")).ToHaveTextAsync("[], told 0");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItActsEmptiesItselfAndIsReadyForTheNextOneAndAGreyRowTakesNoPress(Engine engine)
    {
        await OpenAsync("LiveSearches", engine);
        await In("rival").ClickAsync();
        await Page.Keyboard.TypeAsync("ro");
        await Rows("rival").First.ClickAsync();
        await Expect(Box("page-rivals")).ToHaveTextAsync("[TWISTR, Rocío]");
        await Expect(In("rival")).ToHaveValueAsync("");
        await Expect(In("rival")).ToBeFocusedAsync();

        await Page.Keyboard.TypeAsync("r");
        await Expect(Rows("rival")).ToHaveCountAsync(4);
        await Expect(Page.Locator("#rival [aria-disabled=true] .end")).ToHaveTextAsync(["Your rival", "Your rival"]);
        await Page.Locator("#rival [aria-disabled=true]").First.ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Page.Locator("#rival[data-open]")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-rivals")).ToHaveTextAsync("[TWISTR, Rocío, BRACKETS]");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ChipsAreTakenOutOneAfterTheOtherWithTheKeyboard(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await In("artist").ClickAsync();
        await Page.Keyboard.TypeAsync("d");
        await Expect(Rows("artist")).ToHaveCountAsync(3);
        await Rows("artist").Filter(new LocatorFilterOptions { HasText = "DASU" }).ClickAsync();
        await Expect(Box("page-artists")).ToHaveTextAsync("[USAO, Doin, DASU]");

        await Button("Remove: Doin").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Button("Remove: DASU")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Button("Remove: USAO")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-artists")).ToHaveTextAsync("[]");
        await Expect(In("artist")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASearchThatBreaksSaysSoAndIsTriedAgainOnAPressAndABeginningThatFindsIsAPressAway(Engine engine)
    {
        await OpenAsync("LiveSearches", engine);
        await In("broken").ClickAsync();
        await Page.Keyboard.TypeAsync("gar");
        await Expect(Page.Locator("#broken [role=status]:not([hidden])").First).ToHaveTextAsync("The search didn’t answer");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Rows("broken")).ToHaveTextAsync(["gar, found"]);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(In("broken")).ToHaveValueAsync("gar, found");

        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("odinx");
        await Expect(Rows("chart")).ToContainTextAsync(["Try “odin”"]);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Chart).ToHaveValueAsync("odin");
        await Expect(Names).ToHaveTextAsync(["Odin"]);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneTheBoxIsAtTheTopTheListUnderItAndTheBackButtonLeavesIt(Engine engine)
    {
        await OpenAsync("LiveSearches", engine, phone: true);
        await Chart.TapAsync();
        await Expect(Page.Locator("#chart[data-open=sheet]")).ToHaveCountAsync(1);
        await Expect(Chart).ToBeFocusedAsync();
        await StillAsync(Page.Locator("#chart > .in"));
        Assert.Equal(0, (await Page.Locator("#chart > .in").BoundingBoxAsync())!.Y);
        await Page.Keyboard.TypeAsync("odin");
        await Expect(Names).ToHaveTextAsync(["Odin"]);
        await Rows("chart").First.TapAsync();
        await Expect(Box("page-chart")).ToHaveTextAsync("[Odin], told 1");
        await Expect(Open).ToHaveCountAsync(0);

        await Chart.TapAsync();
        await Expect(Open).ToHaveCountAsync(1);
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Back", Exact = true }).TapAsync();
        await Expect(Open).ToHaveCountAsync(0);
        await Expect(Chart).ToHaveValueAsync("Odin");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task GoOnAPhonesKeyboardWorksInTheMiddleOfAWordAndEnterThatEndsAKoreanLetterDoesNothing(Engine engine)
    {
        await OpenAsync("LiveSearches", engine);
        await Chart.ClickAsync();
        await Page.Keyboard.TypeAsync("see");
        await Expect(Names).ToHaveTextAsync(["See"]);

        await PressEnterAsync(229);
        await TicksAsync(1);
        await Expect(Box("page-chart")).ToHaveTextAsync("[], told 0");
        await PressEnterAsync(13);
        await Expect(Box("page-chart")).ToHaveTextAsync("[See], told 1");
        return;

        Task PressEnterAsync(int code) => Chart.EvaluateAsync("(box, code) => box.dispatchEvent(Object.defineProperty(new KeyboardEvent('keydown', { key: 'Enter', isComposing: true, bubbles: true, cancelable: true }), 'keyCode', { value: code }))", code);
    }

    private ILocator Names => Page.Locator("#chart [role=option] .name");

    private ILocator In(string id) => Page.Locator($"#{id} input");

    private ILocator Rows(string id) => Page.Locator($"#{id} [role=option]");

    private Task NoteEachAnswerAsync() => Page.EvaluateAsync("""
        () => { window.shown = []; new MutationObserver(([{ target }]) => { const words = target.dataset.found; if (words && window.shown.at(-1) !== words) window.shown.push(words); }).observe(document.getElementById('chart'), { attributes: true, attributeFilter: ['data-found'] }); }
        """);

    private async Task OpenOnASlowLineAsync(Engine engine)
    {
        await OpenAsync("LiveSearches", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
    }

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
