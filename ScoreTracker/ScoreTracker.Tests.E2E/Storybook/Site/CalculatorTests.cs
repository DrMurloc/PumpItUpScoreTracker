using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class CalculatorTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string OneChart = "1 chart";
    private const string FiftyCharts = "50 charts";

    private static readonly TimeSpan AMoment = TimeSpan.FromSeconds(1);

    private ILocator Cell(string type, int level, string grade) => Page.Locator($"[data-pc-type='{type}'] td.pc-v[data-l='{level}'][data-g='{grade}']");

    private ILocator Caption(string type) => Page.Locator($"[data-pc-type='{type}'] [data-pc-contour-cap]");

    private ILocator Charts(string type, string name) => Page.Locator($"[data-pc-type='{type}']").GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private Task ExpectCaptionAsync(string type, string words) => Expect(Caption(type)).ToHaveTextAsync(words, new LocatorAssertionsToHaveTextOptions { UseInnerText = true });

    private async Task ExpectMarksAsync(int picked, int equal, int dimmed)
    {
        await Expect(Page.Locator("td.pc-pick")).ToHaveCountAsync(picked);
        await Expect(Page.Locator("td.pc-hit")).ToHaveCountAsync(equal);
        await Expect(Page.Locator("td.pc-far")).ToHaveCountAsync(dimmed);
    }

    private async Task ExpectPressedAsync(string type, string on, string off)
    {
        await Expect(Charts(type, on)).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Charts(type, off)).ToHaveAttributeAsync("aria-pressed", "false");
    }

    [Theory]
    [Trait("Verifies", "PMBCALC-010")]
    [InlineData(Engine.Chrome)]
    public async Task APressedValueFindsWhatEqualsItAndClearTakesItBack(Engine engine)
    {
        await OpenAsync("Calculator", engine);
        await Button("Doubles").ClickAsync();
        await Expect(Cell("Single", 20, "S")).ToBeHiddenAsync();

        await Cell("Double", 20, "S").ClickAsync();
        await ExpectMarksAsync(1, 7, 8 * 16);
        await ExpectCaptionAsync("Double", "D20 S = 333.50 ≈ the closest value on each other level: AA+ on D22 334 · AAA on D21 331 · SS+ on D19 333 · SSS+ on D18 330 Clear");

        await Caption("Double").GetByRole(AriaRole.Button).ClickAsync();
        await ExpectMarksAsync(0, 0, 0);
        await ExpectCaptionAsync("Double", "Nothing selected — click a value.");
    }

    [Theory]
    [Trait("Verifies", "PMBCALC-021")]
    [InlineData(Engine.Chrome)]
    public async Task FiftyChartsReadsBothTablesFiftyTimesOverAndAPressNamesTheTitles(Engine engine)
    {
        await OpenAsync("Calculator", engine);
        await Cell("Single", 20, "SS").ClickAsync();
        await ExpectCaptionAsync("Single", "S20 SS = 345.45 ≈ the closest value on each other level: A on S25 346 · A+ on S24 346 · AAA on S22 345 · AAA+ on S21 343 · SSS+ on S19 345 Clear");

        await Charts("Single", FiftyCharts).PressAsync("Enter");
        await ExpectPressedAsync("Single", FiftyCharts, OneChart);
        await Expect(Cell("Single", 20, "SS")).ToHaveTextAsync("17,273");
        await Expect(Cell("Single", 20, "SS")).ToHaveClassAsync(new Regex(@"\bpc-pick\b", RegexOptions.None, AMoment));
        await ExpectCaptionAsync("Single", "S20 SS × 50 = 17,272.50 reaches [S] ADVANCED LV.10 · [P.B] DIAMOND ≈ the closest value on each other level: A on S25 17,280 · A+ on S24 17,290 · AAA on S22 17,273 · AAA+ on S21 17,160 · SSS+ on S19 17,250 Clear");

        await Button("Doubles").ClickAsync();
        await ExpectPressedAsync("Double", FiftyCharts, OneChart);
        await Expect(Cell("Double", 20, "S")).ToHaveTextAsync("16,675");
        await Charts("Double", OneChart).ClickAsync();
        await ExpectPressedAsync("Double", OneChart, FiftyCharts);
        await Expect(Cell("Double", 20, "S")).ToHaveTextAsync("334");
        await Expect(Cell("Double", 20, "S")).ToHaveAttributeAsync("title", "D20 S = 333.50");
    }
}
