using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DockTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Bar => Page.Locator("#dock > .in");

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneItStandsAtTheFootWithAMessageOnItAndNothingHiddenUnderIt(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, phone: true, before: page => page.AddInitScriptAsync(MessagesStandAHundredTimesLonger));
        await Expect(Bar).ToBeInViewportAsync();
        await PressAsync("say");
        var message = Page.Locator(".piu-toast");
        await StillAsync(message);

        var (bar, on) = ((await Bar.BoundingBoxAsync())!, (await message.BoundingBoxAsync())!);
        Assert.True(on.Y + on.Height <= bar.Y, $"the message ends at {on.Y + on.Height} and the dock starts at {bar.Y}");
        Assert.Equal(800 - bar.Y, await Page.EvaluateAsync<float>("parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--dock'))"), 1f);

        await Box("share").EvaluateAsync("share => share.scrollIntoView({ block: 'end', behavior: 'instant' })");
        Assert.True((await Box("share").BoundingBoxAsync())!.Y + 40 <= (await Bar.BoundingBoxAsync())!.Y);
    }

    [Theory]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Chrome, false)]
    public async Task FullScreenHasItsWayBackFirstAndEscapeTakesIt(Engine engine, bool phone)
    {
        await OpenAsync("LiveAnswers", engine, phone);
        await PressAsync("full");
        var back = Button("Exit full screen");
        await Expect(back).ToBeFocusedAsync();
        await Expect(Box("dock").GetByText("Save from the dock")).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = phone });

        await back.ClickAsync();
        await Expect(back).ToBeHiddenAsync();
        await PressAsync("full");
        await Expect(back).ToBeFocusedAsync();
        await OpenDialogAsync("words");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("words");
        await Expect(back).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");

        await Expect(back).ToBeHiddenAsync();
        await Expect(Page.Locator("#dock[data-focus]")).ToHaveCountAsync(0);
    }
}
