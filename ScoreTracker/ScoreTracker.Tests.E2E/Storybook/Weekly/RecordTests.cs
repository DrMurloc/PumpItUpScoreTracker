using Microsoft.Playwright;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class RecordTests(StorybookFixture storybook) : WeekTest(storybook)
{
    private const string SaysWhatIsLit = """
        window.lit = []; new MutationObserver(seen => { for (const { target } of seen) if (target.dataset.lit !== undefined) lit.push(target); }).observe(document, { subtree: true, attributes: true, attributeFilter: ['data-lit'] });
        """;

    private ILocator Form => Page.Locator("#wk-record:modal");

    private ILocator Said => Page.Locator(".piu-toast");

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARecordedScoreIsOnTheSameBoardWithYourRowLitInItsPlaceSaidOnceAndOneBackLeavesThePage(Engine engine)
    {
        const string board = "?knows=&connects=&chart=d21&who=rivals";
        var chart = SampleWeek.Keys.Single(key => key.Id == "d21");
        var score = SampleWeek.BoardOf(chart).Single(entry => entry.Mark == PlayerMark.You).Score;
        await OpenAsync(engine, 390, board, 740, page => page.AddInitScriptAsync(SaysWhatIsLit));
        await OpenTheFormAsync();
        await Expect(Form.Locator("h2")).ToHaveTextAsync(chart.Chart.Song.Name);
        await Expect(Form.Locator(".piu-tail")).ToHaveTextAsync($"Your score {score:N0}");
        var pictures = new TaskCompletionSource();
        await Page.RouteAsync("**/*.png", async route =>
        {
            await pictures.Task;
            await route.AbortAsync();
        });

        await Page.Keyboard.TypeAsync($"{(int)score}");
        await Page.Keyboard.PressAsync("Enter");

        await Page.WaitForFunctionAsync("() => window.wasThere === undefined && window.lit?.length > 0");
        Assert.Equal("2 in its place", await WhereItIsAsync());
        await Expect(Said).ToHaveTextAsync($"{score:N0} is on the board, #2");
        pictures.SetResult();
        await ThePageIsLoadedAsync();
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        Assert.Equal("2 in its place", await WhereItIsAsync());
        Assert.True(await Page.EvaluateAsync<bool>("lit.at(-1).contains(document.activeElement)"));
        await ExpectAddressAsync(board);
        await Page.UnrouteAsync("**/*.png");

        await Page.ReloadAsync();
        await OpenTheFormAsync();
        await ExpectNothingSaidAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Form).ToHaveCountAsync(0);
        await BackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARecordedScoreThatIsNotOnTheBoardIsNotSaidAndNoRowIsLit(Engine engine)
    {
        var without = SampleWeek.Keys.Single(key => key.Id == "s22");

        await OpenAsync(engine, 390, $"?knows&connects&chart=s22&recorded={without.Chart.Id}.912345", 740, page => page.AddInitScriptAsync(SaysWhatIsLit));

        await ExpectOpenAsync("s22");
        await OpenTheFormAsync();
        await ExpectNothingSaidAsync();
    }

    [Theory]
    [Trait("Verifies", "DAILY-007")]
    [InlineData("s22", "false")]
    [InlineData("daily", "true")]
    public async Task RecordSaysWhichChartAndWhetherItIsTheDailyStep(string board, string isTheDailyStep)
    {
        await OpenAsync(Engine.Chrome, 390, $"?knows&chart={board}");
        await Page.EvaluateAsync("weeklyCharts.records({ invokeMethodAsync: (...asked) => { window.asked = asked.map(String); } })");

        await Now.Locator("[data-record]").ClickAsync();

        Assert.Equal(["Open", (await Now.Locator("[data-chart]").First.GetAttributeAsync("data-chart"))!, isTheDailyStep], await Page.EvaluateAsync<string[]>("window.asked"));
    }

    private async Task ExpectNothingSaidAsync()
    {
        Assert.Equal(0, await Said.CountAsync());
        Assert.Equal(0, await Page.EvaluateAsync<int>("lit.length"));
    }

    private async Task OpenTheFormAsync()
    {
        await Page.WaitForFunctionAsync("() => document.documentElement.hasAttribute('data-record-ready')");
        await Now.Locator("[data-record]").ClickAsync();
        await Expect(Form.Locator(".digits > input")).ToBeFocusedAsync();
        await Page.EvaluateAsync("window.wasThere = true");
    }

    private Task<string> WhereItIsAsync() => Page.EvaluateAsync<string>("""
        () => {
            const row = lit.at(-1), at = part => part.getBoundingClientRect(), before = [...row.parentElement.children].filter(each => each.checkVisibility()).findLast(each => each !== row && each.compareDocumentPosition(row) & Node.DOCUMENT_POSITION_FOLLOWING);
            const { top, bottom } = at(row), isInSight = top >= at(document.querySelector('[data-panel=bar]')).bottom && bottom <= innerHeight && row.contains(document.elementFromPoint(innerWidth - 100, (top + bottom) / 2) ?? document.body);
            return `${[...row.querySelectorAll('.place')].find(each => each.checkVisibility()).innerText.trim()} ${!isInSight ? `from ${top} to ${bottom}` : before && Math.abs(at(before).bottom - top) > 1.5 ? 'held at the edge' : 'in its place'}`;
        }
        """);
}
