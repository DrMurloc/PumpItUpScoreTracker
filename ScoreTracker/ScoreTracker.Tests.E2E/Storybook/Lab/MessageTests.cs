using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class MessageTests(StorybookFixture storybook) : LabTest(storybook)
{
    private static readonly string[] Rivals = ["TWISTR", "BRACKETS", "Rocío"];

    private ILocator Messages => Page.Locator(".piu-toast:not([data-gone])");

    private ILocator Undo => Messages.Locator(".act");

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeRivalsQuicklyAreOneMessageAndItsUndoBringsAllThreeBack(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await Expect(Page.Locator(".piu-toasts")).ToHaveCountAsync(0);

        foreach (var rival in Rivals) await PressAsync($"remove-{rival}");
        await Expect(Messages).ToHaveTextAsync(["Removed 3 rivalsUndo"]);
        await Expect(Box("rivals")).ToHaveTextAsync("");
        await Undo.ClickAsync();

        await Expect(Box("rivals")).ToHaveTextAsync("TWISTR, BRACKETS, Rocío");
        await Expect(Messages).ToHaveTextAsync(["All 3 are back"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task AMessageStandsAboveEveryOpenDialogAndCanBePressedThere(Engine engine, bool phone)
    {
        await OpenOnASlowMachineAsync(engine, phone);
        await OpenDialogAsync("box");
        await PressAsync("undo-inside");
        await ExpectItCanBePressedAsync();

        await OpenDialogAsync("inner");
        await ExpectItCanBePressedAsync();
        await PressAsync("undo-deeper");
        await Expect(Messages).ToHaveCountAsync(2);
        await Undo.Last.ClickAsync();
        await Expect(Messages.Last).ToHaveTextAsync("The set is back");
        await ExpectOpenAsync("inner");

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("inner");
        await OpenDialogAsync("next");
        await Undo.ClickAsync();
        await Expect(Box("saved")).ToHaveTextAsync("2");
        await ExpectOpenAsync("next");
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhenItsDialogClosesTheMessageGoesOnInThePage(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await OpenDialogAsync("box");
        await PressAsync("undo-inside");
        await ExpectItCanBePressedAsync();

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("box");
        await ExpectItCanBePressedAsync();
        await Undo.ClickAsync();

        await Expect(Box("saved")).ToHaveTextAsync("1");
        await Expect(Messages).ToHaveTextAsync(["The set is back"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItStaysEightSecondsLongerUnderAMouseOrWithTheFocusAndAFailureStays(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.Clock.InstallAsync());
        await Page.Clock.PauseAtAsync(DateTime.UtcNow.AddSeconds(2));
        foreach (var (press, messages) in new[] { ("fail", 1), ("say", 2) })
        {
            await PressAsync(press);
            for (var wait = 0; wait < 300 && await Messages.CountAsync() < messages; wait++) await Page.Clock.RunForAsync(100);
            await Expect(Messages).ToHaveCountAsync(messages);
        }

        await Messages.Last.HoverAsync();
        await Page.Clock.RunForAsync(9_000);
        await Expect(Messages).ToHaveCountAsync(2);
        await Page.Mouse.MoveAsync(700, 300);
        await Messages.Last.GetByRole(AriaRole.Button).FocusAsync();
        await Page.Clock.RunForAsync(9_000);
        await Expect(Messages).ToHaveCountAsync(2);
        await Box("words-typed").FocusAsync();
        await Page.Clock.RunForAsync(7_000);
        await Expect(Messages).ToHaveCountAsync(2);
        await Page.Clock.RunForAsync(1_500);

        await Expect(Messages).ToHaveTextAsync(["Couldn’t save the draw.Try again"]);
        await Undo.ClickAsync();
        await Expect(Messages).ToHaveCountAsync(0);
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThreeStayAtMostAndAFailureIsTheLastToMakeRoom(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);

        foreach (var press in new[] { "fail", "say", "go", "remove-TWISTR" }) await PressAsync(press);

        await Expect(Messages).ToHaveTextAsync(["Couldn’t save the draw.Try again", "Import finished.See them", "Removed TWISTR from your rivalsUndo"]);
    }

    [Theory]
    [Trait("Verifies", "LIB-011")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EscapeClosesTheMessageTheFocusIsInAndNothingAroundIt(Engine engine)
    {
        await OpenOnASlowMachineAsync(engine);
        await OpenDialogAsync("words");
        await Box("comment").FillAsync("The last run is all drills");
        await PressAsync("undo-typed");
        await Undo.FocusAsync();

        await Page.Keyboard.PressAsync("Escape");

        await Expect(Messages).ToHaveCountAsync(0);
        await ExpectOpenAsync("words");
        await Expect(Page.Locator("#words[data-asking]")).ToHaveCountAsync(0);
        await Expect(Box("comment")).ToHaveValueAsync("The last run is all drills");
    }

    [Fact]
    public async Task ThePictureOfAMessageIsWhatTheScriptDraws()
    {
        const string drawn = """
            all => all.map(message => {
              const said = part => {
                if (part.nodeType === 3) return part.data.trim();
                if (part.nodeType !== 1 || part.matches('.life')) return '';
                const attributes = [...part.attributes].filter(({ name }) => !/^(style|href|type|data-live|data-local)$/.test(name) && !(name === 'data-size' && part.localName === 'svg')).map(({ name, value }) => `${name}=${value}`).sort().join(' ');
                return `<${part.matches('.act') ? 'act' : part.localName} ${attributes}>${[...part.childNodes].map(said).join('')}</>`;
              };
              return said(message);
            })
            """;
        await OpenOnASlowMachineAsync(Engine.Chrome);
        await Page.GotoAsync("/Components/Toast");
        var examples = Page.Locator(".live:not([inert]) .pg-kinds > li");
        await Expect(examples).ToHaveCountAsync(4);

        var pictures = await examples.Locator(".piu-toast").EvaluateAllAsync<string[]>(drawn);
        var real = new List<string>();
        foreach (var example in await examples.AllAsync())
        {
            await example.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Show it" }).ClickAsync();
            var message = Page.Locator(".piu-toasts > .piu-toast:not([data-gone])");
            await Expect(message).ToHaveCountAsync(1);
            real.AddRange(await message.EvaluateAllAsync<string[]>(drawn));
            await message.GetByLabel("Dismiss").ClickAsync();
            await Expect(message).ToHaveCountAsync(0);
        }

        Assert.All(real.Zip(pictures), pair => Assert.Equal(pair.First, pair.Second));
    }

    private Task OpenOnASlowMachineAsync(Engine engine, bool phone = false)
    {
        return OpenAsync("LiveAnswers", engine, phone, page => page.AddInitScriptAsync(MessagesStandAHundredTimesLonger));
    }

    private async Task ExpectItCanBePressedAsync()
    {
        await Expect(Undo.Last).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("""
            () => { const at = [...document.querySelectorAll('.piu-toast:not([data-gone]) .act')].at(-1).getBoundingClientRect(); return document.elementFromPoint(at.left + at.width / 2, at.top + at.height / 2)?.closest('.act') !== null; }
            """);
    }
}
