using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class OpenWeekTests(StorybookFixture storybook) : WeekTest(storybook)
{
    private ILocator All => Page.Locator("#wk-all:modal");

    private ILocator Unseen => Page.Locator("#wk-unseen:modal");

    [Theory]
    [Trait("Verifies", "WEEKPAGE-003")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheAddressSaysWhatIsOpenAReloadKeepsItAndOneBackLeavesThePage(Engine engine)
    {
        await OpenAsync(engine, 1280, "?knows&mix=phoenix-2");
        await ExpectAddressAsync("?knows=&mix=phoenix-2&chart=s21");

        await Page.Locator(".wk-side [data-key=d21]").ClickAsync();
        await ExpectAddressAsync("?knows=&mix=phoenix-2&chart=d21");
        await ExpectOpenAsync("d21");
        foreach (var (walk, opens) in new[] { ("Next chart", "d20"), ("Next chart", "s16"), ("Previous chart", "d20") })
        {
            await Now.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = walk }).ClickAsync();
            await ExpectAddressAsync($"?knows=&mix=phoenix-2&chart={opens}");
            await ExpectOpenAsync(opens);
        }

        await LatestTab.ClickAsync();
        await Chip("Rivals").ClickAsync();
        await ExpectAddressAsync("?knows=&mix=phoenix-2&chart=s21&tab=latest&who=rivals");
        await Expect(Latest).ToBeVisibleAsync();
        await MonthTab.ClickAsync();
        await Chip("Everyone").ClickAsync();
        await Expect(Month.Locator("h2")).ToHaveTextAsync("Combined");
        Assert.Empty(Asked);

        await Page.ReloadAsync();
        await Expect(Month.Locator("h2")).ToHaveTextAsync("Combined");
        await WeekTab.ClickAsync();
        await ExpectOpenAsync("s21");
        await ExpectAddressAsync("?knows=&mix=phoenix-2&chart=s21");
        await BackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackClosesTheListOfAllChartsAndTheChartStaysThatWasOpenedInIt(Engine engine)
    {
        await OpenAsync(engine, 390, "?knows&connects");
        await PickFromTheListAsync("s22");
        await ExpectAddressAsync("?knows=&connects=&chart=s22");

        await OpenTheListAsync();
        await All.Locator("[data-key=s22]").PressAsync("ArrowRight");
        await ExpectOpenAsync("s21");
        await BackAsync();
        await Expect(All).ToHaveCountAsync(0);
        await ExpectAddressAsync("?knows=&connects=&chart=s21");
        await ExpectOpenAsync("s21");

        await Chip("Example Crew").ClickAsync();
        await ExpectAddressAsync("?knows=&connects=&chart=s21&community=Example+Crew");
        await Page.ReloadAsync();
        await Expect(Chip("Example Crew")).ToHaveAttributeAsync("aria-current", "true");
        await Chip("Rivals").ClickAsync();
        await ExpectAddressAsync("?knows=&connects=&chart=s21&who=rivals");
        await BackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "NAV-029")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackClosesTheSitesMenuAndOnlyTheNextOneLeavesThePage(Engine engine)
    {
        await OpenAsync(engine, 390, "?knows&connects");
        var (opens, sheet) = (Page.Locator("[data-panel=open]"), Page.Locator("[data-panel=sheet]"));
        await opens.ClickAsync();
        await Expect(sheet).ToBeVisibleAsync();
        await BackAsync();
        await Expect(sheet).ToBeHiddenAsync();
        await opens.ClickAsync();
        await sheet.Locator("[data-panel=back]").ClickAsync();
        await Expect(sheet).ToBeHiddenAsync();
        await Page.Locator(".wk-bar .key[data-key=d21]").ClickAsync();
        await ExpectAddressAsync("?knows=&connects=&chart=d21");

        await opens.ClickAsync();
        await Expect(sheet).ToBeVisibleAsync();
        await BackAsync();
        await Expect(sheet).ToBeHiddenAsync();
        await ExpectAddressAsync("?knows=&connects=&chart=d21");
        await ExpectOpenAsync("d21");
        await BackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Theory]
    [Trait("Verifies", "WEEKLY-012")]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AWeekPickedOpensByItsAddressWithThePickAndBackShowsTheOneThePageIsAbout(Engine engine)
    {
        await OpenAsync(engine, 1280, "?knows&week=2026-12-07&chart=d21");
        var picker = Page.GetByLabel("Week of");
        await Expect(picker).ToHaveValueAsync("30 Nov");
        await Expect(picker.Locator("option")).ToHaveCountAsync(10);
        await Chip("Rivals").ClickAsync();

        await picker.SelectOptionAsync("23 Nov");
        await Expect(Page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?week=2026-11-30&who=rivals$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        await Page.WaitForLoadStateAsync();

        await Page.GoBackAsync();
        await ExpectAddressAsync("?knows=&week=2026-12-07&chart=d21&who=rivals");
        await Expect(picker).ToHaveValueAsync("30 Nov");
        await picker.SelectOptionAsync(new SelectOptionValue { Index = 0 });
        await Expect(Page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?who=rivals$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheReelFollowsTheMenuDownAndUpAndYourRowStaysRightAboveItAndThePageIsNoWiderThanThePhone(Engine engine)
    {
        const string gaps = """
            () => {
                const at = part => document.querySelector(part).getBoundingClientRect(), [bar, you] = ['.wk-bar', '.wk-boards [data-pos=now] [data-mark=you]'].map(at);
                return `${Math.round(innerHeight - bar.bottom)} ${Math.round(bar.top - you.bottom)}`;
            }
            """;
        await OpenAsync(engine, 360, height: 480);
        await Page.WaitForFunctionAsync($"() => ({gaps})() === '54 0'");
        Assert.True(await Page.EvaluateAsync<bool>("() => { const chips = document.querySelector('.wk-who .piu-chips'); return chips.scrollWidth > chips.clientWidth && document.documentElement.scrollWidth <= innerWidth; }"));

        await Page.EvaluateAsync("async () => { for (const y of [10, 20, 30]) { scrollTo(0, y); await new Promise(requestAnimationFrame); await new Promise(requestAnimationFrame); } }");
        await Page.WaitForFunctionAsync($"() => ({gaps})() === '0 0'");

        await Page.EvaluateAsync("scrollTo(0, 0)");
        await Page.WaitForFunctionAsync($"() => ({gaps})() === '54 0'");
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-002")]
    public async Task AFingerThatPullsTheBarUpBringsUpAllChartsAndPressesNothingAndOneThatPullsItSidewaysRollsIt()
    {
        await OpenAsync(Engine.Chrome, 390);
        var hand = await Page.Context.NewCDPSessionAsync(Page);
        await Page.EvaluateAsync("() => { window.pressed = 0; document.addEventListener('click', () => window.pressed++); }");

        await DragAsync(".wk-bar .rail", -140, 0);
        await Page.WaitForFunctionAsync("() => document.querySelector('.wk-boards [data-pos=now]').dataset.key !== 's21'");
        await DragAsync(".wk-bar .piu-activity", 0, -15);
        await Expect(All).ToHaveCountAsync(0);

        foreach (var from in new[] { ".wk-bar .rail", ".wk-bar .piu-activity", ".wk-pull" })
        {
            await DragAsync(from, 0, -70);
            await Expect(All).ToBeVisibleAsync();
            Assert.Equal(0, await Page.EvaluateAsync<int>("window.pressed"));
            await Page.Keyboard.PressAsync("Escape");
            await Expect(All).ToHaveCountAsync(0);
        }

        async Task DragAsync(string what, float x, float y)
        {
            var box = (await Page.Locator(what).BoundingBoxAsync())!;
            var (fromX, fromY) = (box.X + box.Width / 2, box.Y + box.Height / 2);
            await TouchAsync("touchStart", fromX, fromY);
            for (var i = 1; i <= 10; i++) await TouchAsync("touchMove", fromX + x * i / 10, fromY + y * i / 10);
            await TouchAsync("touchEnd");
        }

        Task TouchAsync(string type, float? x = null, float? y = null) => hand.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
        {
            ["type"] = type, ["touchPoints"] = x == null ? Array.Empty<object>() : [new Dictionary<string, object> { ["x"] = x.Value, ["y"] = y!.Value }]
        });
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-001")]
    [Trait("Verifies", "WEEKPAGE-003")]
    public async Task UntilThePageIsConnectedAChartsNameLeadsToItsPageAndThenItAsksForTheDetails()
    {
        await OpenAsync(Engine.Chrome, 390);
        await Page.EvaluateAsync("weeklyCharts.register({ invokeMethodAsync: (...asked) => { window.asked = asked; } })");
        await Now.Locator("h2 > a").ClickAsync();
        Assert.Equal(["OpenChart", (await Now.Locator("[data-chart]").First.GetAttributeAsync("data-chart"))!], await Page.EvaluateAsync<string[]>("window.asked"));
        await ExpectAddressAsync("?knows=&chart=s21");

        await Page.ReloadAsync();
        await Now.Locator("h2 > a").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/Charts/phoenix-2/[^/]+/s21$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-008")]
    [InlineData("#history", "daily", "?chart=daily")]
    [InlineData("?stepless#daily", "s21", "?stepless=&chart=s21")]
    [InlineData("#monthly", "s21", "?chart=s21&tab=month")]
    public async Task TheOldAddressesOpenWhatTheyWereForAndTheAddressSaysSo(string query, string chart, string says)
    {
        await OpenAsync(Engine.Chrome, 390, query);

        await ExpectAddressAsync(says);
        await ExpectOpenAsync(chart);
        await Expect(query == "#monthly" ? Month.Locator("h2") : Now.Locator("h2")).ToBeInViewportAsync();
        await Page.GoBackAsync();
        await ExpectToHaveLeftAsync();
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    [Trait("Verifies", "WEEKPAGE-005")]
    public async Task TheChartsNotYetFeaturedOpenOverTheBoardByTheListAndByTheirAddressAndClosingThemLeavesTheBoards()
    {
        await OpenAsync(Engine.Chrome, 390, "?connects&chart=d20");
        await OpenTheListAsync();
        await All.Locator(".foot button").ClickAsync();
        await Expect(All).ToHaveCountAsync(0);
        await Expect(Unseen.Locator("[data-for] .piu-chartrow").First).ToBeVisibleAsync();
        await Expect(Unseen.Locator(".piu-folderpicker .what > b")).ToHaveTextAsync("D20");
        await ExpectAddressAsync("?connects=&chart=d20&pool=1");
        await BackAsync();
        await Expect(Unseen).ToHaveCountAsync(0);
        await ExpectAddressAsync("?connects=&chart=d20");

        await Page.GotoAsync("/OpenWeek?connects&pool=1&chart=d20");
        await Expect(Unseen).ToBeVisibleAsync();
        await ExpectAddressAsync("?connects=&chart=d20&pool=1");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Unseen).ToHaveCountAsync(0);
        await ExpectAddressAsync("?connects=&chart=d20");
        await ExpectOpenAsync("d20");
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-017")]
    [Trait("Verifies", "WEEKPAGE-010")]
    public async Task TheyOpenBeforeTheFirstDrawTooAndUntilThePageIsConnectedTheirShapesStandThere()
    {
        await OpenAsync(Engine.Chrome, 390, "?undrawn&pool=1");

        await Expect(Unseen.Locator(".piu-loading[data-load=first]")).ToBeVisibleAsync();
        await ExpectAddressAsync("?undrawn=&pool=1");
        await BackAsync();
        await Expect(Unseen).ToHaveCountAsync(0);
        await ExpectAddressAsync("?undrawn=");
    }

    private async Task OpenTheListAsync()
    {
        await Page.Locator(".wk-pull").ClickAsync();
        await Page.WaitForFunctionAsync("() => history.state?.piuDialog !== undefined && document.querySelector('#wk-all:modal')?.contains(document.activeElement)");
    }

    private async Task PickFromTheListAsync(string chart)
    {
        await OpenTheListAsync();
        await All.Locator($"[data-key={chart}]").ClickAsync();
        await Expect(All).ToHaveCountAsync(0);
        await ExpectOpenAsync(chart);
    }
}
