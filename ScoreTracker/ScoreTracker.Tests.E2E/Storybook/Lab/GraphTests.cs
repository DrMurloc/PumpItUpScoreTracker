using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class GraphTests(StorybookFixture storybook) : LabTest(storybook)
{
    private ILocator Weeks => Page.Locator("#weeks > .piu-graphcard");

    private ILocator Read => Weeks.Locator(".read");

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome, "LiveGraphs")]
    [InlineData(Engine.Safari, "LiveGraphs")]
    [InlineData(Engine.Chrome, "Graphs")]
    [InlineData(Engine.Safari, "Graphs")]
    public async Task AMouseReadsThePointItIsNearestToUntilItLeaves(Engine engine, string what)
    {
        await OpenAsync(what, engine);
        await Expect(Read).ToBeHiddenAsync();

        var (x, y) = await PointAsync("#weeks", 3);
        await Page.Mouse.MoveAsync(x + 6, y);
        await Expect(Read).ToBeVisibleAsync();
        await Expect(Read).ToHaveTextAsync("23 SepYou 17,441TWISTR 17,630");
        await Expect(Weeks.Locator(".answer")).ToBeHiddenAsync();

        (x, y) = await PointAsync("#weeks", 4);
        await Page.Mouse.MoveAsync(x - 6, y);
        await Expect(Read).ToHaveTextAsync("30 SepYou –TWISTR 17,640");

        await Page.Mouse.MoveAsync(x, 3);
        await Expect(Read).ToBeHiddenAsync();
        await Expect(Weeks.Locator(".answer")).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMouseReadsTheDayItIsNearestToAndOfThatDayTheLastNumber(Engine engine)
    {
        await OpenAsync("Graphs", engine);
        var (first, y) = await PointAsync("#records", 0);
        var (last, _) = await PointAsync("#records", 3);
        var read = Page.Locator("#records .read");

        await Page.Mouse.MoveAsync(first + (last - first) * .5f, y);
        await Expect(read).ToHaveTextAsync("8 Jan21.5");
        await Page.Mouse.MoveAsync(first + (last - first) * .54f, y);
        await Expect(read).ToHaveTextAsync("20 Oct22");
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatAFingerReadStaysUntilAPressBesideIt(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine, true);
        var (x, y) = await PointAsync("#weeks", 1);

        await Page.Touchscreen.TapAsync(x, y);
        await Expect(Read).ToHaveTextAsync("9 SepYou 17,362TWISTR 17,610");
        await FramesAsync(5);
        await Expect(Read).ToBeVisibleAsync();

        await Page.Touchscreen.TapAsync(200, 20);
        await Expect(Read).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowKeysGoFromPointToPointAndEachIsSaid(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);
        var plot = Weeks.Locator(".plot");
        await Expect(plot).ToHaveAttributeAsync("aria-valuetext", "14 Oct, You 17,737, TWISTR 17,660");
        await plot.FocusAsync();

        foreach (var (key, says) in new[] { ("ArrowLeft", "7 Oct, You 17,505, TWISTR 17,650"), ("ArrowLeft", "30 Sep, You –, TWISTR 17,640"), ("Home", "2 Sep, You 17,340, TWISTR 17,600"), ("ArrowUp", "9 Sep, You 17,362, TWISTR 17,610"), ("End", "14 Oct, You 17,737, TWISTR 17,660") })
        {
            await Page.Keyboard.PressAsync(key);
            await Expect(plot).ToHaveAttributeAsync("aria-valuetext", says);
            await Expect(Read).ToHaveTextAsync(says.Replace(", ", ""));
        }

        await Page.Keyboard.PressAsync("Escape");
        await Expect(Read).ToBeHiddenAsync();

        var players = Page.Locator("#players .plot");
        await players.FocusAsync();
        await Page.Keyboard.PressAsync("Home");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(players).ToHaveAttributeAsync("aria-valuetext", "HOLDTIGHT, 50");
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome, "LiveGraphs")]
    [InlineData(Engine.Safari, "LiveGraphs")]
    [InlineData(Engine.Safari, "Graphs")]
    public async Task ItsNumbersComeInItsPlaceAndNothingUnderItMoves(Engine engine, string what)
    {
        await OpenAsync(what, engine);
        var height = (await Weeks.BoundingBoxAsync())!.Height;
        await Weeks.Locator("[data-how]").ClickAsync();
        await Expect(Page.Locator(".piu-help:popover-open")).ToContainTextAsync("How to read it.");

        await Page.Locator(".piu-help:popover-open [data-turn]").ClickAsync();
        await Expect(Weeks.Locator(".numbers")).ToBeVisibleAsync();
        await Expect(Weeks.Locator(".plot")).ToBeHiddenAsync();
        await Expect(Page.Locator(".piu-help:popover-open")).ToHaveCountAsync(0);
        await Expect(Weeks.Locator(".back")).ToBeFocusedAsync();
        Assert.Equal(["Week You TWISTR", "14 Oct 17,737 17,660", "7 Oct 17,505 17,650", "30 Sep – 17,640"], (await Weeks.Locator(".numbers tr").EvaluateAllAsync<string[]>("rows => rows.map(row => [...row.cells].map(cell => cell.textContent).join(' '))"))[..4]);
        Assert.InRange((await Weeks.BoundingBoxAsync())!.Height - height, -1, 1);

        await Weeks.Locator(".back").ClickAsync();
        await Expect(Weeks.Locator(".plot")).ToBeVisibleAsync();
        await Expect(Weeks.Locator(".numbers")).ToBeHiddenAsync();
        await Expect(Weeks.Locator("[data-how]")).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task NewNumbersComeUnderAMouseThatStaysWhereItIsAndWhatWasTurnedStaysTurned(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);
        var theirs = Weeks.Locator("path.line[data-s='2']");
        await Weeks.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "TWISTR", Exact = true }).ClickAsync();
        await Expect(theirs).ToBeHiddenAsync();

        var (x, y) = await PointAsync("#weeks", 3);
        await Page.Mouse.MoveAsync(x, y);
        await Expect(Read).ToContainTextAsync("You 17,441");
        await Page.EvaluateAsync("document.querySelector('#more').click()");
        await Expect(Read).ToContainTextAsync("You 17,541");
        await Expect(Read).ToBeVisibleAsync();
        await Expect(Weeks.Locator(".plot")).ToHaveAttributeAsync("aria-valuetext", "23 Sep, You 17,541");
        await Expect(theirs).ToBeHiddenAsync();

        await Weeks.Locator("[data-how]").ClickAsync();
        await Page.Locator(".piu-help:popover-open [data-turn]").ClickAsync();
        await PressAsync("more");
        await Expect(Weeks.Locator(".numbers tbody tr").First).ToContainTextAsync("17,937");
        await Expect(Weeks.Locator(".numbers")).ToBeVisibleAsync();

        await Weeks.Locator(".back").ClickAsync();
        await Weeks.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "You", Exact = true }).ClickAsync();
        await Expect(Weeks.Locator(".keys > button[aria-pressed=true]")).ToHaveCountAsync(2);
        await Expect(theirs).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALineIsGoneExactlyWhenItsKeySaysSo(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);
        var (yours, theirs) = (Weeks.Locator("path.line[data-s='1']"), Weeks.Locator("path.line[data-s='2']"));
        var (yourKey, theirKey) = (Weeks.Locator(".keys > button[data-s='1']"), Weeks.Locator(".keys > button[data-s='2']"));
        await theirKey.ClickAsync();
        await Expect(theirs).ToBeHiddenAsync();

        foreach (var what in new[] { "anew", "few" })
        {
            await PressAsync(what);
            await Expect(theirKey).ToHaveCountAsync(0);
            await PressAsync(what);
            await Expect(theirKey).ToHaveAttributeAsync("aria-pressed", "false");
            await Expect(Weeks.Locator(".plot")).ToHaveAttributeAsync("aria-valuetext", "14 Oct, You 17,737");
            await Expect(theirs).ToBeHiddenAsync();
            await Expect(yours.First).ToBeVisibleAsync();
        }

        await theirKey.ClickAsync();
        await yourKey.ClickAsync();
        await Expect(theirs).ToBeVisibleAsync();
        await Expect(yours.First).ToBeHiddenAsync();
        await PressAsync("alone");
        await Expect(theirs).ToHaveCountAsync(0);
        await Expect(yourKey).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(yours.First).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachOfTwelveLinesCanGoAndOneThatIsOffAtFirstIsNotThere(Engine engine)
    {
        await OpenAsync("Graphs", engine);
        var keys = Page.Locator("#many .keys > button");
        await Expect(keys).ToHaveCountAsync(12);
        await Expect(Page.Locator("#many path.line:visible")).ToHaveCountAsync(12);

        for (var at = 0; at < 12; at++)
        {
            var line = Page.Locator($"#many path.line[data-s='{at + 1}']");
            var isThere = at != 1;
            await Expect(line).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = isThere });
            await keys.Nth(at).ClickAsync();
            await Expect(line).ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Visible = !isThere });
            await Expect(keys.Nth(at)).ToHaveAttributeAsync("aria-pressed", isThere ? "false" : "true");
        }

        await Expect(Page.Locator("#many path.line:visible")).ToHaveCountAsync(2);
    }

    [Theory]
    [Trait("Verifies", "LIB-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachBarOfAYearIsThereOnAPhoneToo(Engine engine)
    {
        await OpenAsync("Graphs", engine, phone: true);

        var widths = await Page.Locator("#year .col > .fill").EvaluateAllAsync<double[]>("bars => bars.map(bar => bar.getBoundingClientRect().width)");

        Assert.Equal(365, widths.Length);
        Assert.All(widths, width => Assert.InRange(width, .99, 3));
    }

    [Theory]
    [Trait("Verifies", "LIB-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ABarIsPressedAndTheArrowsGoToTheNextOne(Engine engine)
    {
        await OpenAsync("LiveGraphs", engine);
        var bar = Page.Locator("#pick button.col");

        await bar.Nth(1).ClickAsync();
        await Expect(Box("picked")).ToHaveTextAsync("21");
        await Expect(bar.Nth(1)).ToHaveAttributeAsync("aria-pressed", "true");

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(bar.Nth(2)).ToBeFocusedAsync();
        await Expect(Page.Locator("#pick .read")).ToHaveTextAsync("Level 2212");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("picked")).ToHaveTextAsync("22");
        await Page.Keyboard.PressAsync("End");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(bar.Nth(3)).ToBeFocusedAsync();
    }

    private async Task<(float X, float Y)> PointAsync(string card, int at)
    {
        var spot = await Page.EvaluateAsync<float[]>("""
            ([card, at]) => {
              const stop = document.querySelectorAll(`${card} .plot [data-stop]`)[at]; stop.closest('.piu-graphcard').scrollIntoView({ block: 'center', behavior: 'instant' });
              const { left, top, width, height } = stop.getBoundingClientRect(); return [left + width / 2, top + height / 2];
            }
            """, new object[] { card, at });
        return (spot[0], spot[1]);
    }
}
