using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class NumberTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int LongerThanItRuns = 4_000;

    private ILocator Cards => Page.Locator("#cards input");

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    public async Task ACommaAndAPointBothWorkInEveryLanguageTypedOrPasted(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        foreach (var (language, written, text) in new[] { ("en", "1,234.5", "1.234,5"), ("pt", "1.234,5", "1,234.5"), ("fr", "1\u202f234,5", "1234.5") })
        {
            await In(language).FillAsync("");
            await Page.Keyboard.TypeAsync(text);
            await Expect(In(language)).ToHaveValueAsync(written);
            await Expect(Box($"page-{language}")).ToHaveTextAsync("[1234.5]");

            await In(language).FillAsync("");
            await Expect(Box($"page-{language}")).ToHaveTextAsync("[]");
            await PasteAsync(language, $"{text} points");
            await Expect(In(language)).ToHaveValueAsync(written);
            await Expect(Box($"page-{language}")).ToHaveTextAsync("[1234.5]");
        }

        await In("pt").FillAsync("");
        await Page.Keyboard.TypeAsync("17.5");
        await Expect(In("pt")).ToHaveValueAsync("17,5");
        await Page.Keyboard.TypeAsync("00");
        await Expect(In("pt")).ToHaveValueAsync("17.500");
        await PasteAsync("en", "12,345");
        await Expect(In("en")).ToHaveValueAsync("12,345");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task PlusRunsWhileItIsHeldStopsAtTheMostAndTellsThePageOnce(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        var (less, more) = (Page.Locator("#cards [data-nudge='-1']"), Page.Locator("#cards [data-nudge='1']"));

        await StopTheClockAsync();
        await more.HoverAsync();
        await Page.Mouse.DownAsync();
        await Page.Clock.RunForAsync(LongerThanItRuns);
        await Expect(Cards).ToHaveValueAsync("30");
        await Expect(more).ToHaveAttributeAsync("data-end", "");
        await Page.Mouse.UpAsync();
        await Expect(Box("page-cards")).ToHaveTextAsync("[30], told 1");
        await more.ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Cards).ToHaveValueAsync("30");

        await less.ClickAsync();
        await Expect(Cards).ToHaveValueAsync("29");
        await Expect(more).Not.ToHaveAttributeAsync("data-end", "");
        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "3", Exact = true }).ClickAsync();
        await Expect(Cards).ToHaveValueAsync("3");
        await Expect(Box("page-cards")).ToHaveTextAsync("[3], told 3");
        await Expect(Page.Locator("#cards [data-quick][aria-pressed=true]")).ToHaveTextAsync(["3"]);

        await Cards.PressAsync("ArrowDown");
        await Cards.PressAsync("ArrowDown");
        await Cards.PressAsync("ArrowDown");
        await Expect(Cards).ToHaveValueAsync("1");
        await Expect(less).ToHaveAttributeAsync("aria-disabled", "true");
        await Page.Clock.RunForAsync(LongerThanItRuns);
        await Expect(Box("page-cards")).ToHaveTextAsync("[1], told 4");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheCursorStaysBetweenTheSameDigitsAndTheFirstPressTakesTheWholeNumber(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        await In("en").ClickAsync();
        await Page.Keyboard.TypeAsync("123456");
        await Page.Keyboard.PressAsync("Home");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.TypeAsync("90");
        await Expect(In("en")).ToHaveValueAsync("19,023,456");
        await Page.Keyboard.TypeAsync("7");
        await Expect(In("en")).ToHaveValueAsync("190,723,456");
        await Page.Keyboard.PressAsync("Backspace");
        await Page.Keyboard.PressAsync("Delete");
        await Expect(In("en")).ToHaveValueAsync("1,903,456");

        await Cards.ClickAsync();
        await Page.Keyboard.TypeAsync("12");
        await Expect(Cards).ToHaveValueAsync("12");
        await Expect(Box("page-cards")).ToContainTextAsync("[12]");
        await Page.Locator("#cards .unit").ClickAsync(new LocatorClickOptions { Force = true });
        await Expect(Cards).ToBeFocusedAsync();
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task DigitsAJapaneseKeyboardWritesInItsOwnWidthAreReadWhileTheyAreTypedToo()
    {
        await OpenAsync("LiveNumbers", Engine.Chrome);
        await In("en").ClickAsync();
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);

        await ComposeAsync("\uff11\uff12\uff13\uff14");
        await Expect(Box("page-en")).ToHaveTextAsync("[1234]");
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "\uff11\uff12\uff13\uff14\uff15" });

        await Expect(In("en")).ToHaveValueAsync("12,345");
        await Expect(Box("page-en")).ToHaveTextAsync("[12345]");
        return;

        Task ComposeAsync(string text) => keyboard.SendAsync("Input.imeSetComposition", new Dictionary<string, object> { ["text"] = text, ["selectionStart"] = text.Length, ["selectionEnd"] = text.Length });
    }

    private ILocator In(string id) => Page.Locator($"#{id} input");

    private Task PasteAsync(string id, string text) => In(id).EvaluateAsync(
        "(box, text) => { box.focus(); box.select(); box.dispatchEvent(Object.assign(new Event('paste', { bubbles: true, cancelable: true }), { clipboardData: { getData: () => text } })); }", text);

    private async Task OpenOnASlowLineAsync(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
    }
}
