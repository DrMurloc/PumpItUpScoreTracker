using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

[Collection("Storybook")]
public sealed class OnDemandTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Pieces => Page.Locator(".piece");

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APieceIsDrawnInTheRowThatOpensAndNoSooner(Engine engine)
    {
        await OpenAsync("Rows", engine);
        await Expect(Page.Locator(".piu-ondemand")).ToHaveCountAsync(1);
        await Expect(Row("odin")).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(Pieces).ToHaveCountAsync(0);

        await Row("odin").ClickAsync();
        await Expect(In("odin")).ToHaveTextAsync("odin, pressed 0");
        await Expect(Row("odin")).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Slot("odin").Locator(".wait")).ToBeHiddenAsync();
        await In("odin").ClickAsync();
        await Expect(In("odin")).ToHaveTextAsync("odin, pressed 1");
        await Expect(Pieces).ToHaveCountAsync(1);

        await Row("altale").ClickAsync();
        await Expect(In("altale")).ToHaveTextAsync("altale, pressed 0");
        await Row("odin").ClickAsync();
        await Expect(Slot("odin")).ToBeHiddenAsync();
        await Expect(In("odin")).ToHaveCountAsync(0);
        await In("altale").ClickAsync();
        await Expect(In("altale")).ToHaveTextAsync("altale, pressed 1");
        await Row("odin").ClickAsync();
        await Expect(In("odin")).ToHaveTextAsync("odin, pressed 0");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressMadeBeforeTheConnectionWasUpIsNotLost(Engine engine)
    {
        var connected = new TaskCompletionSource();
        await OpenAsync("Rows", engine, before: page => page.RouteAsync("**/_blazor/negotiate**", async route =>
        {
            await connected.Task;
            await route.ContinueAsync();
        }));

        await Row("odin").ClickAsync();
        await Expect(Slot("odin").Locator(".wait")).ToBeVisibleAsync();
        await Row("altale").ClickAsync();
        await Row("altale").ClickAsync();
        await Button("Open paradoxx").ClickAsync();
        await ExpectOpenAsync("paradoxx");
        await Expect(Page.Locator(".piu-ondemand")).ToHaveCountAsync(0);

        connected.SetResult();

        await Expect(In("paradoxx")).ToHaveTextAsync("paradoxx, pressed 0");
        await Expect(In("odin")).ToHaveTextAsync("odin, pressed 0");
        await Expect(Pieces).ToHaveCountAsync(2);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APieceInADialogGoesWhenTheDialogDoes(Engine engine)
    {
        await OpenAsync("Rows", engine);
        for (var i = 0; i < 2; i++)
        {
            await Button("Open paradoxx").ClickAsync();
            await In("paradoxx").ClickAsync();
            await Expect(In("paradoxx")).ToHaveTextAsync("paradoxx, pressed 1");
            await Page.Keyboard.PressAsync("Escape");
            await Expect(In("paradoxx")).ToHaveCountAsync(0);
        }
    }

    private ILocator Row(string name) => Button($"Details of {name}");

    private ILocator Slot(string name) => Page.Locator($"[data-slot={name}]");

    private ILocator In(string name) => Slot(name).Locator(".piece");
}
