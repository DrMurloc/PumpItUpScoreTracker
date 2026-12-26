using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DateTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const float SlowerThanItTells = 450;

    private ILocator Day => Page.Locator("#day input");

    private ILocator Error => Page.Locator("#day > .error");

    private ILocator Heard => Box("page-day");

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task ADayTypedSlowlyIsToldOnceItsYearIsWholeAndNotForEveryDigit()
    {
        await OpenOnASlowLineAsync();
        await Day.FocusAsync();
        await Page.Keyboard.TypeAsync("10212026", new KeyboardTypeOptions { Delay = SlowerThanItTells });

        await Expect(Heard).ToHaveTextAsync("[2026-10-21], told 1");
        await Expect(Day).ToHaveValueAsync("2026-10-21");
        await Expect(Page.Locator("#day > .help")).ToHaveTextAsync("Wednesday, 21 Oct 2026");
        await TicksAsync(2);
        await Expect(Heard).ToHaveTextAsync("[2026-10-21], told 1");
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task HalfADayStaysThroughEveryRedrawIsNeverToldAndLeavingSaysWhatIsMissing()
    {
        await OpenOnASlowLineAsync();
        await Day.FocusAsync();
        await Page.Keyboard.TypeAsync("1021");
        await TicksAsync(3);
        await Expect(Error).ToHaveCountAsync(0);
        Assert.True(await Day.EvaluateAsync<bool>("box => box.validity.badInput"));

        await Box("own").ClickAsync();
        await Expect(Error).ToHaveTextAsync("Type the whole day, or clear the box.");
        await Expect(Heard).ToHaveTextAsync("[], told 0");
        await TicksAsync(2);
        Assert.True(await Day.EvaluateAsync<bool>("box => box.validity.badInput"));

        await Page.Locator("#day [data-clear]").ClickAsync();
        await Expect(Error).ToHaveCountAsync(0);
        Assert.False(await Day.EvaluateAsync<bool>("box => box.validity.badInput"));
        await Page.Keyboard.TypeAsync("10212026");
        await Expect(Heard).ToHaveTextAsync("[2026-10-21], told 1");
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task ADayPastItsLimitStaysSaysSoOnLeavingAndTheXEmptiesIt()
    {
        await OpenOnASlowLineAsync();
        await Day.ClickAsync();
        await Day.FillAsync("2027-01-01");
        await Expect(Heard).ToHaveTextAsync("[2027-01-01], told 1");
        await Expect(Error).ToHaveCountAsync(0);
        await Box("own").ClickAsync();
        await Expect(Error).ToHaveTextAsync("Pick 31 Dec 2026 or earlier.");
        await Expect(Day).ToHaveValueAsync("2027-01-01");

        await Page.Locator("#day [data-clear]").ClickAsync();
        await Expect(Heard).ToHaveTextAsync("[], told 2");
        await Expect(Error).ToHaveCountAsync(0);
        await Expect(Page.Locator("#day [data-clear]")).ToBeHiddenAsync();
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public async Task ADayPickedWithoutTheLineIsToldOnceItIsBack()
    {
        await OpenAsync("LiveNumbers", Engine.Chrome);
        await LoseTheLineAsync();
        await Day.FillAsync("2026-10-28");
        await Box("own").ClickAsync();
        await BringTheLineBackAsync();

        await Expect(Heard).ToHaveTextAsync("[2026-10-28], told 1");
        await TicksAsync(2);
        await Expect(Day).ToHaveValueAsync("2026-10-28");
    }

    private async Task OpenOnASlowLineAsync()
    {
        await OpenAsync("LiveNumbers", Engine.Chrome);
        Line.EachWay = TimeSpan.FromMilliseconds(150);
    }

    private async Task TicksAsync(int many)
    {
        var from = int.Parse(await Box("ticks").InnerTextAsync());
        await Page.WaitForFunctionAsync("until => +document.getElementById('ticks').textContent >= until", from + many, new PageWaitForFunctionOptions { PollingInterval = 50 });
    }
}
