using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class TheMonthTests(StorybookFixture storybook) : WeekTest(storybook)
{
    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-018")]
    [Trait("Verifies", "WEEKPAGE-020")]
    public async Task TheTabsAndEachKeyOpenABoardWithoutTheServerTheAddressSaysItAReloadKeepsItAndOneBackLeavesThePage()
    {
        await OpenAsync(Engine.Chrome, 390);
        await Page.Context.SetOfflineAsync(true);

        await LatestTab.ClickAsync();
        await Expect(Latest).ToBeVisibleAsync();
        await Expect(Now).ToBeHiddenAsync();
        await Expect(Page.Locator(".wk-line [aria-current]")).ToContainTextAsync("Latest");
        await ExpectAddressAsync("?knows=&chart=s21&tab=latest");

        await MonthTab.ClickAsync();
        await ExpectBoardAsync("Combined", "?knows=&chart=s21&tab=month");
        await Expect(Page.Locator(".wk-bar .piu-monthdeck")).ToBeVisibleAsync();
        await Expect(Page.Locator(".piu-monthdeck:visible, .piu-deck:visible, .wk-boards:visible, .wk-latest:visible")).ToHaveCountAsync(1);
        await Page.Locator(".piu-monthdeck:visible [data-key=Double]").ClickAsync();
        await ExpectBoardAsync("Doubles", "?knows=&chart=s21&tab=month&type=Double");
        await Page.EvaluateAsync("document.activeElement.blur()");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await ExpectBoardAsync("Singles", "?knows=&chart=s21&tab=month&type=Single");
        Assert.Empty(Asked);

        await Page.Context.SetOfflineAsync(false);
        await Page.ReloadAsync();
        await ExpectBoardAsync("Singles", "?knows=&chart=s21&tab=month&type=Single");
        await WeekTab.ClickAsync();
        await ExpectOpenAsync("s21");
        await ExpectAddressAsync("?knows=&chart=s21");
        await BackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-020")]
    public async Task AFlickTurnsTheBoardsAndAFingerThatScrollsTurnsNothing()
    {
        await OpenAsync(Engine.Chrome, 390, "?knows&tab=month");
        var hand = await Page.Context.NewCDPSessionAsync(Page);

        foreach (var (fromX, toX, fromY, toY, opens) in new[] { (300, 120, 420, 424, "Singles"), (300, 260, 420, 420, "Singles"), (200, 140, 500, 380, "Singles"), (300, 120, 420, 424, "Doubles"), (100, 280, 420, 424, "Singles"), (100, 280, 420, 424, "Combined"), (100, 280, 420, 424, "Combined") })
        {
            await Page.EvaluateAsync("scrollTo(0, 0)");
            await TouchAsync("touchStart", fromX, fromY);
            for (var step = 1; step <= 6; step++) await TouchAsync("touchMove", fromX + (toX - fromX) * step / 6, fromY + (toY - fromY) * step / 6);
            await TouchAsync("touchEnd");
            await Expect(Month.Locator("h2")).ToHaveTextAsync(opens);
        }

        await ExpectAddressAsync("?knows=&chart=s21&tab=month");

        Task TouchAsync(string type, int? x = null, int? y = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object> { ["type"] = type, ["touchPoints"] = x == null ? Array.Empty<object>() : new object[] { new { x, y } } });
    }

    private async Task ExpectBoardAsync(string name, string address)
    {
        await Expect(Month.Locator("h2")).ToHaveTextAsync(name);
        await ExpectAddressAsync(address);
    }
}
