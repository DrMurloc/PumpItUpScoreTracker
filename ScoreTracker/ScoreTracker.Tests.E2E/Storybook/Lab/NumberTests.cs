using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class NumberTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const float TwelveASecond = 1000f / 12;

    private ILocator Cards => Page.Locator("#cards input");

    private ILocator Error => Page.Locator("#cards > .error");

    [Theory]
    [Trait("Verifies", "LIB-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ANumberTypedFastOnASlowLineIsAllThereWithItsSeparators(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await In("en").ClickAsync();
        await Page.Keyboard.TypeAsync("1234567.89", new KeyboardTypeOptions { Delay = TwelveASecond });

        await Expect(In("en")).ToHaveValueAsync("1,234,567.89");
        await Expect(Box("page-en")).ToHaveTextAsync("[1234567.89]");
        await TicksAsync(3);
        await Expect(In("en")).ToHaveValueAsync("1,234,567.89");
        await Expect(In("en")).ToHaveAttributeAsync("aria-valuenow", "1234567.89");
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ACommaAndAPointBothWorkInEveryLanguageTypedOrPasted(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        foreach (var (language, written) in new[] { ("en", "1,234.5"), ("pt", "1.234,5"), ("fr", "1\u202f234,5") })
        foreach (var text in new[] { "1.234,5", "1,234.5", "1234.5", "1234,5" })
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
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task SixtyStaysSaysWhatTheMostIsOnLeavingAndGoesOnceItIsRight(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        await Cards.ClickAsync();
        await Page.Keyboard.TypeAsync("60", new KeyboardTypeOptions { Delay = TwelveASecond });
        await TicksAsync(3);
        await Expect(Error).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Error).ToHaveTextAsync("Pick 30 or fewer.");
        await Expect(Cards).ToBeFocusedAsync();
        await In("en").ClickAsync();
        await TicksAsync(2);
        await Expect(Cards).ToHaveValueAsync("60");
        await Expect(Box("page-cards")).ToHaveTextAsync("[7], told 0");

        await Cards.HoverAsync();
        await Page.Mouse.WheelAsync(0, 300);
        await Expect(Cards).ToHaveValueAsync("60");
        await Cards.ClickAsync();
        await Page.Keyboard.TypeAsync("6");
        await Expect(Cards).ToHaveValueAsync("6");
        await Expect(Error).ToHaveCountAsync(0);
        await Expect(Box("page-cards")).ToHaveTextAsync("[6], told 1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task PlusRunsWhileItIsHeldStopsAtTheMostAndTellsThePageOnce(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        var (less, more) = (Page.Locator("#cards [data-nudge='-1']"), Page.Locator("#cards [data-nudge='1']"));

        await more.HoverAsync();
        await Page.Mouse.DownAsync();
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

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task InASentenceTheFieldSaysWhatIsWrongAndTheOtherNumberHasItsTurn(Engine engine)
    {
        await OpenOnASlowLineAsync(engine);
        var (below, above, error) = (Page.GetByLabel("Levels below"), Page.GetByLabel("Levels above"), Page.Locator("#levels > .error"));
        await below.FillAsync("9");
        await above.FillAsync("8");
        await Expect(error).ToHaveTextAsync("Pick 5 or fewer.");
        await Expect(below).ToHaveAttributeAsync("aria-invalid", "true");
        await In("en").ClickAsync();
        await Expect(above).ToHaveAttributeAsync("aria-invalid", "true");

        await below.FillAsync("0");
        await Expect(below).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(error).ToHaveCountAsync(1);
        await above.FillAsync("3");
        await Expect(error).ToHaveCountAsync(0);
        await Expect(Box("page-levels")).ToHaveTextAsync("[0] to [3]");
    }

    [Theory]
    [Trait("Verifies", "LIB-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutTheLinePlusStillAddsAndThePageHearsItOnceTheLineIsBack(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        await LoseTheLineAsync();
        await Page.Locator("#cards [data-nudge='1']").ClickAsync();
        await Page.Locator("#cards [data-nudge='1']").ClickAsync();
        await In("en").FillAsync("12.5");
        await Expect(Cards).ToHaveValueAsync("9");

        await BringTheLineBackAsync();
        await Expect(Box("page-cards")).ToHaveTextAsync("[9], told 1");
        await Expect(Box("page-en")).ToHaveTextAsync("[12.5]");
        await TicksAsync(2);
        await Expect(Cards).ToHaveValueAsync("9");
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

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ANumberTooLongForItsTypeOrForTheLineStaysAndSaysSo(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        await PasteAsync("cards", new string('9', 400));
        await In("en").ClickAsync();
        await Expect(Error).ToHaveTextAsync("Pick 30 or fewer.");

        await PasteAsync("en", new string('9', 40_000));
        await Cards.ClickAsync();
        await Expect(Page.Locator("#en > .error")).ToContainTextAsync("letters too many.");
        Assert.Equal(53_333, (await In("en").InputValueAsync()).Length);
        await Expect(Offline).ToHaveCountAsync(0);
        await TicksAsync(2);
    }

    private ILocator In(string id) => Page.Locator($"#{id} input");

    private Task PasteAsync(string id, string text) => In(id).EvaluateAsync(
        "(box, text) => { box.focus(); box.select(); box.dispatchEvent(Object.assign(new Event('paste', { bubbles: true, cancelable: true }), { clipboardData: { getData: () => text } })); }", text);

    private async Task OpenOnASlowLineAsync(Engine engine)
    {
        await OpenAsync("LiveNumbers", engine);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
    }

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
