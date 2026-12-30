using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DiscardTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Cleaner = "Cleaner - SHORT CUT -";

    private ILocator Chart => Page.Locator("#chart input");

    private ILocator Other => Page.Locator("#other input");

    private ILocator Cards => Page.Locator("#cards input");

    private ILocator From => Page.Locator("#speeds [data-thumb=from]");

    private ILocator Comment => Page.Locator("#comment textarea");

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    public async Task WhateverWasChangedIsAsItWasOnceItIsDiscardedAndThePageCanWriteThereAgain(Engine engine)
    {
        const string before = "Odin, none, 7, 20 to 60, Remix, []";
        await OpenAsync("LiveDiscards", engine);
        await Expect(Box("page")).ToHaveTextAsync(before);
        await OpenDialogAsync("draw");
        await Chart.FillAsync("cleaner");
        await Row("chart").ClickAsync();
        await Other.FillAsync("stag");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page")).ToHaveTextAsync($"{Cleaner}, STAGER, 7, 20 to 60, Remix, []");
        await Cards.FillAsync("12");
        await From.PressAsync("ArrowLeft");
        await Page.Locator("#types").GetByText("Arcade").ClickAsync();
        await Page.Locator("#types").GetByText("Remix").ClickAsync();
        await Comment.FillAsync("count eights");
        await Expect(Box("page")).ToHaveTextAsync($"{Cleaner}, STAGER, 12, 15 to 60, Arcade, [count eights]");

        await Page.Locator("#draw > .head > .piu-iconbtn:last-child").ClickAsync();
        await Button("Discard").ClickAsync();

        await ExpectClosedAsync("draw");
        await Expect(Box("page")).ToHaveTextAsync(before);
        await PressAsync("write");
        await OpenDialogAsync("draw");
        await Expect(Chart).ToHaveValueAsync("Odin");
        await Expect(Other).ToHaveValueAsync("");
        await Expect(Cards).ToHaveValueAsync("7");
        await Expect(From).ToHaveValueAsync("20");
        await Expect(Page.Locator("#types input:checked")).ToHaveCountAsync(1);
        await Expect(Comment).ToHaveValueAsync("the other chart's");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Safari)]
    public async Task APickWithoutALetterTypedIsAChangeAndItsRowCanBePressedInADialog(Engine engine)
    {
        await OpenAsync("LiveDiscards", engine, phone: true);
        await OpenDialogAsync("draw");
        await Other.ClickAsync();
        await Row("other").ClickAsync();
        await Expect(Box("page")).ToHaveTextAsync($"Odin, {Cleaner}, 7, 20 to 60, Remix, []");

        await Page.Locator("#draw > .head > .piu-iconbtn:last-child").ClickAsync();
        await Expect(Page.Locator("#draw .ask")).ToContainTextAsync("Discard this draw?");
        await Button("Discard").ClickAsync();

        await Expect(Box("page")).ToHaveTextAsync("Odin, none, 7, 20 to 60, Remix, []");
    }

    private ILocator Row(string picker) => Page.Locator($"#{picker} [role=option][data-name=\"{Cleaner}\"]");
}
