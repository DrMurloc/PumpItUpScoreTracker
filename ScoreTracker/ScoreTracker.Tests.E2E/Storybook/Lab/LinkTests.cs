using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LinkTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string AtFirst = "Daily Arcade S20";

    private ILocator Says => Box("says");

    [Theory]
    [Trait("Verifies", "LIB-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAnswerWithAnAddressWorksOnAPlainPageOpensInANewTabAndBackUndoesIt(Engine engine)
    {
        const string answer = "#segments a:has-text('Weekly')", then = "Weekly Arcade S20";
        await OpenAsync("Links", engine);
        await Expect(Says).ToHaveTextAsync(AtFirst);

        var tab = await Page.Context.RunAndWaitForPageAsync(() => Page.Locator(answer).ClickAsync(new LocatorClickOptions { Modifiers = [KeyboardModifier.ControlOrMeta] }));
        await Expect(tab.Locator("#says")).ToHaveTextAsync(then);
        await tab.CloseAsync();
        await Expect(Says).ToHaveTextAsync(AtFirst);
        Assert.True(await Page.Locator(answer).GetAttributeAsync("aria-current") == null, "The first tab shows the pick of the new one.");

        await Page.Locator(answer).ClickAsync();
        await Expect(Says).ToHaveTextAsync(then);
        await Page.GoBackAsync();
        await Expect(Says).ToHaveTextAsync(AtFirst);
    }

    [Theory]
    [Trait("Verifies", "LIB-016")]
    [InlineData(Engine.Chrome, "#segments", "Weekly", "Weekly, then Daily")]
    [InlineData(Engine.Chrome, "#chips", "Remix", "Arcade,Remix, then Arcade")]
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
    [InlineData(Engine.Chrome)]
    public async Task ASecondPickBeforeThePageIsThereTakesThePlaceOfTheFirst(Engine engine)
    {
        await OpenAsync("Links", engine);

        await PressInThePageAsync("""
            const type = name => [...document.querySelectorAll('#chips a')].find(link => link.textContent.includes(name)), picked = () => [...document.querySelectorAll('#chips a[aria-current]')].map(link => link.textContent).join();
            type('Remix').click(); await until(() => picked() === 'Arcade,Remix');
            type('Full').click(); await until(() => picked() === 'Arcade,Full');
            """, "typed=Arcade-Full");

        await Expect(Says).ToHaveTextAsync("Daily Arcade+Full S20");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ThreeQuickPressesOnAnArrowGoThreeFoldersOn(Engine engine)
    {
        await OpenAsync("Links", engine);

        await PressInThePageAsync("""
            const step = document.querySelectorAll('#folders .step')[1], name = document.querySelector('#folders .what > b');
            for (const folder of ['S21', 'S23', 'S24']) { step.click(); await until(() => name.textContent === folder); }
            """, "folder=S24");

        await Expect(Says).ToHaveTextAsync("Daily Arcade S24");
        await Expect(Page.Locator("#folders .step").Nth(1)).ToHaveAccessibleNameAsync("Next: S25");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task AFolderIsPickedByKeyboardWhereItsALinkToo(Engine engine)
    {
        await OpenAsync("Links", engine);
        await Page.Locator("#folders .now").FocusAsync();

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Says).ToHaveTextAsync("Daily Arcade S21");
        await StorybookFixture.UntilItHasLoadedAsync(Page);

        await Page.Locator("#folders .now").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectFocusAsync("Single 21");
        await Page.Keyboard.PressAsync("PageDown");
        await ExpectFocusAsync("Double 21");
        await Page.Keyboard.PressAsync("Space");
        await Expect(Says).ToHaveTextAsync("Daily Arcade D21");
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
        await Expect(Says).ToHaveTextAsync("Monthly Arcade S20");

        await Page.GoBackAsync();

        await Expect(Says).ToHaveTextAsync(AtFirst);
        await Expect(Page.Locator("#heard").GetByRole(AriaRole.Radio, new LocatorGetByRoleOptions { Name = "Daily" })).ToBeCheckedAsync();
        await Expect(Page.Locator("#tabs a").First).ToHaveAttributeAsync("aria-current", "page");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALivePageThatWroteItsAddressByItselfHearsBackAndForwardWithoutBeingLoadedAgain(Engine engine)
    {
        await OpenAsync("LiveLinks", engine);
        await Page.EvaluateAsync("() => { window.isTheSamePage = true; }");
        foreach (var page in new[] { 2, 3 })
        {
            await Button($"Page {page}").ClickAsync();
            await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/LiveLinks?page={page}");
        }

        await Page.GoBackAsync();
        await Expect(Box("went")).ToHaveTextAsync("?page=2");
        await Page.GoForwardAsync();
        await Expect(Box("went")).ToHaveTextAsync("?page=3");
        Assert.True(await Page.EvaluateAsync<bool>("window.isTheSamePage === true"));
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
        await StorybookFixture.UntilItHasLoadedAsync(Page);
    }

    private async Task PressInThePageAsync(string presses, string lastAddress)
    {
        Line.Hold();
        var asked = Page.WaitForRequestAsync(request => request.Url.EndsWith(lastAddress, StringComparison.Ordinal));
        await Page.EvaluateAsync($"() => {{ setTimeout(async () => {{ const until = async is => {{ while (!is()) await new Promise(done => setTimeout(done)); }};\n{presses} }}); }}");
        await asked;
        Line.LetGo();
    }
}
