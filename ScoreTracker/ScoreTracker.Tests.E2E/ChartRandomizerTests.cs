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
    private bool _isTouched;
    private IPage _page = null!;
    private Guid _player;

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

    private async Task OpenAsync(int width, int height, bool isSignedIn = false)
    {
        if (_browser != null) await _browser.DisposeAsync();
        _isTouched = width < 1000;
        _browser = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = fixture.BaseUrl, HasTouch = _isTouched, IsMobile = _isTouched, ViewportSize = new ViewportSize { Width = width, Height = height }
        });
        await _browser.AddCookiesAsync([new Cookie { Name = ShellModelFactory.MixCookieName, Value = nameof(MixEnum.Phoenix2), Url = fixture.BaseUrl }, new Cookie { Name = ".AspNetCore.Culture", Value = "c=en-US|uic=en-US", Url = fixture.BaseUrl }]);
        _browser.SetDefaultTimeout(60_000);
        _page = await _browser.NewPageAsync();
        if (isSignedIn)
        {
            await _page.GotoAsync("/Login");
            await _page.EvaluateAsync(
                "id => fetch('/Login/Dev', { method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded' }, body: 'userId=' + id })",
                _player.ToString());
        }

        await _page.GotoAsync("/ChartRandomizer");
        await ReadyAsync();
    }

    private Task ReadyAsync() => Expect(_page.Locator("html[data-rz] .rz-line [data-card]").First).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = 60_000 });

    private async Task PressAsync(string what)
    {
        await _page.WaitForTimeoutAsync(ALookAtIt);
        var there = _page.Locator(what).Locator("visible=true").First;
        if (_isTouched) await there.TapAsync();
        else await there.ClickAsync();
    }

    private async Task InTheMenuAsync(string words)
    {
        await PressAsync(".rz-head .piu-actions button[popovertarget]");
        await PressAsync($".piu-menu:popover-open > :has-text('{words}')");
    }

    private async Task StandsAboveTheMenuAsync()
    {
        var (bar, menu) = ((await _page.Locator(".rz-go").BoundingBoxAsync())!, (await _page.Locator(".sh-slots").BoundingBoxAsync())!);
        Assert.InRange(bar.Y + bar.Height, menu.Y - 24, menu.Y);
    }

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
