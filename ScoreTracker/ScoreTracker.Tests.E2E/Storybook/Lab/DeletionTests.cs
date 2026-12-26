using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DeletionTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Agree => Page.Locator("#scores .agree input");

    private ILocator Go => Page.Locator("#scores > .foot > .piu-btn");

    private ILocator Word => Page.Locator("#account .agree input");

    private ILocator GoToo => Page.Locator("#account > .foot > .piu-btn");

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATickAndAPressDeleteAndWhatTookTheFormsPlaceHasTheFocus(Engine engine)
    {
        await OpenAsync("LiveDeletions", engine);
        await Expect(Go).ToHaveAttributeAsync("aria-disabled", "true");
        await Agree.FocusAsync();
        await Page.Keyboard.PressAsync("Space");
        await Expect(Go).Not.ToHaveAttributeAsync("aria-disabled", "true");
        await Go.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Box("page")).ToHaveTextAsync("XX scores, deleted 1");
        await Expect(Box("scores")).ToHaveCountAsync(0);
        await Expect(Box("gone")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnotherPickTakesTheTickBackAtOnceAndAPressRightAfterItDeletesNothing(Engine engine)
    {
        await OpenAsync("LiveDeletions", engine);
        await Agree.CheckAsync();
        await TicksAsync(2);
        Line.EachWay = TimeSpan.FromMilliseconds(300);

        var atOnce = await Page.EvaluateAsync<string>("""
            () => {
              const agree = document.querySelector('#scores .agree input'), go = document.querySelector('#scores > .foot > .piu-btn');
              document.querySelector('#Phoenix input').click(); const now = `${agree.checked}, ${go.getAttribute('aria-disabled')}`; go.click(); return now;
            }
            """);

        Assert.Equal("false, true", atOnce);
        await Expect(Box("page")).ToHaveTextAsync("Phoenix scores and XX scores, deleted 0");
        await Expect(Agree).Not.ToBeCheckedAsync();
        await Expect(Go).ToHaveAttributeAsync("aria-disabled", "true");
        await Agree.CheckAsync();
        await Go.ClickAsync();
        await Expect(Box("page")).ToHaveTextAsync("Phoenix scores and XX scores, deleted 1");
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressWhileItIsOffLeadsToWhatIsMissing(Engine engine)
    {
        await OpenAsync("LiveDeletions", engine);
        await PressThoughItIsOffAsync(Go);
        await Expect(Agree).ToBeFocusedAsync();
        await Expect(Page.Locator("#scores .agree [data-lit]")).ToHaveCountAsync(1);

        await Page.Locator("#XX input").UncheckAsync();
        await Expect(Go).ToHaveTextAsync("Select what to delete");
        await PressThoughItIsOffAsync(Go);
        await Expect(Page.Locator("#XX input")).ToBeFocusedAsync();
        await TicksAsync(2);
        await Expect(Box("page")).ToHaveTextAsync(", deleted 0");
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheWordCountsTheMomentItIsTypedAndEnterInItsBoxDoesNothing(Engine engine)
    {
        await OpenAsync("LiveDeletions", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(300);
        await Word.ClickAsync();
        await Page.Keyboard.TypeAsync("nightjay");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Page.Locator("#account .agree .error")).ToHaveTextAsync("That isn’t NIGHTJAR.");
        await PressThoughItIsOffAsync(GoToo);
        await Expect(Word).ToBeFocusedAsync();

        await Word.FillAsync("nightjar");
        await Page.Keyboard.PressAsync("Enter");
        await TicksAsync(3);
        await Expect(Box("page")).ToHaveTextAsync("XX scores, deleted 0");
        await GoToo.ClickAsync();
        await Expect(Box("page")).ToHaveTextAsync("XX scores, deleted 100");
        await Expect(Word).ToHaveValueAsync("");
    }

    [Theory]
    [Trait("Verifies", "LIB-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATickThatWasLostWithTheLineLeavesTheButtonOff(Engine engine)
    {
        await OpenAsync("LiveDeletions", engine);
        await LoseTheLineAsync();
        await Expect(Agree).ToHaveAttributeAsync("aria-disabled", "true");
        await BringTheLineBackAsync();

        await Expect(Go).ToHaveAttributeAsync("aria-disabled", "true");
        await Agree.CheckAsync();
        await Go.ClickAsync();
        await Expect(Box("page")).ToHaveTextAsync("XX scores, deleted 1");
    }

    private static Task PressThoughItIsOffAsync(ILocator button) => button.ClickAsync(new LocatorClickOptions { Force = true });
}
