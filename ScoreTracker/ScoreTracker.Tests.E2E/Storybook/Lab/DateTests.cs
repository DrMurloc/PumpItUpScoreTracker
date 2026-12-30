using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DateTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int LongerThanItWaits = 1_000;

    private ILocator Day => Page.Locator("#day input");

    private ILocator Error => Page.Locator("#day > .error");

    private ILocator Heard => Box("page-day");

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task ADayTypedSlowlyIsToldOnceItsYearIsWholeAndNotForEveryDigit()
    {
        await OpenAsync("LiveNumbers", Engine.Chrome, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();
        await Day.FocusAsync();
        foreach (var digit in "10212026")
        {
            await Page.Keyboard.TypeAsync($"{digit}");
            await Page.Clock.RunForAsync(LongerThanItWaits);
            await RedrawAsync();
        }

        await Expect(Heard).ToHaveTextAsync("[2026-10-21], told 1");
        await Expect(Day).ToHaveValueAsync("2026-10-21");
        await Expect(Page.Locator("#day > .help")).ToHaveTextAsync("Wednesday, 21 Oct 2026");
        await RedrawAsync();
        await Expect(Heard).ToHaveTextAsync("[2026-10-21], told 1");
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task HalfADayStaysThroughEveryRedrawIsNeverToldAndLeavingSaysWhatIsMissing()
    {
        await OpenOnASlowLineAsync();
        await Day.FocusAsync();
        await Page.Keyboard.TypeAsync("1021");
        await RedrawAsync();
        await Expect(Error).ToHaveCountAsync(0);
        Assert.True(await Day.EvaluateAsync<bool>("box => box.validity.badInput"));

        await Box("own").ClickAsync();
        await Expect(Error).ToHaveTextAsync("Type the whole day, or clear the box.");
        await Expect(Heard).ToHaveTextAsync("[], told 0");
        await RedrawAsync();
        Assert.True(await Day.EvaluateAsync<bool>("box => box.validity.badInput"));

        await Page.Locator("#day [data-clear]").ClickAsync();
        await Expect(Error).ToHaveCountAsync(0);
        Assert.False(await Day.EvaluateAsync<bool>("box => box.validity.badInput"));
        await Page.Keyboard.TypeAsync("10212026");
        await Expect(Heard).ToHaveTextAsync("[2026-10-21], told 1");
    }

    private async Task OpenOnASlowLineAsync()
    {
        await OpenAsync("LiveNumbers", Engine.Chrome);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
    }
}
