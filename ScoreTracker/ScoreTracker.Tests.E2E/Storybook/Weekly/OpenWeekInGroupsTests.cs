using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Weekly;

public sealed class OpenWeekInGroupsTests(StorybookFixture storybook) : WeekTest(storybook)
{
    private const string WhatTheGroupSees = """
        () => [...document.querySelectorAll('.wk-page :is([data-whose], [data-looks], .lies), .wk-who a, #wk-all h2')].filter(part => !part.closest('[data-older][hidden]')).map(part => part.closest('[hidden]:not([data-pane])') ? 'hidden' : [
            ...['class', 'data-is', 'data-you', 'data-mark', 'data-land', 'data-tip', 'data-key', 'data-pos', 'aria-current'].map(name => part.getAttribute(name)),
            part.matches('.piu-activity, .piu-activity > i, .piu-board') ? part.getAttribute('style') : '', part.matches('h2, .piu-eyebrow, .piu-hide, .place, .wk-told, .piu-news, .piu-count, .piu-empty') ? [part, ...part.querySelectorAll('time')].map(each => each.textContent).reduce((words, time) => words.replace(time, '')).trim() : ''].join(' '))
        """;

    private ILocator Rows => Now.Locator(".row:visible");

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-019")]
    public async Task EachGroupLooksTheSamePressedWithTheConnectionDownAsWhenItsAddressIsOpened()
    {
        await OpenAsync(Engine.Chrome, 1280, "?knows&monday");
        await Page.Context.SetOfflineAsync(true);
        var pressed = new List<(string Address, string[] Sees)>();
        foreach (var at in new[] { 1, 2, 3, 0 })
        {
            await Page.Locator(".wk-who a").Nth(at).ClickAsync();
            pressed.Add((new Uri(Page.Url).PathAndQuery, await Page.EvaluateAsync<string[]>(WhatTheGroupSees)));
            if (at == 1) await Expect(Page.Locator(".wk-last")).ToHaveAttributeAsync("href", new Regex("\\?week=2026-12-14&who=rivals$", RegexOptions.None, TimeSpan.FromSeconds(1)));
        }

        Assert.Empty(Asked);
        await Page.Context.SetOfflineAsync(false);
        foreach (var (address, sees) in pressed)
        {
            await Page.GotoAsync(address);
            Assert.Equal(await Page.EvaluateAsync<string[]>(WhatTheGroupSees), sees);
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-014")]
    public async Task TheOpenChartStaysWhileTheGroupIsOnItAndElseTheGroupsNewestBoardOpens()
    {
        await OpenAsync(Engine.Chrome, 1280, "?knows&chart=d21");
        await Chip("Rivals").ClickAsync();
        await ExpectOpenAsync("d21");
        await Chip("Everyone").ClickAsync();
        await Page.Locator(".wk-side [data-key=s22]").ClickAsync();
        await ExpectOpenAsync("s22");
        await Chip("Rivals").ClickAsync();
        await ExpectOpenAsync("s21");
        await ExpectAddressAsync("?knows=&chart=s21&who=rivals");

        await Page.Locator(".wk-side [data-key=s22]").ClickAsync();
        await ExpectOpenAsync("s22");
        await Expect(Now.Locator(".piu-openplace:visible")).ToContainTextAsync("Rivals: nobody yet");
        await Expect(Rows).ToHaveCountAsync(0);
        await Now.GetByText("Show everyone").Locator("visible=true").ClickAsync();
        await ExpectOpenAsync("s22");
        await Expect(Rows).Not.ToHaveCountAsync(0);
        await Expect(Chip("Everyone")).ToBeFocusedAsync();
        await ExpectAddressAsync("?knows=&chart=s22");
        Assert.Empty(Asked);
    }
}
