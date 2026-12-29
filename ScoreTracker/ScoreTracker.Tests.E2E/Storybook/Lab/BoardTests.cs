using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class BoardTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string InSight = "row => { const at = row.getBoundingClientRect(), foot = document.querySelector('#dock')?.getBoundingClientRect().top ?? innerHeight; return at.top >= 0 && at.bottom <= foot + 1; }";

    private ILocator Held => Page.Locator("#world .pinned");

    private ILocator Yours => Page.Locator("#world [data-mark=you]:not(.pinned)");

    [Theory]
    [Trait("Verifies", "GAMELIB-007")]
    [InlineData("Boards", Engine.Chrome, false)]
    [InlineData("Boards", Engine.Safari, true)]
    [InlineData("LiveBoards", Engine.Chrome, true)]
    [InlineData("LiveBoards", Engine.Safari, false)]
    public async Task YourRowWaitsAtTheFootOfTheScreenAndAPressOnItGoesToYourPlace(string what, Engine engine, bool phone)
    {
        await OpenAsync(what + (phone ? "?foot=1" : ""), engine, phone);
        await Expect(Held).ToContainTextAsync("2.35 to #753");
        Assert.True(await Held.EvaluateAsync<bool>(InSight));
        await Page.EvaluateAsync("scrollTo({ top: 900, behavior: 'instant' })");
        Assert.True(await Held.EvaluateAsync<bool>(InSight));

        await Held.Locator(".go").ClickAsync();

        await Expect(Yours).ToHaveCountAsync(1);
        await Expect(Page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex("page=16", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)));
        await Page.WaitForFunctionAsync($"({InSight})(document.querySelector('#world [data-mark=you]:not(.pinned)'))");
        await Page.WaitForFunctionAsync("document.activeElement.closest('[data-mark=you]')");
        await Expect(Held).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-007")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Safari, true)]
    public async Task OnItsPageYourRealRowStaysAtTheEdgeUntilYouReachIt(Engine engine, bool phone)
    {
        await OpenAsync(phone ? "Boards?foot=1&page=16" : "Boards?page=16", engine, phone);
        await Expect(Held).ToHaveCountAsync(0);

        foreach (var top in new[] { 0, 400, 1200, 2000 })
        {
            await Page.EvaluateAsync("top => scrollTo({ top, behavior: 'instant' })", top);
            await FramesAsync(2);
            Assert.True(await Yours.EvaluateAsync<bool>(InSight), $"out of sight at {top}");
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-008")]
    [InlineData("Boards", Engine.Chrome)]
    [InlineData("Boards", Engine.Safari)]
    [InlineData("LiveBoards", Engine.Chrome)]
    [InlineData("LiveBoards", Engine.Safari)]
    public async Task APageIsInTheAddressStartsAtTheTopOfTheListAndBackWorks(string what, Engine engine)
    {
        await OpenAsync(what, engine);
        await Page.Locator("#world .piu-pager a[aria-label='Page 3']").ClickAsync();

        await Expect(Page.Locator("#world .row > .place").First).ToHaveTextAsync("101");
        await Page.WaitForFunctionAsync("document.activeElement.matches('#world .piu-board') && document.activeElement.getBoundingClientRect().top < innerHeight - 100 && document.activeElement.getBoundingClientRect().top >= -1");

        await Page.GoBackAsync();
        await Expect(Page.Locator("#world .row > .place").First).ToHaveTextAsync("1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhoIsFoundIsLitOnTheirPageAndTheSearchIsOver(Engine engine)
    {
        await OpenAsync("LiveBoards", engine, before: SayWhoIsLitAsync);
        await Page.GetByLabel("Find a player").FillAsync("jonas");
        await Expect(Page.Locator("#world .row")).ToHaveCountAsync(1);

        await Page.Keyboard.PressAsync("Enter");

        await Page.WaitForFunctionAsync("location.search.includes('page=25') && window.lit.includes('Jonas')");
        await Expect(Page.GetByLabel("Find a player")).ToHaveValueAsync("");
        await Expect(Page.Locator("#world .row:not(.pinned)")).ToHaveCountAsync(50);
        await Expect(Page.Locator("#world .row[data-lit]")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome, "")]
    [InlineData(Engine.Chrome, "j")]
    public async Task EnterWaitsForTheAnswerAndGoesToWhoWasTyped(Engine engine, string first)
    {
        await OpenAsync("LiveBoards", engine, before: SayWhoIsLitAsync);
        await Page.GetByLabel("Find a player").FocusAsync();
        if (first.Length > 0)
        {
            await Page.Keyboard.TypeAsync(first);
            await Expect(Page.Locator("#world .piu-boardbox")).ToHaveAttributeAsync("data-found", first);
        }

        Server.Waits();
        await Page.Keyboard.TypeAsync("jonas"[first.Length..]);
        await Page.Keyboard.PressAsync("Enter");
        await Server.IsAskedAsync();
        await RedrawAsync();
        Assert.DoesNotContain("page=25", Page.Url, StringComparison.Ordinal);
        Server.Answers();

        await Page.WaitForFunctionAsync("location.search.includes('page=25') && window.lit.includes('Jonas')");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task SomebodyFoundOnThePageYouAreOnIsLitThereToo(Engine engine)
    {
        await OpenAsync("LiveBoards", engine, before: SayWhoIsLitAsync);
        await Page.GetByLabel("Find a player").FillAsync("luzia");
        await Expect(Page.Locator("#world .row")).ToHaveCountAsync(1);

        await Page.Keyboard.PressAsync("Enter");

        await Page.WaitForFunctionAsync("location.search.includes('page=1') && window.lit.includes('Luzia')");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task OneRowIsOpenAtATimeAndWithoutAConnectionToo(Engine engine)
    {
        await OpenAsync("Boards", engine);

        foreach (var name in new[] { "Haneul", "TWISTR" })
        {
            await Page.GetByLabel($"More about {name}").ClickAsync();
            await Expect(Page.Locator("#world .more:not([hidden])")).ToHaveCountAsync(1);
            await Expect(Page.Locator("#world .row", new PageLocatorOptions { HasText = name }).Locator(".more")).ToBeVisibleAsync();
        }

        await Page.GetByLabel("More about TWISTR").ClickAsync();
        await Expect(Page.Locator("#world .more:not([hidden])")).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnOpenRowMakesRoomWhenItsWordsGetLonger(Engine engine)
    {
        await OpenAsync("Boards", engine);
        await Page.GetByLabel("More about Haneul").ClickAsync();
        await Expect(Page.Locator("#world .more:not([hidden]) dt")).ToBeVisibleAsync();

        await Page.EvaluateAsync("async () => { document.querySelector('#world .more:not([hidden]) dt').textContent = 'The average of every score'; await new Promise(requestAnimationFrame); }");

        Assert.Empty(await WhatKeptItsOldSizeAsync("#world .more:not([hidden]) *"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task InADialogsPagerTheListStartsAtItsTopAndShowMoreKeepsYourPlace(Engine engine)
    {
        await OpenAsync("LiveBoards", engine);
        await Page.Locator("#turner [aria-label='Next page']").ClickAsync();
        await Expect(Page.Locator("#turned > li").First).ToHaveTextAsync("Number 151");
        await Page.WaitForFunctionAsync("document.activeElement.id === 'turned' && Math.abs(document.activeElement.getBoundingClientRect().top) < 2");

        await Page.Locator("#more button").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.Locator("#feed > li")).ToHaveCountAsync(8);
        await Expect(Page.Locator("#more button")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.Locator("#more")).ToContainTextAsync("That’s all 10");
        await ExpectFocusAsync("Night 9");
    }

    private static Task SayWhoIsLitAsync(IPage page) => page.AddInitScriptAsync("""
        window.lit = []; new MutationObserver(all => { for (const { target } of all) if (target.dataset.lit !== undefined) window.lit.push(target.querySelector('.piu-player > .name').textContent); })
          .observe(document, { subtree: true, attributes: true, attributeFilter: ['data-lit'] });
        """);
}
