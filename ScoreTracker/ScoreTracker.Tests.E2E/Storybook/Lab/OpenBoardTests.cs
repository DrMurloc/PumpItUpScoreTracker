using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class OpenBoardTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int EveryOlderScore = 33;

    private const string WhatIsUnder = "([part, x, y]) => { const at = document.querySelector(part).getBoundingClientRect(), on = document.elementFromPoint(at.left + at.width * x, at.top + at.height * y); return on.closest('a, button')?.getAttribute('href') ?? on.closest('a, button')?.textContent; }";

    private ILocator Open => Page.Locator(".piu-monthdeck [aria-selected=true]");

    private ILocator TheRest => Page.Locator(".piu-earlier > button");

    private ILocator Older => Page.Locator(".piu-earlier > ul > li");

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMonthsKeyOpensInBothSizesAtOnceAndThePageHearsWhichOne(Engine engine)
    {
        await OpenAsync("LiveOpenBoards", engine, true);

        await Page.Locator("#docked [data-key=doubles]").ClickAsync();

        await Expect(Open.Locator("b")).ToHaveTextAsync(["Doubles", "Doubles"]);
        await Expect(Box("heard")).ToHaveTextAsync("doubles");
        await TicksAsync(2);
        Assert.Equal(["doubles", "doubles"], await Open.EvaluateAllAsync<string[]>("keys => keys.map(key => key.dataset.key)"));
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowKeysGoFromBoardToBoardAndTheFocusGoesAlong(Engine engine)
    {
        await OpenAsync("OpenBoards", engine);
        await Page.Locator("#beside [data-key=combined]").FocusAsync();

        foreach (var (key, opens) in new[] { ("ArrowRight", "singles"), ("ArrowDown", "doubles"), ("ArrowRight", "coop"), ("ArrowRight", "coop"), ("ArrowUp", "doubles"), ("ArrowLeft", "singles") })
        {
            await Page.Keyboard.PressAsync(key);
            Assert.Equal([opens, opens], await Open.EvaluateAllAsync<string[]>("keys => keys.map(key => key.dataset.key)"));
            Assert.Equal(opens, await Page.EvaluateAsync<string>("document.activeElement.dataset.key"));
        }
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-020")]
    [InlineData("OpenBoards", Engine.Chrome)]
    [InlineData("OpenBoards", Engine.Safari)]
    [InlineData("LiveOpenBoards", Engine.Chrome)]
    [InlineData("LiveOpenBoards", Engine.Safari)]
    public async Task TheRestOfTheOlderScoresComesWithoutTheServerAndTheFocusGoesOnToTheFirstOfThem(string page, Engine engine)
    {
        await OpenAsync(page, engine);
        await Expect(Older).ToHaveCountAsync(4);
        await Expect(TheRest).ToContainTextAsync("29 more");
        Line.Hold();

        await TheRest.ClickAsync();

        await Expect(Older).ToHaveCountAsync(EveryOlderScore);
        await Expect(TheRest).ToBeHiddenAsync();
        Assert.Equal(await Older.Nth(4).Locator(".name").TextContentAsync(), await Page.EvaluateAsync<string>("document.activeElement.querySelector('.name').textContent"));
        Assert.DoesNotContain("UTC", await Older.Last.Locator("time").InnerTextAsync());
        Line.LetGo();
        if (page != "LiveOpenBoards") return;
        await TicksAsync(2);
        await Expect(Older).ToHaveCountAsync(EveryOlderScore);
    }

    [Theory]
    [InlineData("OpenBoards", Engine.Chrome)]
    [InlineData("OpenBoards", Engine.Safari)]
    [InlineData("LiveOpenBoards", Engine.Chrome)]
    [InlineData("LiveOpenBoards", Engine.Safari)]
    public async Task TheRowsAfterTheFirstFewComeWithoutTheServerInTheirOrderAndAreKeptThroughARedrawUntilTheyArePutAway(string page, Engine engine)
    {
        await OpenAsync(page, engine);
        var (places, by) = (Page.Locator(".piu-board > .row:visible > .place"), Page.Locator(".piu-openboard > .after > [data-rows]:visible"));
        await Expect(places).ToHaveTextAsync(["1", "2", "3", "6"]);
        await Expect(Page.Locator(".piu-board > .gap:visible")).ToContainTextAsync("2 more");
        Line.Hold();

        await by.ClickAsync();

        string[] all = [.. Enumerable.Range(1, 12).Select(place => $"{place}")];
        await Expect(places).ToHaveTextAsync(all);
        await Expect(Page.Locator(".piu-board > .gap:visible")).ToHaveCountAsync(0);
        Assert.Equal("4", await Page.EvaluateAsync<string>("document.activeElement.closest('.row').querySelector('.place').textContent"));
        Line.LetGo();
        if (page == "LiveOpenBoards") await TicksAsync(2);
        await Expect(places).ToHaveTextAsync(all);
        await Expect(by).ToHaveTextAsync("Show the first 3");
        await by.ClickAsync();
        await Expect(places).ToHaveTextAsync(["1", "2", "3", "6"]);
        await Expect(by).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePictureIsPartOfTheNameButTheButtonOnItIsNot(Engine engine)
    {
        await OpenAsync("OpenBoards", engine, true);
        var name = await Page.Locator(".piu-openboard h2 > .name").GetAttributeAsync("href");

        Assert.StartsWith("/Chart/", name);
        Assert.Equal([name, name, "Record"], [await UnderAsync(".stage", .5, .2), await UnderAsync(".stage .piu-bubble", .5, .5), await UnderAsync(".stage .piu-btn", .5, .5)]);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARowOfTheLatestLeadsToItsBoardWhereverItIsPressedAndTheNameToThePlayer(Engine engine)
    {
        await OpenAsync("OpenBoards", engine, true);

        await Page.Locator("#news").ScrollIntoViewIfNeededAsync();
        Assert.Equal(["/Lab/Rows", "/Lab/Rows", "/Lab/Rows", "/Player/7"],
            [await UnderAsync(".piu-news .piu-face", .5, .5), await UnderAsync(".piu-news .end", .5, .5), await UnderAsync(".piu-news", .5, .95), await UnderAsync(".piu-news .piu-player .name", .5, .5)]);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneTheTimeIsUnderTheNameAndInYourRowWhatTheNextPlaceTakesHasItsPlace(Engine engine)
    {
        await OpenAsync("OpenBoards", engine, true);
        var (yours, others) = (Page.Locator(".piu-board > [data-mark=you]"), Page.Locator(".piu-board > .first"));

        await Expect(others.Locator(".under.brief")).ToBeVisibleAsync();
        await Expect(others.Locator(".cell[data-quiet]")).ToBeHiddenAsync();
        await Expect(yours.Locator(".under.brief").First).ToBeHiddenAsync();
        await Expect(yours.Locator(".under:not(.brief)")).ToHaveTextAsync("3,311 to #5");
    }

    private Task<string> UnderAsync(string part, double x, double y) => Page.EvaluateAsync<string>(WhatIsUnder, new object[] { part, x, y });
}
