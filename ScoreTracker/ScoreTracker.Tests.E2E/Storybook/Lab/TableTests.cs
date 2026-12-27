using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class TableTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "LIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ColumnsLeaveInTheirOrderAndNoNumberIsEverCut(Engine engine)
    {
        await OpenAsync("Graphs", engine);
        var seen = new List<string>();

        for (var width = 620; width >= 240; width -= 10)
        {
            await Page.EvaluateAsync("width => document.querySelector('#narrow').style.width = `${width}px`", width);
            await FramesAsync(2);
            var heads = await Page.EvaluateAsync<string>("() => [...document.querySelectorAll('#narrow thead th')].filter(head => head.checkVisibility()).map(head => head.textContent).join(' ')");
            if (seen.LastOrDefault() != heads) seen.Add(heads);
            Assert.Empty(await Page.EvaluateAsync<string[]>("""
                width => [...document.querySelectorAll('#narrow :is(th, td).n')].filter(cell => cell.checkVisibility()).filter(cell => {
                  const words = document.createRange(); words.selectNodeContents(cell); const text = words.getBoundingClientRect(), box = cell.getBoundingClientRect(); return text.left < box.left - .5 || text.right > box.right + .5 || (cell.matches('td') && text.height > 30);
                }).map(cell => `${cell.textContent} at ${width}`)
                """, width));
        }

        Assert.Equal(["Chart Score PUMBILITY Length Played Artist", "Chart Score PUMBILITY Length Played", "Chart Score PUMBILITY Played", "Chart Score PUMBILITY"], seen);
    }

    [Theory]
    [Trait("Verifies", "LIB-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressOnAHeadSortsStartsFromTheTopAndARowWithoutAValueIsLastBothWays(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);
        var (first, last) = (Page.Locator("#own tbody tr").First, Page.Locator("#own tbody tr").Last);
        var pane = Page.Locator("#own .scroll");
        await pane.EvaluateAsync("pane => { pane.scrollTop = 400; }");

        await Head("Score").ClickAsync();
        await Expect(first).ToContainTextAsync("940,000");
        Assert.Equal(0, await pane.EvaluateAsync<double>("pane => pane.scrollTop"));
        await Head("Score").ClickAsync();
        await Expect(first).ToContainTextAsync("901,000");

        await Head("Length").ClickAsync();
        await Expect(first).ToContainTextAsync("9:07");
        await Expect(last).ToContainTextAsync("–");
        await Head("Length").ClickAsync();
        await Expect(first).ToContainTextAsync("1:07");
        await Expect(last).ToContainTextAsync("–");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARowIsPressedAnywhereOnIt(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);

        await Page.Locator("#own tbody tr").First.Locator("td").Nth(1).ClickAsync();

        await Expect(Page).ToHaveURLAsync($"{Line.Address}Lab/Rows");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressedNumberLightsUpTheClosestAndFollowsTheNumbersWhenTheyChange(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);
        var says = Page.Locator("#worth .equal > :visible");
        var number = Page.Locator("#worth tbody td > button");
        await Expect(says).ToHaveTextAsync(["Press a number, and the closest ones light up."]);

        await number.Nth(3).ClickAsync();
        await Expect(number.Nth(3)).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(says).ToHaveTextAsync(["S22SSS+176.40", "≈ the closest one", "S23SS174", "Clear"]);
        await Expect(Page.Locator("#worth [data-same]")).ToHaveTextAsync("174");

        await PressAsync("more");
        await Expect(says).ToHaveTextAsync(["S22SSS+186.40", "≈ the closest one", "S23SS184", "Clear"]);

        await number.Nth(3).FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(number.Nth(4)).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowUp");
        await Expect(number.Nth(1)).ToBeFocusedAsync();

        await says.Last.ClickAsync();
        await Expect(says).ToHaveTextAsync(["Press a number, and the closest ones light up."]);
        await Expect(number.Nth(3)).ToBeFocusedAsync();
        await Expect(Page.Locator("#worth [aria-pressed=true]")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task UnderZeroTheClosestNumberIsTheClosestToo(Engine engine)
    {
        await OpenAsync("Graphs", engine);

        await Page.Locator("#lost tbody td > button").First.ClickAsync();

        await Expect(Page.Locator("#lost [data-same]")).ToHaveTextAsync("-99");
    }

    private ILocator Head(string words) => Page.Locator("#own thead .sort", new PageLocatorOptions { HasText = words });
}
