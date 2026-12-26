using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DiscardTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string Cleaner = "Cleaner - SHORT CUT -";

    private ILocator Chart => Page.Locator("#chart input");

    private ILocator Other => Page.Locator("#other input");

    private ILocator Cards => Page.Locator("#cards input");

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatWasPickedInASearchIsAsItWasOnceItIsDiscarded(Engine engine)
    {
        await OpenAsync("LiveDiscards", engine);
        await OpenDialogAsync("draw");
        await Chart.FillAsync("cleaner");
        await Row("chart").ClickAsync();
        await Expect(Box("page")).ToHaveTextAsync($"{Cleaner}, none, 7");
        await Other.FillAsync("stag");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("page")).ToHaveTextAsync($"{Cleaner}, STAGER, 7");
        await Cards.FillAsync("12");
        await Expect(Box("page")).ToHaveTextAsync($"{Cleaner}, STAGER, 12");

        await Page.Locator("#draw > .head > .piu-iconbtn:last-child").ClickAsync();
        await Button("Discard").ClickAsync();

        await ExpectClosedAsync("draw");
        await Expect(Box("page")).ToHaveTextAsync("Odin, none, 7");
        await OpenDialogAsync("draw");
        await Expect(Chart).ToHaveValueAsync("Odin");
        await Expect(Other).ToHaveValueAsync("");
        await Expect(Cards).ToHaveValueAsync("7");
    }

    [Theory]
    [Trait("Verifies", "LIB-007")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task APickWithoutALetterTypedIsAChangeAndItsRowCanBePressedInADialog(Engine engine, bool phone)
    {
        await OpenAsync("LiveDiscards", engine, phone: phone);
        await OpenDialogAsync("draw");
        await Other.ClickAsync();
        await Row("other").ClickAsync();
        await Expect(Box("page")).ToHaveTextAsync($"Odin, {Cleaner}, 7");

        await Page.Locator("#draw > .head > .piu-iconbtn:last-child").ClickAsync();
        await Expect(Page.Locator("#draw .ask")).ToContainTextAsync("Discard this draw?");
        await Button("Discard").ClickAsync();

        await Expect(Box("page")).ToHaveTextAsync("Odin, none, 7");
    }

    private ILocator Row(string picker) => Page.Locator($"#{picker} [role=option][data-name=\"{Cleaner}\"]");
}
