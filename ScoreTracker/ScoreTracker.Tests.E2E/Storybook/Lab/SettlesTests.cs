using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class SettlesTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string ItsClockStandsStill = "window.passed = 0; performance.now = () => passed; Object.defineProperty(Event.prototype, 'timeStamp', { get: () => passed });";

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ASecondPressDoesNothingToTheRowThatCameUpUnderIt(Engine engine)
    {
        await OpenAsync("LiveSettles", engine, phone: true, page => page.AddInitScriptAsync(ItsClockStandsStill));
        var (x, y) = await MiddleAsync("here-Altale");

        await PressAtAsync(x, y, phone: true);
        await Expect(Box("here-Altale")).ToHaveCountAsync(0);
        await PressAtAsync(x + 5, y - 5, phone: true);
        await PassAsync(499);
        await PressAtAsync(x, y, phone: true);
        await RedrawAsync();
        await Expect(Box("here-MilK")).ToBeVisibleAsync();

        await PassAsync(500);
        await PressAtAsync(x, y, phone: true);
        await Expect(Box("here-MilK")).ToHaveCountAsync(0);
        await Expect(Box("here-See")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task TheSameButtonAndOneThatStoodBesideItCountAtOnce(Engine engine)
    {
        await OpenAsync("LiveSettles", engine, phone: true, page => page.AddInitScriptAsync(ItsClockStandsStill));
        var (x, y) = await MiddleAsync("plus");

        await PressAtAsync(x + 8, y, phone: true);
        await PressAtAsync(x + 8, y, phone: true);
        await PressAtAsync(x + 8, y, phone: true);
        await PressAtAsync(x + 22, y, phone: true);

        await Expect(Box("more")).ToHaveTextAsync("3");
        await Expect(Box("beside")).ToHaveTextAsync("1");

        await PassAsync(500);
        var next = (await Box("next").BoundingBoxAsync())!;
        await PressAtAsync(next.X + next.Width + 8, next.Y + 20, phone: false);
        await PressAtAsync(next.X + next.Width - 8, next.Y + 20, phone: false);
        await Expect(Box("beside")).ToHaveTextAsync("2");

        await PassAsync(500);
        (x, y) = await MiddleAsync("elsewhere-Altale");
        await PressAtAsync(x, y, phone: true);
        await Expect(Box("elsewhere-Altale")).ToHaveCountAsync(0);
        await PressAtAsync(x, y, phone: true);
        await Expect(Box("elsewhere-MilK")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ADialogThatHasJustOpenedHearsNoPressAndStaysOpen(Engine engine)
    {
        await OpenAsync("LiveSettles", engine, before: page => page.AddInitScriptAsync(ItsClockStandsStill));
        var (x, y) = await MiddleAsync("ask");
        await PressAsync("ask");
        await ExpectOpenAsync("sure");

        await PressAtAsync(x, y, phone: false);
        await PressAsync("begin");
        await PassAsync(499);
        await PressAsync("begin");
        await RedrawAsync();
        await Expect(Box("begun")).ToHaveTextAsync("0");
        await ExpectOpenAsync("sure");

        await PassAsync(500);
        await PressAsync("begin");
        await Expect(Box("begun")).ToHaveTextAsync("1");

        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("sure");
        await PassAsync(500);
        await Box("ask").FocusAsync();
        for (var press = 0; press < 5; press++) await Page.Keyboard.DownAsync("Enter");
        await Page.Keyboard.UpAsync("Enter");
        await ExpectOpenAsync("sure");
        await RedrawAsync();
        await ExpectOpenAsync("sure");
        await Expect(Box("begun")).ToHaveTextAsync("1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ADockWithOtherButtonsHearsNoPress(Engine engine)
    {
        await OpenAsync("LiveSettles", engine, phone: true, before: page => page.AddInitScriptAsync(ItsClockStandsStill));
        await PressAsync("done");
        await Expect(Box("fresh")).ToBeVisibleAsync();

        var fresh = (await Box("fresh").BoundingBoxAsync())!;
        await PressAtAsync(fresh.X + fresh.Width - 5, fresh.Y + fresh.Height - 5, phone: false);
        await RedrawAsync();
        await Expect(Box("saved")).ToHaveTextAsync("0");

        await PassAsync(500);
        await PressAsync("fresh");
        await Expect(Box("saved")).ToHaveTextAsync("1");
    }

    private Task PassAsync(int milliseconds) => Page.EvaluateAsync($"window.passed += {milliseconds}");

    private Task PressAtAsync(float x, float y, bool phone) => phone ? Page.Touchscreen.TapAsync(x, y) : Page.Mouse.ClickAsync(x, y);

    private async Task<(float X, float Y)> MiddleAsync(string id)
    {
        var box = (await Box(id).BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }
}
