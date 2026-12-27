using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LinkTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string AtFirst = "Daily Arcade S20  1";

    private ILocator Says => Box("says");

    public static TheoryData<Engine, string, string, string> EveryAnswer => new()
    {
        { Engine.Chrome, "Segmented", "#segments a:has-text('Weekly')", "Weekly Arcade S20  1" }, { Engine.Safari, "Segmented", "#segments a:has-text('Weekly')", "Weekly Arcade S20  1" },
        { Engine.Chrome, "ChoiceChips", "#chips a:text-is('Remix')", "Daily Arcade+Remix S20  1" }, { Engine.Safari, "ChoiceChips", "#chips a:text-is('Remix')", "Daily Arcade+Remix S20  1" },
        { Engine.Chrome, "Tabs", "#tabs a:text-is('Monthly')", "Monthly Arcade S20  1" }, { Engine.Safari, "Tabs", "#tabs a:text-is('Monthly')", "Monthly Arcade S20  1" },
        { Engine.Chrome, "the arrows of FolderPicker", "#folders .step[data-walk='1']", "Daily Arcade S21  1" }, { Engine.Safari, "the arrows of FolderPicker", "#folders .step[data-walk='1']", "Daily Arcade S21  1" },
        { Engine.Chrome, "a head of ChartList", "#charts a:text-is('Length')", "Daily Arcade S20 Length-down 1" }, { Engine.Safari, "a head of ChartList", "#charts a:text-is('Length')", "Daily Arcade S20 Length-down 1" },
        { Engine.Chrome, "Pager", "#pager a:text-is('2')", "Daily Arcade S20  2" }, { Engine.Safari, "Pager", "#pager a:text-is('2')", "Daily Arcade S20  2" }
    };

    [Theory]
    [Trait("Verifies", "LIB-017")]
    [MemberData(nameof(EveryAnswer))]
    public async Task AnAnswerWithAnAddressWorksOnAPlainPageOpensInANewTabAndBackUndoesIt(Engine engine, string part, string answer, string then)
    {
        await OpenAsync("Links", engine);
        await Expect(Says).ToHaveTextAsync(AtFirst);

        var tab = await Page.Context.RunAndWaitForPageAsync(() => Page.Locator(answer).ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] }));
        await Expect(tab.Locator("#says")).ToHaveTextAsync(then);
        await tab.CloseAsync();
        await Expect(Says).ToHaveTextAsync(AtFirst);
        Assert.True(await Page.Locator(answer).GetAttributeAsync("aria-current") == null, $"{part}: the first tab shows the pick of the new one");

        await Page.Locator(answer).ClickAsync();
        await Expect(Says).ToHaveTextAsync(then);
        await Page.GoBackAsync();
        await Expect(Says).ToHaveTextAsync(AtFirst);
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome, "#segments", "Weekly", "Weekly, then Daily")]
    [InlineData(Engine.Safari, "#segments", "Weekly", "Weekly, then Daily")]
    [InlineData(Engine.Chrome, "#tabs", "Weekly", "Weekly, then Daily")]
    [InlineData(Engine.Safari, "#tabs", "Weekly", "Weekly, then Daily")]
    [InlineData(Engine.Chrome, "#chips", "Remix", "Arcade,Remix, then Arcade")]
    [InlineData(Engine.Safari, "#chips", "Remix", "Arcade,Remix, then Arcade")]
    public async Task ALinkShowsThePickBeforeItsPageIsThereAndAPageThatComesBackAsItWasShowsItsOwn(Engine engine, string set, string answer, string then)
    {
        await OpenAsync("Links", engine);
        await Page.EvaluateAsync("""
            set => {
              const picked = () => [...document.querySelectorAll(`${set} a[aria-current]`)].map(link => link.textContent).join();
              document.addEventListener('click', e => e.isTrusted && setTimeout(() => {
                const before = picked(); dispatchEvent(new PageTransitionEvent('pageshow', { persisted: true })); sessionStorage.setItem('picked', `${before}, then ${picked()}`);
              }));
            }
            """, set);

        await Page.Locator($"{set} a:has-text('{answer}')").ClickAsync();

        await Expect(Says).Not.ToHaveTextAsync(AtFirst);
        Assert.Equal(then, await Page.EvaluateAsync<string>("sessionStorage.getItem('picked')"));
    }

    [Theory]
    [InlineData(Engine.Chrome, "#segments", "Weekly", "Monthly", "Monthly", "Monthly Arcade S20  1")]
    [InlineData(Engine.Safari, "#segments", "Weekly", "Monthly", "Monthly", "Monthly Arcade S20  1")]
    [InlineData(Engine.Chrome, "#chips", "Remix", "Full", "Arcade,Full", "Daily Arcade+Full S20  1")]
    [InlineData(Engine.Safari, "#chips", "Remix", "Full", "Arcade,Full", "Daily Arcade+Full S20  1")]
    public async Task ASecondPickBeforeThePageIsThereTakesThePlaceOfTheFirst(Engine engine, string set, string first, string second, string picked, string then)
    {
        await OpenAsync("Links", engine);
        await Page.EvaluateAsync("set => document.addEventListener('click', e => e.isTrusted && setTimeout(() => sessionStorage.setItem('picked', [...document.querySelectorAll(`${set} a[aria-current]`)].map(link => link.textContent).join())))", set);
        var (one, other) = (await MiddleOfAsync(Page.Locator($"{set} a:has-text('{first}')")), await MiddleOfAsync(Page.Locator($"{set} a:has-text('{second}')")));
        Line.Hold();

        await Page.Mouse.ClickAsync(one.X, one.Y);
        await Task.Delay(400);
        await Page.Mouse.ClickAsync(other.X, other.Y);
        await Task.Delay(400);
        Line.LetGo();

        await Expect(Says).ToHaveTextAsync(then);
        Assert.Equal(picked, await Page.EvaluateAsync<string>("sessionStorage.getItem('picked')"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeQuickPressesOnAnArrowGoThreeFoldersOn(Engine engine)
    {
        await OpenAsync("Links", engine);
        var next = Page.Locator("#folders .step").Nth(1);
        var (x, y) = await MiddleOfAsync(next);
        await Page.EvaluateAsync("""
            () => {
              const names = [], name = document.querySelector('#folders .what > b');
              new MutationObserver(() => { if (names.at(-1) !== name.textContent) names.push(name.textContent); sessionStorage.setItem('names', names.join(' ')); }).observe(name, { subtree: true, childList: true, characterData: true });
            }
            """);
        Line.Hold();

        for (var press = 0; press < 3; press++)
        {
            await Page.Mouse.ClickAsync(x, y);
            await Task.Delay(100);
        }

        Line.LetGo();
        await Expect(Says).ToHaveTextAsync("Daily Arcade S24  1");
        Assert.Equal("S21 S23 S24", await Page.EvaluateAsync<string>("sessionStorage.getItem('names')"));
        await Expect(next).ToHaveAccessibleNameAsync("Next: S25");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AFolderIsPickedByKeyboardWhereItsALinkToo(Engine engine)
    {
        await OpenAsync("Links", engine);
        await Page.Locator("#folders .now").FocusAsync();

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Says).ToHaveTextAsync("Daily Arcade S21  1");
        await Page.WaitForLoadStateAsync();

        await Page.Locator("#folders .now").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocusAsync("Single 21");
        await Page.Keyboard.PressAsync("PageDown");
        await ExpectFocusAsync("Double 21");
        await Page.Keyboard.PressAsync("Space");
        await Expect(Says).ToHaveTextAsync("Daily Arcade D21  1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheLastPickedChipHasNoAddressAndSaysThatItStays(Engine engine)
    {
        await OpenAsync("Links", engine);

        var (x, y) = await MiddleOfAsync(Page.Locator("#chips a:text-is('Arcade')"));
        await Page.Mouse.ClickAsync(x, y);

        await Expect(Page.Locator("#chips [role=status]")).ToHaveTextAsync("One of them stays on.");
        await Expect(Says).ToHaveTextAsync(AtFirst);
    }

    [Theory]
    [Trait("Verifies", "LIB-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnALivePageThatKeepsItsChoiceInItsAddressBackBringsTheOldOne(Engine engine)
    {
        await OpenAsync("LiveLinks", engine);
        await Page.Locator("#heard label:has-text('Monthly')").ClickAsync();
        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/LiveLinks?period=Monthly");
        await Expect(Says).ToHaveTextAsync("Monthly Arcade S20  1");

        await Page.GoBackAsync();

        await Expect(Says).ToHaveTextAsync(AtFirst);
        await Expect(Page.Locator("#heard").GetByRole(AriaRole.Radio, new LocatorGetByRoleOptions { Name = "Daily" })).ToBeCheckedAsync();
        await Expect(Page.Locator("#tabs a").First).ToHaveAttributeAsync("aria-current", "page");
    }

    [Fact]
    public async Task APressWhileTheLaterScriptsAreStillOnTheirWayBreaksNothing()
    {
        await OpenAsync("Links", Engine.Chrome);
        var mayCome = new TaskCompletionSource();
        await Page.RouteAsync(new Regex(@"/lists[^/]*\.js", RegexOptions.None, TimeSpan.FromSeconds(1)), async route =>
        {
            await mayCome.Task;
            await route.ContinueAsync();
        });
        await Page.GotoAsync("/Lab/Links", new PageGotoOptions { WaitUntil = WaitUntilState.Commit });
        await Page.WaitForFunctionAsync("window.PIU?.holdsBack && !PIU.carry");

        await Page.EvaluateAsync("document.body.click()");

        mayCome.SetResult();
        await Page.WaitForFunctionAsync("!!window.PIU.carry");
        await Page.WaitForLoadStateAsync();
    }

    private static async Task<(float X, float Y)> MiddleOfAsync(ILocator link)
    {
        await link.ScrollIntoViewIfNeededAsync();
        var at = (await link.BoundingBoxAsync())!;
        return (at.X + at.Width / 2, at.Y + at.Height / 2);
    }
}
