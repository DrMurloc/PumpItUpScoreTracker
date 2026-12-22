using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class PumbilityCalculatorTests : IAsyncLifetime
{
    private const string WhatTheSwitchLeavesAlone = """
        () => [
            ...[...document.querySelectorAll('.pc-page section')].filter(s => !s.querySelector('.pc-vt')).map(s => s.textContent),
            ...[...document.querySelectorAll('td.pc-v')].map(c => [c.title, c.dataset.v, c.className.match(/pc-ramp-\d/)[0]].join())
        ].join('\n')
        """;

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;

    public PumbilityCalculatorTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();
        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
        await _page.GotoAsync("/PumbilityCalculator/phoenix-2");
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-010")]
    public async Task AClickedValueFindsWhatEqualsItAndClearTakesItBack()
    {
        await ShowDoublesAsync();
        await Cell("Double", 20, "S").ClickAsync();

        await ExpectMarksAsync(1, 11, 8 * 16);
        await ExpectCaptionAsync("Double", "D20 S = 333.50 ≈ the closest value on each other level: " +
                                           "AA+ on D22 334 · AAA on D21 331 · SS+ on D19 333 · SSS+ on D18 330 Clear");

        await Caption("Double").GetByRole(AriaRole.Button).ClickAsync();

        await ExpectMarksAsync(0, 0, 0);
        await ExpectCaptionAsync("Double", "Nothing selected — click a value.");
    }

    [Fact]
    [Trait("Verifies", "PMBCALC-021")]
    public async Task FiftyChartsReadsBothTablesFiftyTimesOverAndAClickNamesTheTitles()
    {
        var leftAlone = await _page.EvaluateAsync<string>(WhatTheSwitchLeavesAlone);
        await Cell("Single", 20, "SS").ClickAsync();
        await ExpectCaptionAsync("Single", "S20 SS = 345.45 ≈ the closest value on each other level: " +
                                           "A on S25 346 · A+ on S24 346 · AAA on S22 345 · AAA+ on S21 343 · SSS+ on S19 345 Clear");

        await Charts("Single", "50 charts").PressAsync("Enter");

        await ExpectPressedAsync("Single", "50 charts", "1 chart");
        await Expect(Cell("Single", 20, "SS")).ToHaveTextAsync("17,273");
        await Expect(Cell("Single", 20, "SS")).ToHaveClassAsync(new Regex(@"\bpc-pick\b"));
        await ExpectCaptionAsync("Single",
            "S20 SS × 50 = 17,272.50 reaches [S] ADVANCED LV.10 · [P.B] DIAMOND ≈ the closest value on each other level: " +
            "A on S25 17,280 · A+ on S24 17,290 · AAA on S22 17,273 · AAA+ on S21 17,160 · SSS+ on S19 17,250 Clear");

        await ShowDoublesAsync();
        await ExpectPressedAsync("Double", "50 charts", "1 chart");
        await Cell("Double", 20, "S").ClickAsync();
        await Expect(Cell("Double", 20, "S")).ToHaveTextAsync("16,675");
        await ExpectCaptionAsync("Double",
            "D20 S × 50 = 16,675.00 reaches [D] ADVANCED LV.6 · [P.B] PLATINUM ≈ the closest value on each other level: " +
            "AA+ on D22 16,680 · AAA on D21 16,568 · SS+ on D19 16,650 · SSS+ on D18 16,500 Clear");
        Assert.Equal(leftAlone, await _page.EvaluateAsync<string>(WhatTheSwitchLeavesAlone));

        await Charts("Double", "1 chart").ClickAsync();
        await ExpectPressedAsync("Double", "1 chart", "50 charts");
        await Expect(Cell("Double", 20, "S")).ToHaveTextAsync("334");
        await Expect(Caption("Double")).ToContainTextAsync("D20 S = 333.50");

        await Charts("Double", "50 charts").ClickAsync();
        await _page.ReloadAsync();
        await ExpectPressedAsync("Single", "1 chart", "50 charts");
        await Expect(Cell("Single", 20, "SS")).ToHaveTextAsync("345");
    }

    private Task ShowDoublesAsync()
    {
        return _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Doubles", Exact = true }).ClickAsync();
    }

    private ILocator Cell(string type, int level, string grade)
    {
        return _page.Locator($"[data-pc-type='{type}'] td.pc-v[data-l='{level}'][data-g='{grade}']");
    }

    private ILocator Caption(string type)
    {
        return _page.Locator($"[data-pc-type='{type}'] [data-pc-contour-cap]");
    }

    private ILocator Charts(string type, string name)
    {
        return _page.Locator($"[data-pc-type='{type}']")
            .GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = name, Exact = true });
    }

    private async Task ExpectPressedAsync(string type, string on, string off)
    {
        await Expect(Charts(type, on)).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Charts(type, off)).ToHaveAttributeAsync("aria-pressed", "false");
    }

    private async Task ExpectMarksAsync(int picked, int equal, int dimmed)
    {
        await Expect(_page.Locator("td.pc-pick")).ToHaveCountAsync(picked);
        await Expect(_page.Locator("td.pc-hit")).ToHaveCountAsync(equal);
        await Expect(_page.Locator("td.pc-far")).ToHaveCountAsync(dimmed);
    }

    private Task ExpectCaptionAsync(string type, string text)
    {
        return Expect(Caption(type)).ToHaveTextAsync(text, new LocatorAssertionsToHaveTextOptions { UseInnerText = true });
    }
}
