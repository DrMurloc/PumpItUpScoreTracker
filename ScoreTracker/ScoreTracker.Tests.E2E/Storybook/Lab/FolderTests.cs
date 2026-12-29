using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class FolderTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int LongerThanItGathers = 1_000;

    private ILocator Now => Page.Locator("#folders .now");

    private ILocator Heard => Box("heard");

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task FivePressesMoveTheNameAtOnceAndThePageHearsOfItOnce(Engine engine)
    {
        await OpenAsync("LiveFolders", engine, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();

        await Page.EvaluateAsync("for (let press = 0; press < 5; press++) document.querySelectorAll('#folders .step')[1].click()");

        await Expect(Now).ToHaveAccessibleNameAsync("Folder: S26");
        await Page.Clock.RunForAsync(LongerThanItGathers);
        await Expect(Heard).ToHaveTextAsync("S26");
        await Page.Clock.RunForAsync(LongerThanItGathers);
        await RedrawAsync();
        await Expect(Heard).ToHaveTextAsync("S26");
        Assert.Equal("true", await Page.Locator("#folders .step").Nth(1).GetAttributeAsync("aria-disabled"));
        await Expect(Page.Locator("#folders img.piu-bubble").First).ToHaveAttributeAsync("src", new System.Text.RegularExpressions.Regex("s26\\.png", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)));

        await PressAsync("elsewhere");
        await Expect(Now).ToHaveAccessibleNameAsync("Folder: D23");
        await PressAsync("stubborn");
        await Page.Locator("#folders .step").Nth(1).ClickAsync();
        await Expect(Now).ToHaveAccessibleNameAsync("Folder: D24");
        await Page.Clock.RunForAsync(LongerThanItGathers);
        await Expect(Heard).ToHaveTextAsync("S26 D24");
        await Expect(Now).ToHaveAccessibleNameAsync("Folder: D23");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ThePanelOpensAtYourFolderAndTheKeysGoOverWhatIsGrey(Engine engine)
    {
        await OpenAsync("LiveFolders", engine);
        await Now.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await ExpectAtAsync("s19");

        foreach (var (key, folder) in new[] { ("ArrowRight", "s20"), ("End", "s26"), ("ArrowLeft", "s25"), ("ArrowLeft", "s22"), ("PageDown", "d22"), ("Home", "d1"), ("2", "d2"), ("3", "d23"), ("PageUp", "s22"), ("ArrowUp", "s12") })
        {
            await Page.Keyboard.PressAsync(key);
            await ExpectAtAsync(folder);
        }

        await Page.Keyboard.PressAsync("Enter");
        await Expect(Heard).ToHaveTextAsync("S12");
        await Expect(Page.Locator("#folders [popover]:popover-open")).ToHaveCountAsync(0);
        await Expect(Now).ToHaveAccessibleNameAsync("Folder: S12");

        await Now.ClickAsync();
        await ExpectAtAsync("s12");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Now).ToBeFocusedAsync();
        await RedrawAsync();
        await Expect(Heard).ToHaveTextAsync("S12");
        await Expect(Now).ToHaveAccessibleNameAsync("Folder: S12");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItStaysUnderTheTopBarAndANewFolderIsReadFromItsTop(Engine engine)
    {
        await OpenAsync("LiveFolders", engine);
        await Page.EvaluateAsync("scrollTo({ top: 1000, behavior: 'instant' })");
        await Page.WaitForFunctionAsync("document.querySelector('#folders .piu-folderpicker').dataset.stuck !== undefined");
        var top = await Page.EvaluateAsync<double>("document.querySelector('#folders .piu-folderpicker').getBoundingClientRect().top");

        await Page.Locator("#folders .step").Nth(1).ClickAsync();
        await Expect(Heard).ToHaveTextAsync("S20");

        Assert.InRange(await Page.EvaluateAsync<double>("document.querySelector('#folders').getBoundingClientRect().top") - top, -2, 2);
        Assert.InRange(await Page.EvaluateAsync<double>("document.querySelector('#folders .piu-folderpicker').getBoundingClientRect().top") - top, -2, 2);

        await OpenDialogAsync("inside");
        await Page.EvaluateAsync("document.querySelector('#inside > .body').scrollTo({ top: 600, behavior: 'instant' })");
        await Page.WaitForFunctionAsync("document.querySelector('#inside > .body').scrollTop > 500");
        await Page.Locator("#inside .step").Nth(1).ClickAsync();
        await Expect(Heard).ToHaveTextAsync("S20 S21");
        await Page.WaitForFunctionAsync("document.querySelector('#inside > .body').scrollTop < 5");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ALadderIsOneStopForTheTabKeyAndTheArrowsGoAlongIt(Engine engine)
    {
        await OpenAsync("LiveFolders", engine);
        var step = Page.Locator("#ladder .step");
        await step.Nth(2).FocusAsync();
        var perLine = await Page.EvaluateAsync<int>("(all => all.filter(each => each.offsetTop === all[0].offsetTop).length)([...document.querySelectorAll('#ladder .step')])");

        foreach (var (key, at) in new[] { ("ArrowRight", 3), ("ArrowLeft", 2), ("Home", 0), ("ArrowDown", perLine), ("ArrowUp", 0), ("End", 12), ("ArrowRight", 12) })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(step.Nth(at)).ToBeFocusedAsync();
        }

        await Page.Keyboard.PressAsync("Enter");
        await Expect(Heard).ToHaveTextAsync("MASTER");
        await Page.Keyboard.PressAsync("Tab");
        await ExpectFocusAsync("after");
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(step.Nth(12)).ToBeFocusedAsync();
    }

    private Task ExpectAtAsync(string folder) => Page.WaitForFunctionAsync("folder => document.activeElement?.dataset.folder === folder", folder);
}
