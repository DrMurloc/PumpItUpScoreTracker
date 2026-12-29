using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class OpenWeekInGroupsTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>, IAsyncLifetime
{
    private const string Week = "/OpenWeek";

    private const string WhatTheGroupSees = """
        () => [...document.querySelectorAll('.wk-page :is([data-whose], [data-looks], .lies), .wk-who a, #wk-all h2')].filter(part => !part.closest('[data-older][hidden]')).map(part => part.closest('[hidden]:not([data-pane])') ? 'hidden' : [
            ...['class', 'data-is', 'data-you', 'data-mark', 'data-land', 'data-tip', 'data-key', 'data-pos', 'aria-current'].map(name => part.getAttribute(name)),
            part.matches('.piu-activity, .piu-activity > i, .piu-board') ? part.getAttribute('style') : '', part.matches('h2, .piu-eyebrow, .piu-hide, .place, .wk-told, .piu-news, .piu-count, .piu-empty') ? [part, ...part.querySelectorAll('time')].map(each => each.textContent).reduce((words, time) => words.replace(time, '')).trim() : ''].join(' '))
        """;

    private readonly List<string> _broken = [];
    private readonly List<string> _asked = [];
    private IPage _page = null!;

    private ILocator Now => _page.Locator(".wk-boards .lies[data-pos=now]");

    private ILocator Rows => Now.Locator(".row:visible");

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
    [Trait("Verifies", "WEEKPAGE-012")]
    [InlineData(Engine.Chrome, 390)]
    [InlineData(Engine.Safari, 390)]
    [InlineData(Engine.Chrome, 1280)]
    [InlineData(Engine.Safari, 1280)]
    public async Task APressShowsTheGroupAtOnceAlsoWithTheConnectionDown(Engine engine, int width)
    {
        await OpenAsync(engine, width, 844);
        await Expect(Rows).ToHaveCountAsync(17);
        await _page.Context.SetOfflineAsync(true);

        await Chip("Rivals").ClickAsync();

        await Expect(Rows).ToHaveCountAsync(2);
        await Expect(Rows.First).ToContainTextAsync("TWISTR");
        await Expect(Rows.First.GetByText("#2 overall").Locator("visible=true")).ToHaveCountAsync(1);
        await Expect(Rows.Last.Locator(".place:visible")).ToHaveTextAsync("2");
        await Expect(Now.Locator(".titles > .piu-eyebrow:visible")).ToHaveTextAsync("2 of 17 players");
        await Expect(Chip("Rivals")).ToHaveAttributeAsync("aria-current", "true");
        await ExpectAddressAsync("?knows=&chart=s21&who=rivals");

        await Chip("Everyone").ClickAsync();
        await Expect(Rows).ToHaveCountAsync(17);
        await Expect(_page.Locator(".wk-who [aria-current]")).ToHaveTextAsync("Everyone");
        await ExpectAddressAsync("?knows=&chart=s21");
        Assert.Empty(_asked);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachGroupLooksTheSamePressedAsWhenItsAddressIsOpened(Engine engine)
    {
        await OpenAsync(engine, 1280, 800);
        var pressed = new List<(string Address, string[] Sees)>();
        foreach (var at in new[] { 1, 6, 8, 2, 9, 0 })
        {
            await _page.Locator(".wk-who a").Nth(at).ClickAsync();
            pressed.Add((new Uri(_page.Url).PathAndQuery, await _page.EvaluateAsync<string[]>(WhatTheGroupSees)));
        }

        foreach (var (address, sees) in pressed)
        {
            await _page.GotoAsync(address);
            Assert.Equal(await _page.EvaluateAsync<string[]>(WhatTheGroupSees), sees);
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheOpenChartStaysWhileTheGroupIsOnItAndElseTheGroupsNewestBoardOpens(Engine engine)
    {
        await OpenAsync(engine, 1280, 800, "&chart=d18");

        await Chip("Rivals").ClickAsync();
        await ExpectOpenAsync("d18");
        await Chip("Everyone").ClickAsync();
        await _page.Locator(".wk-side [data-key=s17]").ClickAsync();
        await ExpectOpenAsync("s17");
        await Chip("Sixth Crew").ClickAsync();

        await ExpectOpenAsync("s21");
        await ExpectAddressAsync("?knows=&chart=s21&community=Sixth+Crew");
        await Chip("Everyone").ClickAsync();
        await ExpectOpenAsync("s21");
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AChartNobodyFromTheGroupIsOnStillOpensAndShowEveryoneKeepsItOpen(Engine engine)
    {
        await OpenAsync(engine, 1280, 800, "&who=rivals&chart=s21");
        await _page.Locator(".wk-side [data-key=s22]").ClickAsync();
        await ExpectOpenAsync("s22");

        await Expect(Now.Locator(".piu-openplace:visible")).ToContainTextAsync("Rivals: nobody yet");
        await Expect(Now.Locator(".piu-openplace:visible")).ToContainTextAsync("Everyone: 6 players");
        await Expect(Rows).ToHaveCountAsync(0);
        await Now.GetByText("Show everyone").Locator("visible=true").ClickAsync();

        await ExpectOpenAsync("s22");
        await Expect(Rows).ToHaveCountAsync(7);
        await Expect(Chip("Everyone")).ToBeFocusedAsync();
        await ExpectAddressAsync("?knows=&chart=s22");
        Assert.Empty(_asked);
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheAddressSaysTheGroupAReloadKeepsItAndOneBackLeavesThePageAlsoAfterAPickOverAnOldStep(Engine engine)
    {
        await OpenAsync(engine, 390, 844, "&connects");
        await _page.Locator(".wk-pull").ClickAsync();
        await _page.WaitForFunctionAsync("() => history.state?.piuDialog !== undefined && document.querySelector('#wk-all:modal')?.contains(document.activeElement)");
        await _page.Keyboard.PressAsync("Escape");
        await Expect(_page.Locator("#wk-all:modal")).ToHaveCountAsync(0);

        await Chip("Example Crew").ClickAsync();
        await ExpectAddressAsync("?knows=&connects=&chart=s21&community=Example+Crew");
        await _page.ReloadAsync();
        await Expect(Chip("Example Crew")).ToHaveAttributeAsync("aria-current", "true");
        await Chip("Rivals").ClickAsync();
        await ExpectAddressAsync("?knows=&connects=&chart=s21&who=rivals");

        await _page.EvaluateAsync("history.back()");
        await Expect(_page).ToHaveURLAsync(new Regex("/Panel$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AGroupTheReaderIsNotInOpensEveryoneTheAddressSaysSoAndAnotherWeekKeepsThePick(Engine engine)
    {
        await OpenAsync(engine, 1280, 800, "&community=Seventh Crew");
        await Expect(_page.Locator(".wk-who [aria-current]")).ToHaveTextAsync("Everyone");
        await ExpectAddressAsync("?knows=&chart=s21");

        await Chip("Example Crew").ClickAsync();
        await _page.GetByLabel("Week of").SelectOptionAsync("23 Nov");

        await Expect(_page).ToHaveURLAsync(new Regex("/WeeklyCharts\\?week=2026-11-30&community=Example\\+Crew$", RegexOptions.None, TimeSpan.FromSeconds(1)));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TenChipsPullSidewaysOnAPhoneWrapOnADeskAndNeverMakeThePageWider(Engine engine)
    {
        await OpenAsync(engine, 360, 740);
        await Expect(_page.Locator(".wk-who a")).ToHaveCountAsync(10);

        foreach (var width in new[] { 360, 390, 599, 600, 750, 959, 960, 1280 })
        {
            await _page.SetViewportSizeAsync(width, 740);
            var looks = await _page.EvaluateAsync<string>("""
                () => {
                    const row = document.querySelector('.wk-who .piu-chips'), chips = [...row.children].map(chip => chip.getBoundingClientRect()), board = document.querySelector('.wk-boards [data-pos=now] .piu-openboard').getBoundingClientRect();
                    const isOneLine = chips.every(chip => Math.abs(chip.top - chips[0].top) < 1), isPulled = row.scrollWidth > row.clientWidth + 1;
                    return [isOneLine && isPulled ? 'pulled' : !isPulled ? 'all in view' : 'cut', document.documentElement.scrollWidth > innerWidth ? 'the page is wider' : '', chips.some(chip => chip.bottom > board.top) ? 'over the board' : ''].filter(Boolean).join(', ');
                }
                """);
            Assert.Equal((width, width < 960 ? "pulled" : "all in view"), (width, looks));
        }

        await _page.SetViewportSizeAsync(750, 740);
        Assert.Equal(0, await _page.EvaluateAsync<int>("(side => side.scrollHeight > side.clientHeight + 1 ? 1 : 0)(document.querySelector('.wk-side'))"));
    }

    private async Task OpenAsync(Engine engine, int width, int height, string query = "")
    {
        _page = await storybook.BlankAsync(engine, new BrowserNewPageOptions { ViewportSize = new ViewportSize { Width = width, Height = height }, HasTouch = width < 960 }, _ => { });
        _page.PageError += (_, error) => _broken.Add(error);
        await _page.GotoAsync("/Panel");
        await _page.GotoAsync($"{Week}?knows{query}");
        _page.Request += (_, request) =>
        {
            if (request.Url.StartsWith("http://127.0.0.1", StringComparison.Ordinal) && !request.Url.Contains("/_blazor", StringComparison.Ordinal) && !request.Url.Contains("/fonts/", StringComparison.Ordinal)) _asked.Add(request.Url);
        };
    }

    private ILocator Chip(string name) => _page.Locator(".wk-who").GetByRole(AriaRole.Link, new LocatorGetByRoleOptions { Name = name, Exact = true });

    private Task ExpectOpenAsync(string chart) => Expect(Now).ToHaveAttributeAsync("data-key", chart);

    private Task ExpectAddressAsync(string query) => Expect(_page).ToHaveURLAsync(new Regex($"{Regex.Escape(Week + query)}$", RegexOptions.None, TimeSpan.FromSeconds(1)));
}
