using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class BestsFromBeforeTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string You = "PlayerOne";

    private static readonly string[] Groups = ["Everyone", "Rivals", "Example Crew", "Second Crew", "Third Crew", "Fourth Crew", "Fifth Crew", "Sixth Crew", "United States", "People you know"];

    private readonly List<string> _broken = [];
    private IPage _page = null!;

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator Older => Now.Locator(".piu-earlier > ul > li:visible");

    private ILocator TheRest => Now.Locator(".piu-earlier > button:visible");

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _page.CloseAsync();
        Assert.Empty(_broken);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-020")]
    [Trait("Verifies", "WEEKPAGE-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task FourShowOfAGroupAndAPressBringsTheRestOfItWithoutTheServerInItsOrderWithTheFocusOnTheFirstOfThem(Engine engine)
    {
        await OpenAsync(engine, 390, "&chart=s16");
        await _page.Context.SetOfflineAsync(true);
        await Chip("Example Crew").ClickAsync();
        await Expect(Older).ToHaveCountAsync(4);
        await Expect(TheRest).ToContainTextAsync("4 more");
        await Expect(Now.Locator(".piu-earlier > .note:visible")).ToHaveTextAsync("Example Crew, not on this week’s board");

        await TheRest.ClickAsync();

        await Expect(Older).ToHaveCountAsync(8);
        await Expect(TheRest).ToHaveCountAsync(0);
        Assert.Equal([.. OpenWeekPage.NamesFromBefore("Example Crew").Append(You).Order()], (await NamesAsync()).Order());
        Assert.Equal((await NamesAsync())[4], await _page.EvaluateAsync<string>("document.activeElement.closest('li').querySelector('.name').textContent"));
        var scores = await Older.Locator(".piu-score > .n").AllTextContentsAsync();
        Assert.Equal(scores.OrderDescending(), scores);
        Assert.DoesNotContain("UTC", string.Join(' ', await Older.Locator("time").AllInnerTextsAsync()));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-015")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, false)]
    public async Task NobodyFromOutsideTheGroupComesOutWhetherTheRestWasOpenedBeforeThePickOrAfterIt(Engine engine, bool isOpenedFirst)
    {
        await OpenAsync(engine, 390);
        if (isOpenedFirst) await OpenTheRestOnEveryBoardAsync();

        foreach (var group in Groups.Skip(1).Append(Groups[0]))
        {
            await Chip(group).ClickAsync();
            if (!isOpenedFirst) await OpenTheRestOnEveryBoardAsync();

            var boards = await _page.EvaluateAsync<string[][]>("""
                () => [...document.querySelectorAll('.wk-boards .lies .piu-earlier')].filter(older => !older.hidden).map(older => [older.closest('.lies').dataset.key,
                    ...[...older.querySelectorAll(':scope > ul > li')].filter(line => getComputedStyle(line).display !== 'none').map(line => line.querySelector('.name').textContent)])
                """);
            Assert.NotEmpty(boards);
            Assert.All(boards, board => Assert.Empty(board.Skip(1).Except([.. OpenWeekPage.NamesFromBefore(group), You])));
            if (!isOpenedFirst || group == Groups[0]) Assert.All(boards, board => Assert.Equal([.. OpenWeekPage.NamesFromBefore(group).Order()], board.Skip(1).Where(name => name != You).Order()));
            if (!isOpenedFirst) await _page.ReloadAsync();
        }
    }

    private async Task OpenAsync(Engine engine, int width, string query = "")
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = 844 }, HasTouch = true }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.GotoAsync($"/OpenWeek?knows{query}");
    }

    private Task OpenTheRestOnEveryBoardAsync() => _page.EvaluateAsync("() => { for (const by of document.querySelectorAll('.wk-boards .piu-earlier:not([hidden]) > button:not([hidden])')) by.click(); }");

    private async Task<string[]> NamesAsync() => [.. await Older.Locator(".name").AllTextContentsAsync()];

    private ILocator Chip(string name) => _page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = name, Exact = true });
}
