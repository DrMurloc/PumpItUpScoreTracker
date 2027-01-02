using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class AllMixesTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string TheConnection = "**/_blazor/negotiate**";
    private const int Steps = 6;
    private const float LongerThanAnAnswerTakes = 1_500;

    private readonly TaskCompletionSource _connects = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private ILocator Live => Page.Locator("[data-cl-live]");

    private ILocator Which(string words) => Live.Locator(".mx-which button:visible").Filter(new LocatorFilterOptions { HasText = words });

    private ILocator Quick(string words) => Live.Locator(".piu-quick").Filter(new LocatorFilterOptions { HasText = words });

    private async Task OpenListAsync(Engine engine, string query, bool phone)
    {
        await OpenAsync($"ChartList{query}", engine, phone, FromAnotherPageAsync);
        await UntilItIsLiveAsync();
    }

    private async Task UntilItIsLiveAsync()
    {
        await Expect(Page.Locator("[data-cl-first]")).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => history.state?.chartList");
    }

    private Task AddressIsAsync(string query) => Page.WaitForFunctionAsync(
        "query => decodeURIComponent(location.search.replaceAll('+', ' ')) === query && !document.querySelector('[data-cl-live][aria-busy]')", query, new PageWaitForFunctionOptions { Timeout = 20_000 });

    private Task ListsAsManyAsTheBarSaysOfAsync(string mix) => Page.WaitForFunctionAsync(
        "mix => document.querySelector('[data-cl-live]:not([aria-busy]) .piu-searchline .count > b')?.textContent === document.querySelector(`[data-cl-live] .stop[data-stop=${mix}] > .n`).textContent", mix, new PageWaitForFunctionOptions { Timeout = 20_000 });

    private Task<int> StepsAsync() => Page.EvaluateAsync<int>("history.length");

    private async Task<(float X, float Y)> AtAsync(string mix)
    {
        var (stop, strip) = ((await Page.Locator($".piu-mixbar .stop[data-stop={mix}]").First.BoundingBoxAsync())!, (await Page.Locator(".piu-mixbar .strip").First.BoundingBoxAsync())!);
        return (stop.X + stop.Width / 2, strip.Y + strip.Height / 2);
    }

    private async Task DownToSlideAtOnceAsync(Hand hand, float x, float y)
    {
        await Page.EvaluateAsync("""
            () => {
              const { get } = Object.getOwnPropertyDescriptor(Event.prototype, 'timeStamp'), tellTheTime = at => Object.defineProperty(Event.prototype, 'timeStamp', { get: at });
              addEventListener('pointerdown', e => { const at = e.timeStamp; tellTheTime(() => at); }, { capture: true, once: true });
              for (const end of ['pointerup', 'pointercancel']) addEventListener(end, () => tellTheTime(get), { capture: true, once: true });
            }
            """);
        await hand.DownAsync(x, y);
    }

    private async Task SlideAsync(Hand hand, string from, string to)
    {
        var (x, y) = await AtAsync(from);
        var (toX, toY) = await AtAsync(to);
        for (var step = 1; step <= Steps; step++) await hand.MoveAsync(x + (toX - x) * step / Steps, y + (toY - y) * step / Steps);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    [InlineData(Engine.Safari, false)]
    public async Task TheListFollowsTheThumbAndBackUndoesTheWholeSlideAtOnce(Engine engine, bool phone)
    {
        await OpenListAsync(engine, "?Mixes=All", phone);
        await Page.EvaluateAsync("scrollTo(0, 120)");
        var (steps, all) = (await StepsAsync(), await Live.Locator(".piu-searchline .count > b").First.InnerTextAsync());
        await using var hand = await Hand.OfAsync(Page, engine, phone);
        var (x, y) = await AtAsync("Phoenix2");

        await DownToSlideAtOnceAsync(hand, x, y);
        await SlideAsync(hand, "Phoenix2", "Prime2");
        await ListsAsManyAsTheBarSaysOfAsync("Prime2");
        await SlideAsync(hand, "Prime2", "XX");
        await ListsAsManyAsTheBarSaysOfAsync("XX");
        await AddressIsAsync("?Mixes=All");
        Assert.Equal(steps, await StepsAsync());
        await hand.MoveAsync((await AtAsync("XX")).X, 300);
        await hand.UpAsync();

        await AddressIsAsync("?Mixes=xx");
        await ListsAsManyAsTheBarSaysOfAsync("XX");
        Assert.Equal(steps + 1, await StepsAsync());
        await BackAsync();
        await AddressIsAsync("?Mixes=All");
        await Expect(Live.Locator(".piu-searchline .count > b").First).ToHaveTextAsync(all);
        await Expect(Live.Locator(".stop[data-on]")).ToHaveCountAsync(33);
        await Page.WaitForFunctionAsync("() => Math.abs(scrollY - 120) < 2");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AQuickFilterGoesAlongWithTheTwoButtonsAndEachPressIsOneStep(Engine engine)
    {
        await OpenListAsync(engine, "", phone: true);
        var steps = await StepsAsync();

        await Quick("Not passed").ClickAsync();
        await AddressIsAsync("?Filter=passed = false");
        await Page.EvaluateAsync("scrollTo(0, 300)");
        await FramesAsync(2);
        await Which("All Mixes").ClickAsync();
        await AddressIsAsync("?Mixes=All&Filter=passedOn = none");
        await Expect(Quick("Not passed").Locator("input")).ToBeCheckedAsync();
        await Live.Locator(".you").ClickAsync();
        await AddressIsAsync("?Mixes=All&Filter=passedOn = none&You=1");
        await Which("Phoenix 2").ClickAsync();
        await AddressIsAsync("?Filter=passed = false");
        Assert.Equal(steps + 4, await StepsAsync());

        foreach (var address in new[] { "?Mixes=All&Filter=passedOn = none&You=1", "?Mixes=All&Filter=passedOn = none", "?Filter=passed = false", "" })
        {
            await BackAsync();
            await AddressIsAsync(address);
            if (address == "?Filter=passed = false") await Page.WaitForFunctionAsync("() => Math.abs(scrollY - 300) < 2");
        }

        await Expect(Live.Locator(".piu-mixbar")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "CHLIST-009")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(Engine.Chrome, "a mix", "?Mixes=xx")]
    [InlineData(Engine.Chrome, "You, a mix", "?Mixes=xx&You=1")]
    [InlineData(Engine.Chrome, "a mix, You", "?Mixes=xx&You=1")]
    [InlineData(Engine.Safari, "a mix", "?Mixes=xx")]
    public async Task WhatSomebodyPicksOnTheBarBeforeItsLiveIsLookedAtOnceItIs(Engine engine, string picks, string address)
    {
        await OpenAsync("ChartList?Mixes=All", engine, phone: true, async page =>
        {
            await FromAnotherPageAsync(page);
            await page.RouteAsync(TheConnection, async route =>
            {
                await _connects.Task;
                await route.ContinueAsync();
            });
        });
        await Page.WaitForFunctionAsync("() => document.querySelector('[data-cl-first] .piu-mixbar .in').style.getPropertyValue('--fits')");
        var (x, y) = await AtAsync("XX");
        foreach (var pick in picks.Split(", "))
        {
            if (pick == "You") await Page.Locator("[data-cl-first] .you").ClickAsync();
            else await Page.Touchscreen.TapAsync(x, y);
        }

        _connects.SetResult();

        await UntilItIsLiveAsync();
        await AddressIsAsync(address);
        await BackAsync();
        await AddressIsAsync("?Mixes=All");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "NAV-016")]
    [InlineData(1280, 800, false)]
    [InlineData(390, 844, true)]
    [InlineData(750, 740, true)]
    [InlineData(844, 340, false)]
    public async Task TheTwoButtonsAreInReachAtEverySizeAndTheBarCoversNothing(int width, int height, bool atTheThumb)
    {
        await OpenListAsync(Engine.Chrome, "?Mixes=All", phone: width < 960);
        await Page.SetViewportSizeAsync(width, height);

        await Expect(Live.Locator(".mx-which:visible")).ToHaveCountAsync(1);
        var (group, bar) = ((await Live.Locator(".mx-which:visible").BoundingBoxAsync())!, (await Live.Locator(".piu-mixbar").BoundingBoxAsync())!);
        Assert.Equal(atTheThumb, group.Y > height / 2);
        Assert.InRange(group.Y + group.Height, 0, height);
        await Page.EvaluateAsync("scrollTo(0, 99999)");
        var (pager, cards) = ((await Live.Locator(".piu-pager").BoundingBoxAsync())!, await Live.Locator(".piu-charts").EvaluateAsync<double>("cards => cards.getBoundingClientRect().right"));
        if (atTheThumb) Assert.True(bar.Y + bar.Height <= group.Y && pager.Y + pager.Height <= bar.Y, $"the pager ends at {pager.Y + pager.Height}, the bar at {bar.Y + bar.Height}, and the buttons begin at {group.Y}");
        if (height == 340) Assert.True(cards <= bar.X && bar.X + bar.Width == width, $"the cards end at {cards}, and the bar is from {bar.X} to {bar.X + bar.Width}");
    }

    [Fact]
    [Trait("Verifies", "NAV-016")]
    public async Task WhileTheThumbIsDownTheBarStaysUnderItThoughTheListGoesToItsTop()
    {
        await OpenListAsync(Engine.Chrome, "?Mixes=All", phone: true);
        await Page.AddScriptTagAsync(new PageAddScriptTagOptions { Url = "/js/page-dock.js" });
        await Page.EvaluateAsync("() => { pageDock.watch(); scrollTo(0, 900); }");
        await Page.WaitForFunctionAsync("() => document.documentElement.classList.contains('nav-away')");
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        var (x, y) = await AtAsync("Phoenix2");

        await DownToSlideAtOnceAsync(hand, x, y);
        await SlideAsync(hand, "Phoenix2", "XX");
        await ListsAsManyAsTheBarSaysOfAsync("XX");
        await Page.WaitForFunctionAsync("() => scrollY === 0");
        await FramesAsync(2);
        Assert.True(await Page.EvaluateAsync<bool>("document.documentElement.classList.contains('nav-away')"));

        await hand.UpAsync();
        await Page.WaitForFunctionAsync("() => !document.documentElement.classList.contains('nav-away')");
    }

    [Theory]
    [Trait("Verifies", "CHLIST-014")]
    [InlineData(390)]
    [InlineData(580)]
    [InlineData(750)]
    public async Task InTheTableOfAPhoneALineNeverStandsOnAChartsName(int width)
    {
        await OpenAsync("ChartList?visitor&Mixes=All", Engine.Chrome, phone: true, before: page => page.Context.AddCookiesAsync([new Cookie { Name = "Density__Charts", Value = "Table", Url = Line.Address.ToString() }]));
        await Page.SetViewportSizeAsync(width, 844);
        await UntilItIsLiveAsync();

        await Expect(Live.Locator(".piu-chartrow > .piu-trail:visible")).ToHaveCountAsync(24);
        Assert.Empty(await Live.EvaluateAsync<string[]>("""
            live => { const box = el => el.getBoundingClientRect(), parts = [':scope > .who', ':scope > .piu-trail', ':scope > .of'];
              return [...live.querySelectorAll('.piu-chartrow')].filter(row => { const boxes = parts.map(part => row.querySelector(part)).filter(Boolean).map(box);
                return boxes.some((a, at) => boxes.slice(at + 1).some(b => a.left < b.right - 1 && b.left < a.right - 1 && a.top < b.bottom - 1 && b.top < a.bottom - 1)); }).map(row => row.textContent); }
            """));
    }

    [Theory]
    [Trait("Verifies", "CHLIST-007")]
    [Trait("Verifies", "CHLIST-019")]
    [InlineData(Engine.Chrome, null, "xx")]
    [InlineData(Engine.Safari, null, "xx")]
    [InlineData(Engine.Chrome, 0, "prime-2")]
    [InlineData(Engine.Chrome, 150, "prime-2")]
    [InlineData(Engine.Safari, 150, "prime-2")]
    public async Task AThumbThatLosesTheConnectionLeavesTheBarAndTheListWhereTheAddressIs(Engine engine, int? letsGoAfterItsBack, string mix)
    {
        await OpenListAsync(engine, "?Mixes=xx", phone: true);
        await Page.EvaluateAsync("""
            after => {
              let down; addEventListener('pointerdown', e => { down = e; }, true);
              if (after !== null) document.addEventListener('components-reconnect-state-changed', e => { if (e.detail.state === 'hide') setTimeout(() => document.dispatchEvent(new PointerEvent('pointerup', { pointerId: down.pointerId, pointerType: down.pointerType })), after); }, true);
            }
            """, letsGoAfterItsBack);
        var steps = await StepsAsync();
        await using var hand = await Hand.OfAsync(Page, engine, phone: true);
        var (x, y) = await AtAsync("XX");
        await DownToSlideAtOnceAsync(hand, x, y);
        await SlideAsync(hand, "XX", "Prime2");
        await ListsAsManyAsTheBarSaysOfAsync("Prime2");
        Line.EachWay = TimeSpan.FromMilliseconds(300);

        Line.Cut();
        await Expect(Page.Locator("[data-cl-live][data-offline]")).ToHaveCountAsync(1, Patiently);
        if (letsGoAfterItsBack == null) await hand.UpAsync();
        Line.Restore();
        await Expect(Page.Locator("[data-cl-live][data-offline]")).ToHaveCountAsync(0, Patiently);

        await ExpectAllThreeToSayItAsync();
        await Page.WaitForTimeoutAsync(LongerThanAnAnswerTakes);
        await ExpectAllThreeToSayItAsync();
        Assert.Equal(mix == "xx" ? steps : steps + 1, await StepsAsync());

        async Task ExpectAllThreeToSayItAsync()
        {
            await AddressIsAsync($"?Mixes={mix}");
            await ListsAsManyAsTheBarSaysOfAsync(mix == "xx" ? "XX" : "Prime2");
            await Expect(Live.Locator(".stop[data-on]")).ToHaveAttributeAsync("data-stop", mix == "xx" ? "XX" : "Prime2");
        }
    }
}
