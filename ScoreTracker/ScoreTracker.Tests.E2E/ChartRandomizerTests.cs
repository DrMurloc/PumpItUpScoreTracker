using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class ChartRandomizerTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Cards = ".rz-line > [data-card]";
    private const string Draw = ".rz-draw button";
    private const int ALookAtIt = 600;
    private const string AllLevels = ".f-along .signs";
    private const string NewBucket = "button:has-text('New bucket')";

    private IBrowserContext _browser = null!;
    private ICDPSession? _finger;
    private IPage _page = null!;
    private Guid _player;
    private int _presses;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        foreach (var level in Enumerable.Range(14, 10))
        foreach (var song in new[] { "Alba", "Brisa", "Cielo", "Duna" })
        {
            await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level}", level, "Single");
            await fixture.Seed.SeedPhoenix2ChartAsync($"{song} {level} D", level, "Double");
        }

        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.Randomizer), nameof(FeatureState.Live));
        _player = await fixture.Seed.SeedUserAsync("PlayerOne");
    }

    public async Task DisposeAsync() => await _browser.DisposeAsync();

    [Theory]
    [InlineData(390, 844, 2)]
    [InlineData(1280, 820, 2)]
    [Trait("Verifies", "RAND-020")]
    public async Task ThreeSinglesFromS20ToS22TakeTwoPresses(int width, int height, int presses)
    {
        await OpenAsync(width, height);

        await StrokeAsync("s20", "s22");
        await PressAsync(Draw);

        await Expect(_page.Locator("[data-stepped], [data-down]")).ToHaveCountAsync(0);
        Assert.Equal((3, presses), (await CountAsync("S20", "S21", "S22"), _presses));
    }

    [Theory]
    [InlineData(390, 844, 4)]
    [InlineData(1280, 820, 3)]
    [Trait("Verifies", "RAND-020")]
    public async Task OneOfEachLevelTakesOnePressMoreAndOneToOpenTheMapOnAPhone(int width, int height, int presses)
    {
        await OpenAsync(width, height);

        await StrokeAsync("s20", "s22");
        if (width < 700) await PressAsync(AllLevels);
        await PressAsync(".rz-map .spread > button >> nth=0");
        await PressAsync(Draw);

        await Expect(_page.Locator("[data-stepped], [data-down]")).ToHaveCountAsync(0);
        Assert.Equal(["S20", "S21", "S22"], (await LevelsAsync()).Order());
        Assert.Equal(presses, _presses);
    }

    [Theory]
    [InlineData(390, 844, 10)]
    [InlineData(1280, 820, 9)]
    [Trait("Verifies", "RAND-021")]
    public async Task TwoDoublesAndTheRestSinglesNothingPassed(int width, int height, int presses)
    {
        await OpenAsync(width, height, isSignedIn: true);
        var isAPhone = width < 700;

        await StrokeAsync("s18", "s20");
        await PressAsync(".rz-filter textarea");
        await PressAsync(".f-rows [data-id='join:and']");
        await PressAsync(".f-rows [data-id='field:passed']");
        await PressAsync(".f-rows [data-id='is:false']");
        if (isAPhone)
        {
            await _page.Keyboard.PressAsync("Enter");
            await PressAsync(AllLevels);
        }

        await PressAsync(NewBucket);
        await StrokeAsync("d20", "d22");
        await PressAsync(".rz-go [data-nudge='1']");
        await PressAsync(Draw);

        await Expect(_page.Locator("[data-stepped], [data-down]")).ToHaveCountAsync(0);
        Assert.Equal((3, 2, presses), (await CountAsync("S18", "S19", "S20"), await CountAsync("D20", "D21", "D22"), _presses));
        await Expect(_page.Locator(".rz-bucket")).ToHaveCountAsync(2);
    }

    [Fact]
    [Trait("Verifies", "RAND-029")]
    public async Task WhatIsOpenStaysOpenWhenAPhoneIsFoldedAndUnfolded()
    {
        await OpenAsync(411, 860);
        await PressAsync(AllLevels);
        await PressAsync(NewBucket);
        await PressAsync(".rz-head .piu-actions button");

        foreach (var (width, height) in new[] { (750, 740), (984, 970), (411, 860) })
        {
            await _page.SetViewportSizeAsync(width, height);
            await Expect(_page.Locator(".piu-menu:popover-open")).ToHaveCountAsync(1);
            await Expect(_page.Locator(".rz")).ToHaveAttributeAsync("data-form", "whole");
            await Expect(_page.Locator(".rz-bucket")).ToHaveCountAsync(2);
            await Expect(_page.Locator(".rz-filter textarea")).ToHaveValueAsync("level between S19-S22");
            Assert.True(await _page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
        }
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    public async Task AReloadRightAfterThreeQuickPressesShowsAllThree()
    {
        await OpenAsync(390, 844, isSignedIn: true);

        for (var i = 0; i < 3; i++) await _page.Locator(".rz-more button").First.TapAsync();
        await Expect(_page.Locator(Cards)).ToHaveCountAsync(6);
        var dealt = await NamesAsync();
        await _page.ReloadAsync();
        await ReadyAsync();

        Assert.Equal(dealt, await NamesAsync());
        await Expect(_page.Locator(Draw)).ToHaveAttributeAsync("aria-label", new Regex("Draw 6$"));
    }

    [Fact]
    [Trait("Verifies", "RAND-029")]
    [Trait("Verifies", "RAND-020")]
    [Trait("Verifies", "RAND-024")]
    public async Task EverythingWorksWithTheKeyboardAlone()
    {
        await OpenAsync(1280, 820);

        await _page.Locator(".rz-map .bar[tabindex='0']").FocusAsync();
        await KeysAsync("ArrowRight", "ArrowRight", "ArrowRight", "ArrowRight", "ArrowRight", "Shift+ArrowRight", "Shift+ArrowRight");
        await Expect(_page.Locator(".rz-filter textarea")).ToHaveValueAsync("level between S20-S22");
        await KeysAsync("4", "Enter");
        await Expect(_page.Locator($"{Cards}:not([data-stepped])")).ToHaveCountAsync(4);
        Assert.Equal(4, await CountAsync("S20", "S21", "S22"));
        await _page.Locator(".rz-filter textarea").FocusAsync();
        await KeysAsync("End");
        await _page.Keyboard.TypeAsync(" and songtype = arcade");
        await KeysAsync("Enter");
        await Expect(_page.Locator(".rz-filter textarea")).ToHaveValueAsync(new Regex("^level between S20-S22 and songtype = 'Arcade'$", RegexOptions.IgnoreCase));
        await Expect(_page.Locator(".rz[data-rz-folded]")).ToHaveCountAsync(1);

        var before = await NamesAsync();
        await OnTheCardAsync(1, "Swap");
        await Expect(_page.Locator($"{Cards} >> nth=1")).Not.ToContainTextAsync(before[1]);
        await Expect(_page.Locator($"{Cards} >> nth=1 >> .dots button")).ToBeFocusedAsync();

        before = await NamesAsync();
        await OnTheCardAsync(1, "Take out");
        await Expect(_page.Locator(Cards)).ToHaveCountAsync(3);
        Assert.Equal([before[0], before[2], before[3]], await NamesAsync());
        await Expect(_page.Locator($"{Cards} >> nth=1 >> .dots button")).ToBeFocusedAsync();

        await OnTheCardAsync(1, "Earlier");
        await Expect(_page.Locator($"{Cards} >> nth=0")).ToContainTextAsync(before[2]);
        await Expect(_page.Locator($"{Cards} >> nth=0 >> .dots button")).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-021")]
    public async Task AConditionThatIsNewInOneBucketIsInSightForTheOthers(int width, int height)
    {
        await OpenAsync(width, height);
        if (width < 700) await PressAsync(AllLevels);
        await PressAsync(NewBucket);

        await PressAsync(".rz-filter textarea");
        await _page.Keyboard.TypeAsync(" and songtype = arcade");
        await KeysAsync("Enter");
        await PressAsync(".rz-offer button");

        await Expect(_page.Locator(".rz-bucket[aria-label$='Arcade only']")).ToHaveCountAsync(2);
    }

    [Fact]
    [Trait("Verifies", "RAND-028")]
    [Trait("Verifies", "RAND-001")]
    public async Task AFriendWithAnotherMixInViewFindsTheCardsOfAVisitorsLink()
    {
        await OpenAsync(1280, 820);
        var cards = await NamesAsync();
        var link = (await _page.Locator(".piu-menu [data-copy*='/Mix/Set']").GetAttributeAsync("data-copy"))!;

        await OpenAsync(390, 844, mix: MixEnum.Phoenix, address: new Uri(link).PathAndQuery + new Uri(link).Fragment);

        Assert.Equal(cards, await NamesAsync());
        await _page.ReloadAsync();
        await ReadyAsync();
        Assert.Equal(cards, await NamesAsync());
    }

    [Theory]
    [InlineData("a window", 390, 844)]
    [InlineData("a window", 1280, 820)]
    [InlineData("a second window", 1280, 820)]
    [InlineData("Back in a second window", 1280, 820)]
    [InlineData("a match", 390, 844)]
    [Trait("Verifies", "RAND-028")]
    public async Task OnceAFriendsDrawWasChangedOneBackLeadsOffThePage(string where, int width, int height)
    {
        await OpenAsync(width, height);
        var link = (await _page.Locator(".piu-menu [data-copy*='/Mix/Set']").GetAttributeAsync("data-copy"))!;
        await OpenAsync(width, height, isSignedIn: true);
        await _page.GotoAsync("/Charts");
        await _page.GotoAsync("/ChartRandomizer" + new Uri(link).Fragment);
        await ReadyAsync();

        if (where == "a match")
        {
            await InTheMenuAsync("Start a match");
            await PressAsync("#rz-start .foot button");
            await Expect(_page.Locator(".rz-match")).ToBeVisibleAsync();
            await PressAsync(".rz-match button:has-text('Back to the draw')");
            await Expect(_page.Locator(".rz-match")).ToHaveCountAsync(0);
        }
        else
        {
            await InTheMenuAsync("How cards are dealt");
            await PressAsync("dialog[open] label:has-text('Easiest first')");
            await Expect(_page).Not.ToHaveURLAsync(new Regex("#"));
            await _page.Keyboard.PressAsync("Escape");
            await Expect(_page.Locator("dialog[open]")).ToHaveCountAsync(0);
        }

        if (where.EndsWith("a second window"))
        {
            await InTheMenuAsync("How cards are dealt");
            if (where.StartsWith("Back")) await _page.EvaluateAsync("history.back()");
            else await _page.Keyboard.PressAsync("Escape");
            await Expect(_page.Locator("dialog[open]")).ToHaveCountAsync(0);
        }

        await Expect(_page).ToHaveURLAsync(new Regex("/ChartRandomizer$"));
        var cards = await NamesAsync();
        await _page.ReloadAsync();
        await ReadyAsync();
        Assert.Equal(cards, await NamesAsync());

        await _page.EvaluateAsync("history.back()");
        await Expect(_page).ToHaveURLAsync(new Regex("/Charts"));
    }

    [Fact]
    [Trait("Verifies", "RAND-016")]
    [Trait("Verifies", "NAV-016")]
    public async Task OnAPhoneTheControlsAreInTheBarAndBesideTheCardsOnceItLiesOnItsSide()
    {
        await OpenAsync(390, 844);
        await Expect(_page.Locator(".rz-filter textarea")).ToHaveValueAsync("level between S15-S18");
        await Expect(_page.Locator(".rz-number input")).ToHaveValueAsync("3");
        await Expect(_page.Locator(Draw)).ToHaveAttributeAsync("aria-label", new Regex("Draw 3$"));
        await Expect(_page.Locator(".f-along .bar:visible").First).ToBeInViewportAsync();
        await StandsAboveTheMenuAsync();

        await PressAsync(Draw);
        await Expect(_page.Locator(".rz[data-rz-folded]")).ToHaveCountAsync(1);
        await StandsAboveTheMenuAsync();

        await _page.SetViewportSizeAsync(844, 390);
        await Expect(_page.Locator("html[data-rz=side]")).ToHaveCountAsync(1);
        var (cards, controls) = ((await _page.Locator(".rz-line").BoundingBoxAsync())!, (await _page.Locator(".rz-go").BoundingBoxAsync())!);
        Assert.True(cards.X + cards.Width <= controls.X || controls.X + controls.Width <= cards.X);
        await Expect(_page.Locator(Draw)).ToBeInViewportAsync(new LocatorAssertionsToBeInViewportOptions { Ratio = 1 });
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-029")]
    public async Task DrawPressedTwiceQuicklyDealsOnce(int width, int height)
    {
        await OpenAsync(width, height);
        await _page.EvaluateAsync("window.dealt = 0; window.was = [...document.querySelectorAll('.rz-line > [data-card]')].map(card => card.dataset.card).join(); new MutationObserver(() => { const all = [...document.querySelectorAll('.rz-line > [data-card]')].map(card => card.dataset.card).join(); if (all !== window.was) { window.was = all; window.dealt++; } }).observe(document.querySelector('.rz-line'), { childList: true, subtree: true, attributes: true });");

        await _page.EvaluateAsync("async () => { for (const _ of [1, 2]) { document.querySelector('.rz-draw button').click(); await new Promise(go => setTimeout(go, 150)); } }");
        await _page.WaitForTimeoutAsync(1500);

        Assert.Equal(1, await _page.EvaluateAsync<int>("window.dealt"));
    }

    [Theory]
    [InlineData(390, 844, "en-US")]
    [InlineData(750, 740, "fr-FR")]
    [InlineData(984, 970, "en-ZW")]
    [InlineData(1280, 820, "fr-FR")]
    [Trait("Verifies", "RAND-021")]
    public async Task ABucketsNumberIsReadWholeBesideTheNumberOfAllCards(int width, int height, string language)
    {
        await OpenAsync(width, height, address: "/ChartRandomizer#b=20~~level%20%3C%2018&b=10~~level%20%3E%2018", language: language);
        if (width < 1000) await PressAsync(".rz-bucket .what");

        var number = _page.Locator(".rz-go .rz-number input");
        await Expect(number).ToHaveValueAsync("20");
        await Expect(number).ToBeVisibleAsync();
        Assert.True(await number.EvaluateAsync<bool>("""
            one => {
                const wide = () => parseFloat(getComputedStyle(one).width), itIs = wide(), end = one.nextElementSibling.getBoundingClientRect().right;
                one.style.flexShrink = 0;
                return itIs > 0 && wide() - itIs < 1 && end <= one.parentElement.getBoundingClientRect().right + 1;
            }
            """));
        Assert.True(await _page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(1280, 820)]
    [Trait("Verifies", "RAND-025")]
    public async Task ASongsLevelsLieBesideEachOtherAlsoWhereTheyAreWrittenOut(int width, int height)
    {
        foreach (var (type, levels) in new[] { ("HalfDouble", new[] { 8, 9, 10, 11 }), ("Double", [14, 18]) })
        foreach (var level in levels)
            await fixture.Seed.SeedChartOnAsync(MixEnum.Infinity, "Alba", level, type);
        await OpenAsync(width, height, mix: MixEnum.Infinity, address: "/ChartRandomizer#b=2~~level%20%3E%201");

        await PressAsync("button:has-text('Add a chart')");

        await Expect(_page.Locator("#rz-add .levels > button")).ToHaveCountAsync(6);
        Assert.Equal(0, await _page.Locator("#rz-add .levels > button").EvaluateAllAsync<int>(
            "all => all.filter(one => { const [button, level] = [one, one.firstElementChild].map(each => each.getBoundingClientRect()); return level.left < button.left || level.right > button.right; }).length"));
    }

    private async Task OpenAsync(int width, int height, bool isSignedIn = false, MixEnum mix = MixEnum.Phoenix2, string address = "/ChartRandomizer", string language = "en-US")
    {
        if (_browser != null) await _browser.DisposeAsync();
        var isTouched = width < 1000;
        _browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = fixture.BaseUrl, HasTouch = isTouched, IsMobile = isTouched, ViewportSize = new ViewportSize { Width = width, Height = height }
        });
        await _browser.AddCookiesAsync([new Cookie { Name = ShellModelFactory.MixCookieName, Value = mix.ToString(), Url = fixture.BaseUrl }, new Cookie { Name = ".AspNetCore.Culture", Value = $"c={language}|uic={language}", Url = fixture.BaseUrl }]);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        _finger = isTouched ? await _browser.NewCDPSessionAsync(_page) : null;
        if (isSignedIn)
        {
            await _page.GotoAsync("/Login");
            await _page.EvaluateAsync(
                "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
                _player.ToString());
        }

        await _page.GotoAsync(address);
        await ReadyAsync();
        _presses = 0;
    }

    private Task ReadyAsync() => Expect(_page.Locator("html[data-rz] .rz-line [data-card]").First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

    private async Task PressAsync(string what)
    {
        _presses++;
        await _page.WaitForTimeoutAsync(ALookAtIt);
        var there = _page.Locator(what).Locator("visible=true").First;
        if (_finger == null) await there.ClickAsync();
        else await there.TapAsync();
    }

    private async Task InTheMenuAsync(string words)
    {
        await PressAsync(".rz-head .piu-actions button[popovertarget]");
        await PressAsync($".piu-menu:popover-open > :has-text('{words}')");
    }

    private async Task StrokeAsync(string from, string to)
    {
        _presses++;
        var bars = new[] { from, to }.Select(level => _page.Locator($":is(.rz-map, .f-along) [data-folder={level}] .bar").Locator("visible=true").First).ToArray();
        await bars[1].ScrollIntoViewIfNeededAsync();
        var (start, end) = ((await bars[0].BoundingBoxAsync())!, (await bars[1].BoundingBoxAsync())!);
        var (x, across, y) = (start.X + start.Width / 2, end.X + end.Width / 2 - start.X - start.Width / 2, start.Y + start.Height * .7f);
        const int steps = 6;
        if (_finger == null)
        {
            await _page.Mouse.MoveAsync(x, y);
            await _page.Mouse.DownAsync();
            await _page.Mouse.MoveAsync(x + across, y, new MouseMoveOptions { Steps = steps });
            await _page.Mouse.UpAsync();
        }
        else
        {
            await TouchAsync("touchStart", x, y);
            for (var i = 1; i <= steps; i++) await TouchAsync("touchMove", x + across * i / steps, y);
            await TouchAsync("touchEnd");
        }

        await Expect(_page.Locator($".rz :is(.rz-map, .f-along) [data-folder={to}] .bar[aria-pressed=true]").First).ToHaveCountAsync(1);
        await Expect(_page.Locator(".rz-filter textarea")).ToHaveValueAsync(new Regex($"{from}-{to}", RegexOptions.IgnoreCase));
    }

    private async Task StandsAboveTheMenuAsync()
    {
        var (bar, menu) = ((await _page.Locator(".rz-go").BoundingBoxAsync())!, (await _page.Locator(".sh-slots").BoundingBoxAsync())!);
        Assert.InRange(bar.Y + bar.Height, menu.Y - 24, menu.Y);
    }

    private Task TouchAsync(string type, float? x = null, float y = 0) => _finger!.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
    {
        ["type"] = type, ["touchPoints"] = x is { } at ? [new Dictionary<string, object> { ["x"] = at, ["y"] = y }] : Array.Empty<object>()
    });

    private async Task KeysAsync(params string[] keys)
    {
        foreach (var key in keys) await _page.Keyboard.PressAsync(key);
    }

    private async Task OnTheCardAsync(int card, string act)
    {
        await _page.WaitForTimeoutAsync(ALookAtIt);
        await _page.Locator($"{Cards} >> nth={card} >> .dots button").FocusAsync();
        await KeysAsync("Enter");
        var wanted = _page.Locator($".piu-pop:popover-open .rz-change .act:has-text('{act}')");
        await Expect(wanted).ToBeVisibleAsync();
        for (var i = 0; i < 9 && !await wanted.EvaluateAsync<bool>("one => one === document.activeElement"); i++) await KeysAsync("Tab");
        await KeysAsync("Enter");
    }

    private async Task<string[]> NamesAsync() => await _page.EvaluateAsync<string[]>($"[...document.querySelectorAll('{Cards}')].map(card => card.querySelector('.called, .name').textContent.trim())");

    private async Task<string[]> LevelsAsync() => await _page.EvaluateAsync<string[]>($"[...document.querySelectorAll('{Cards}')].map(card => (card.querySelector('.piu-hide').textContent.match(/(Single|Double) (\\d+)/) ?? []).slice(1).map((word, i) => i ? word : word[0]).join(''))");

    private async Task<int> CountAsync(params string[] levels) => (await LevelsAsync()).Count(levels.Contains);
}
