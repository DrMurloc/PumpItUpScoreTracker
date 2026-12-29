using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class LevelsTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string LevelsScript = "levels.";
    private const int Steps = 8;

    private const string IsLaid = "() => { return document.querySelector('#map [data-go]')?.dataset.lit !== undefined; }";

    private const string WhatIsLit = "() => [...document.querySelectorAll('#map .bar[aria-pressed=true]')].map(bar => bar.parentElement.dataset.folder).join(' ')";

    private const string WhatIsInView = """
        () => { const strip = document.querySelector('#map .strip').getBoundingClientRect(); return [...document.querySelectorAll('#map .strip .spine > span')].filter(cell => { const at = cell.getBoundingClientRect(); return at.left > strip.left - 2 && at.right < strip.right + 2; }).map(cell => +cell.textContent); }
        """;

    private ILocator Map => Box("map");

    private ILocator Heard => Box("heard");

    private ILocator Count => Map.Locator(".count");

    private ILocator Reading => Map.Locator(".reading > b");

    [Theory]
    [Trait("Verifies", "CHOOSE-002")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task AStrokeFrom20To22LightsThemAndThePageHearsOfItOnceWhenItLifts(Engine engine, bool phone)
    {
        await OpenLevelsAsync("LiveLevels", engine, phone);
        await using var hand = await Hand.OfAsync(Page, engine, phone);

        await StrokeAsync(hand, "s20", "s22");
        await TicksAsync(2);

        Assert.Equal("s20 s21 s22 d21", await LitAsync());
        await Expect(Count).ToHaveTextAsync("586 charts");
        await Expect(Reading).ToHaveTextAsync("S20 to S22");
        await Expect(Heard).ToHaveTextAsync("");
        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("S20 S21 S22 D21");
        await TicksAsync(1);
        await Expect(Heard).ToHaveTextAsync("S20 S21 S22 D21");
        Assert.Equal("s20 s21 s22 d21", await LitAsync());
        await Expect(Reading).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARedrawWithOtherNumbersInTheMiddleOfAStrokeTakesNothingBackFromUnderTheFinger(Engine engine)
    {
        await OpenLevelsAsync("LiveLevels", engine);
        await using var hand = await Hand.OfAsync(Page, engine, phone: false);

        await StrokeAsync(hand, "s20", "s22");
        await Page.EvaluateAsync("document.getElementById('elsewhere').click()");
        await Expect(Map.Locator("[data-folder=s20] .n")).ToHaveTextAsync("134");

        Assert.Equal("s20 s21 s22 d4 d5 d6", await LitAsync());
        await Expect(Count).ToHaveTextAsync("419 charts");
        await MoveToAsync(hand, "s23");
        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("S20 S21 S22 S23 D4 D5 D6");
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-002")]
    public async Task AFingerThatMovesUpScrollsThePageAndPicksNothing()
    {
        await OpenLevelsAsync("LiveLevels", Engine.Chrome, phone: true);
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        var (x, y) = await AtAsync("s16");

        await hand.DownAsync(x, y);
        for (var step = 1; step <= 10; step++) await hand.MoveAsync(x + step, y - 20 * step);
        await hand.UpAsync();

        await Page.WaitForFunctionAsync("scrollY > 100");
        await TicksAsync(1);
        await Expect(Heard).ToHaveTextAsync("");
        Assert.Equal("s15 s16 s17 s18 d21", await LitAsync());
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EscapeBreaksAStrokeOffAndTheClickThatEndsItIsNoPress(Engine engine)
    {
        await OpenLevelsAsync("LiveLevels", engine);
        await using var hand = await Hand.OfAsync(Page, engine, phone: false);

        await StrokeAsync(hand, "s20", "s23");
        Assert.Equal("s20 s21 s22 s23 d21", await LitAsync());
        await Page.Keyboard.PressAsync("Escape");
        Assert.Equal("s15 s16 s17 s18 d21", await LitAsync());
        await MoveToAsync(hand, "s24");
        await hand.UpAsync();

        await TicksAsync(1);
        await Expect(Heard).ToHaveTextAsync("");
        Assert.Equal("s15 s16 s17 s18 d21", await LitAsync());
        await Bar("s19").ClickAsync();
        await Expect(Heard).ToHaveTextAsync("S15 S16 S17 S18 S19 D21");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task HeldPastTheLastLevelInViewMoreLevelsComeAlong(Engine engine)
    {
        await OpenLevelsAsync("LiveSuggested", engine, phone: true);
        await using var hand = await Hand.OfAsync(Page, engine, phone: true);
        var last = (await InViewAsync())[^1];
        var strip = (await Map.Locator(".strip").BoundingBoxAsync())!;
        var (_, y) = await AtAsync("s18");

        await StrokeAsync(hand, "s18", "s19");
        await hand.MoveAsync(strip.X + strip.Width + 20, y);
        await Page.WaitForFunctionAsync("last => document.querySelector(`#map [data-folder=s${last + 3}] > .bar`).getAttribute('aria-pressed') === 'true'", last);
        await hand.UpAsync();

        await Expect(Heard).ToHaveTextAsync(new Regex($"^S18 S19 .*S{last + 3}"));
        Assert.True((await InViewAsync())[^1] >= last + 3);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-002")]
    public async Task TheTapRightAfterAStrokeCountsWhereverItLands()
    {
        await OpenLevelsAsync("LiveLevels", Engine.Chrome, phone: true);
        await using var hand = await Hand.OfAsync(Page, Engine.Chrome, phone: true);
        var draw = (await Box("draw").BoundingBoxAsync())!;

        await StrokeAsync(hand, "s15", "s18");
        await hand.UpAsync();
        await hand.DownAsync(draw.X + 20, draw.Y + 20);
        await hand.UpAsync();
        await Expect(Box("drawn")).ToHaveTextAsync("1");

        await StrokeAsync(hand, "s15", "s16");
        await hand.UpAsync();
        var (x, y) = await AtAsync("s18");
        await hand.DownAsync(x, y);
        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("S15 S16 D21 | S15 S16 S18 D21");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-003")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressChangesOneThingAndSomethingStaysLit(Engine engine)
    {
        await OpenLevelsAsync("LiveSuggested", engine);

        await PressAndExpectAsync(Bar("s20"), "s20");
        await PressAndExpectAsync(Bar("s20"), "s20");
        await PressAndExpectAsync(Bar("s23"), "s20 s21 s22 s23", KeyboardModifier.Shift);
        await PressAndExpectAsync(Name("d"), "s20 s21 s22 s23 d20 d21 d22 d23");
        await PressAndExpectAsync(Level(21), "s20 s22 s23 d20 d22 d23");
        await PressAndExpectAsync(Bar("d20"), "s20 s22 s23 d22 d23");
        await PressAndExpectAsync(Level(20), "s20 s22 s23 d20 d22 d23");
        await PressAndExpectAsync(Level(20), "s22 s23 d22 d23");
        await PressAndExpectAsync(Name("s"), "d22 d23");
        await PressAndExpectAsync(Name("d"), "d22 d23");
        await PressAndExpectAsync(Map.Locator(".coop > .name"), "d22 d23 coop2 coop3 coop4 coop5");
        await PressAndExpectAsync(Name("d"), "coop2 coop3 coop4 coop5");
        await PressAndExpectAsync(Map.Locator("[data-players='3']"), "coop2 coop4 coop5");
        await PressAndExpectAsync(Name("s"), "s20 s21 s22 coop2 coop4 coop5");
        await TicksAsync(1);
        Assert.Equal("s20 s21 s22 coop2 coop4 coop5", await LitAsync());
        await Expect(Heard).ToHaveTextAsync(new Regex(@"S20 S21 S22 (CoOp\d ?){3}$", RegexOptions.IgnoreCase));
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-004")]
    [InlineData(Engine.Chrome, "LiveSuggested")]
    [InlineData(Engine.Chrome, "LiveNoneAskedFor")]
    [InlineData(Engine.Safari, "LiveSuggested")]
    [InlineData(Engine.Safari, "LiveNoneAskedFor")]
    public async Task LevelsNobodyChoseMakeWayInEveryRow(Engine engine, string page)
    {
        await OpenLevelsAsync(page, engine);
        await using var hand = await Hand.OfAsync(Page, engine, phone: false);

        await StrokeAsync(hand, "d20", "d21");

        Assert.Equal("d20 d21", await LitAsync());
        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("D20 D21");
        await PressAndExpectAsync(Bar("s20"), "s20 d20 d21");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-004")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASecondPressBeforeTheServerHasHeardOfTheFirstAddsToIt(Engine engine)
    {
        await OpenLevelsAsync("LiveSuggested", engine);
        Line.Hold();

        await Bar("s20").ClickAsync();
        await Bar("s21").ClickAsync();
        Assert.Equal("s20 s21", await LitAsync());
        Line.LetGo();

        await Expect(Heard).ToHaveTextAsync("S20 | S20 S21");
        Assert.Equal("s20 s21", await LitAsync());
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APickThePageDoesNotTakeGoesBack(Engine engine)
    {
        await OpenLevelsAsync("LiveStubborn", engine);

        await Bar("s20").ClickAsync();

        await Expect(Heard).ToHaveTextAsync("S15 S16 S17 S18 S20 D21");
        await Page.WaitForFunctionAsync($"({WhatIsLit})() === 's15 s16 s17 s18 d21'");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItOpensOnWhatIsLitAndAnArrowSaysWhatIsOutOfSight(Engine engine)
    {
        await OpenLevelsAsync("LiveLevels", engine, phone: true);
        var view = await InViewAsync();
        Assert.True(view[0] <= 15 && view[^1] >= 21, string.Join(' ', view));
        await Expect(Arrow(-4)).ToHaveAttributeAsync("data-lit", "");

        for (var press = 0; press < 2; press++)
        {
            await Arrow(4).ClickAsync();
            await StandsAsync();
        }

        await Expect(Arrow(-4)).ToHaveAttributeAsync("data-lit", "s d");
        await Expect(Arrow(4)).ToHaveAttributeAsync("data-lit", "");
        await PressAsync("elsewhere");
        await Page.WaitForFunctionAsync($"({WhatIsLit})() === 'd4 d5 d6'");
        await StandsAsync();
        view = await InViewAsync();
        Assert.True(view[0] <= 4 && view[^1] >= 6, string.Join(' ', view));
        await Expect(Arrow(-4)).ToBeDisabledAsync();
        await Expect(Arrow(4)).ToHaveAttributeAsync("data-lit", "");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-005")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneCoOpTurnsTheMapOverAndTheRowOnTheOtherSideIsMarked(Engine engine)
    {
        const string hasMark = "name => getComputedStyle(name, '::after').content !== 'none'";
        await OpenLevelsAsync("LiveSuggested", engine, phone: true);
        Assert.False(await Name("s").EvaluateAsync<bool>(hasMark));

        await Name("coop").ClickAsync();

        await Expect(Bar("coop2")).ToBeVisibleAsync();
        await Expect(Bar("s16")).ToBeHiddenAsync();
        Assert.True(await Name("s").EvaluateAsync<bool>(hasMark));
        Assert.False(await Name("d").EvaluateAsync<bool>(hasMark));
        await TicksAsync(1);
        await Expect(Heard).ToHaveTextAsync("");
        await Name("d").ClickAsync();
        await Expect(Bar("s16")).ToBeVisibleAsync();
        await Expect(Bar("coop2")).ToBeHiddenAsync();
        await Expect(Heard).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneRowIsStrokedOnItsNumbersTooAndSaysOverTheThumbWhatItLights(Engine engine)
    {
        await OpenLevelsAsync("LiveSlim", engine, phone: true);
        await using var hand = await Hand.OfAsync(Page, engine, phone: true);
        await Expect(Map.Locator(".bar .n:visible, .name:visible, [data-row=d].lane:visible")).ToHaveCountAsync(0);
        await Expect(Count).ToBeHiddenAsync();
        var numbers = (await Map.Locator(".strip .spine").BoundingBoxAsync())!;
        var y = numbers.Y + numbers.Height / 2;
        var (from, to) = ((await AtAsync("s16")).X, (await AtAsync("s18")).X);

        await hand.DownAsync(from, y);
        for (var step = 1; step <= Steps; step++) await hand.MoveAsync(from + (to - from) * step / Steps, y);

        await Expect(Reading).ToHaveTextAsync("S16 to S18");
        await Expect(Count).ToHaveTextAsync("630 charts");
        var says = (await Map.Locator(".says").BoundingBoxAsync())!;
        Assert.True(says.Y + says.Height < (await Map.BoundingBoxAsync())!.Y, "what it lights is under the thumb");
        await hand.UpAsync();
        await Expect(Heard).ToHaveTextAsync("S16 S17 S18");
        await Expect(Count).ToBeHiddenAsync();
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-006")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhereThereIsADesksRoomTheWholeMapShowsWithTheSameLevelsLit(Engine engine)
    {
        await OpenLevelsAsync("LiveSlim", engine, phone: true);
        await Expect(Map.Locator(".signs")).ToBeVisibleAsync();

        await Page.SetViewportSizeAsync(900, 700);

        await Expect(Bar("d29")).ToBeVisibleAsync();
        await Expect(Map.Locator(".signs")).ToBeHiddenAsync();
        Assert.Equal(Enumerable.Range(1, 29), await InViewAsync());
        await Page.SetViewportSizeAsync(750, 740);
        await Expect(Bar("d20")).ToBeHiddenAsync();
        await Map.Locator(".signs").ClickAsync();
        await Expect(Bar("d20")).ToBeVisibleAsync();
        Assert.Equal("s15 s16 s17 s18", await LitAsync());
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-007")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task APlusOnABarMakesItsLevelComeMoreOften(Engine engine, bool phone)
    {
        await OpenLevelsAsync("LiveSuggested", engine, phone);
        await PressAndExpectAsync(Level(16), "s16");
        await PressAndExpectAsync(Bar("s17"), "s16 s17");
        await Map.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "1 each" }).ClickAsync();
        await Expect(Map.Locator(".give:visible")).ToHaveTextAsync(["1", "1"]);

        await Map.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "Odds" }).ClickAsync();
        await Expect(Map.Locator(".give")).ToHaveCountAsync(0);
        await Map.Locator("[data-folder=s17] [data-by='1']").ClickAsync();
        await Map.Locator("[data-folder=s17] [data-by='1']").ClickAsync();

        await Expect(Bar("s17").Locator(".n")).ToHaveTextAsync("75%");
        await Expect(Bar("s16").Locator(".n")).ToHaveTextAsync("25%");
        await Bar("s17").FocusAsync();
        await Page.Keyboard.PressAsync("-");
        await Expect(Bar("s17").Locator(".n")).ToHaveTextAsync("67%");
        await Map.Locator("[data-folder=s16] [data-by='-1']").ClickAsync();
        await Expect(Heard).ToHaveTextAsync("S16 | S16 S17 | S17");
        await Expect(Map.Locator(".steps")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneEachIsThereAsSoonAsTwoLevelsAreLitAndBeforeTheServerSaysSo(Engine engine)
    {
        await OpenLevelsAsync("LiveSuggested", engine);
        var each = Map.GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = "1 each" });
        Line.Hold();

        await Bar("s20").ClickAsync();
        await Expect(each).ToBeDisabledAsync();
        await Bar("s21").ClickAsync();
        await Expect(each).ToBeEnabledAsync();
        await each.ClickAsync();
        Line.LetGo();

        await Expect(Map.Locator(".give:visible")).ToHaveTextAsync(["1", "1"]);
        await Expect(Box("spread")).ToHaveTextAsync("OneEach");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-007")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAMixWithFewFoldersThereIsNothingToSpreadUntilLevelsAreAskedFor(Engine engine)
    {
        await OpenLevelsAsync("LiveFew", engine);
        await using var hand = await Hand.OfAsync(Page, engine, phone: false);
        var spreads = Map.Locator(".spread > button:disabled");
        await Expect(Map.Locator(".bar[aria-pressed=true]")).ToHaveCountAsync(20);
        await Expect(spreads).ToHaveCountAsync(2);

        await StrokeAsync(hand, "s5", "s7");
        await Expect(spreads).ToHaveCountAsync(0);
        await hand.UpAsync();

        await Expect(Heard).ToHaveTextAsync("S5 S6 S7");
        await Expect(spreads).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-008")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EachOtherGroupsNumberStandsOnceOverTheMiddleOfItsLevels(Engine engine)
    {
        await OpenLevelsAsync("LiveGroups", engine);

        await ExpectOverAsync("4", "s20");
        await Expect(Map.Locator(".other:visible")).ToHaveCountAsync(2);
        Assert.Equal("dashed dashed solid", await Page.EvaluateAsync<string>("() => ['s18', 's26', 's16'].map(folder => getComputedStyle(document.querySelector(`#map [data-folder=${folder}] .box`), '::after').borderTopStyle).join(' ')"));
        await PressAndExpectAsync(Bar("s18"), "s18 d21 d22 d23");
        Assert.Equal("solid", await Page.EvaluateAsync<string>("() => getComputedStyle(document.querySelector('#map [data-folder=s18] .box'), '::after').borderTopStyle"));
        await ExpectOverAsync("4", "s20", "s21");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheArrowsGoFromFolderToFolderAndSpacePresses(Engine engine)
    {
        await OpenLevelsAsync("LiveSuggested", engine);
        await Bar("s15").FocusAsync();

        foreach (var (key, folder) in new[] { ("ArrowRight", "s16"), ("ArrowDown", "d16"), ("ArrowLeft", "d15"), ("Home", "d4"), ("ArrowLeft", "d4"), ("ArrowUp", "s4"), ("End", "s26"), ("ArrowDown", "d26"), ("End", "d29"), ("ArrowDown", "coop5"), ("ArrowUp", "d5"), ("ArrowUp", "s5"), ("ArrowUp", "s5"), ("Home", "s1"), ("ArrowDown", "d4") })
        {
            await Page.Keyboard.PressAsync(key);
            Assert.Equal(folder, await FocusedAsync());
        }

        await Expect(Map.Locator(".bar[tabindex='0']")).ToHaveCountAsync(1);
        await Page.Keyboard.PressAsync("Space");
        await Expect(Heard).ToHaveTextAsync("D4");
        Assert.Equal("d4", await FocusedAsync());
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ShiftWithTheArrowsIsAStrokeThatEndsWhenShiftIsLetGo(Engine engine)
    {
        await OpenLevelsAsync("LiveLevels", engine);
        await Bar("s20").FocusAsync();

        await Page.Keyboard.DownAsync("Shift");
        await Page.Keyboard.PressAsync("ArrowRight");
        await Page.Keyboard.PressAsync("ArrowRight");
        await TicksAsync(1);
        Assert.Equal("s20 s21 s22 d21", await LitAsync());
        await Expect(Heard).ToHaveTextAsync("");
        await Page.Keyboard.UpAsync("Shift");
        await Expect(Heard).ToHaveTextAsync("S20 S21 S22 D21");

        await Page.Keyboard.DownAsync("Shift");
        await Page.Keyboard.PressAsync("End");
        Assert.Equal("s20 s21 s22 s23 s24 s25 s26 d21", await LitAsync());
        await Page.Keyboard.PressAsync("Escape");
        Assert.Equal("s20 s21 s22 d21", await LitAsync());
        await Page.Keyboard.UpAsync("Shift");
        await TicksAsync(1);
        await Expect(Heard).ToHaveTextAsync("S20 S21 S22 D21");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-009")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheBarsAreOneStopOfTheTabKeyAndTypeANumberOfCards(Engine engine)
    {
        await OpenLevelsAsync("LiveLevels", engine);
        await Map.Locator(".spread > button").Last.FocusAsync();
        var stops = new List<string>();
        for (var press = 0; press < 5; press++)
        {
            await Page.Keyboard.PressAsync("Tab");
            stops.Add(await FocusedAsync());
        }

        Assert.Equal(["Singles", "Doubles", "s15", "Co-op", "Draw"], stops);
        await Bar("s15").FocusAsync();
        await Page.Keyboard.TypeAsync("12");
        await Expect(Box("cards")).ToHaveTextAsync("12");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Box("drawn")).ToHaveTextAsync("1");
        await Expect(Heard).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-010")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AMouseThatRestsOnABarBringsUpHowManyAreLeftOutAndByWhat(Engine engine)
    {
        await OpenLevelsAsync("LiveArcade", engine);
        var box = Map.Locator(".peek");

        await Bar("d21").HoverAsync();

        await Expect(box).ToBeVisibleAsync();
        await Expect(box.Locator("b:visible")).ToHaveTextAsync("121 charts");
        await Expect(box.Locator("small:visible")).ToHaveTextAsync("16 of 137 left out: Arcade only");
        Assert.True((await box.BoundingBoxAsync())!.Y > (await Bar("d21").Locator(".box").BoundingBoxAsync())!.Y, "it lies over the bar");
        await Page.Mouse.MoveAsync(5, 5);
        await Expect(box).ToBeHiddenAsync();
        await Bar("s14").FocusAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(box.Locator("b:visible")).ToHaveTextAsync("135 charts");
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-010")]
    public async Task OnAPhoneNothingOpensOverTheBars()
    {
        await OpenLevelsAsync("LiveArcade", Engine.Chrome, phone: true);

        await Bar("d21").HoverAsync();
        await Page.WaitForFunctionAsync("!document.querySelector('#map .peek').hidden");

        await Expect(Map.Locator(".peek")).ToBeHiddenAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutALineAStrokePicksNothingAndTheArrowsStillLeadOn(Engine engine)
    {
        await OpenLevelsAsync("LiveLevels", engine, phone: true);
        await using var hand = await Hand.OfAsync(Page, engine, phone: true);
        await LoseTheLineAsync();

        await StrokeAsync(hand, "s16", "s17");
        await hand.UpAsync();

        Assert.Equal("s15 s16 s17 s18 d21", await LitAsync());
        var before = (await InViewAsync())[0];
        await Arrow(4).ClickAsync();
        await StandsAsync();
        Assert.True((await InViewAsync())[0] > before);
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItsScriptComesOnlyWhereAMapIsAndOnlyOnce(Engine engine)
    {
        var scripts = new List<string>();
        await OpenAsync("Lights", engine, before: page =>
        {
            page.Request += (_, request) => { if (request.Url.Contains(LevelsScript, StringComparison.Ordinal) && request.ResourceType == "script") scripts.Add(request.Url); };
            return Task.CompletedTask;
        });
        await FramesAsync(5);
        Assert.Empty(scripts);

        await Page.GotoAsync("/Lab/LiveLevels");
        await Page.WaitForFunctionAsync(IsLaid);
        await Page.EvaluateAsync("() => { const again = document.getElementById('map').cloneNode(true); again.id = 'again'; document.querySelector('main').append(again); }");
        await FramesAsync(5);
        Assert.Single(scripts);
    }

    private async Task OpenLevelsAsync(string what, Engine engine, bool phone = false)
    {
        await OpenAsync(what, engine, phone);
        await Page.WaitForFunctionAsync(IsLaid);
        await StandsAsync();
    }

    private Task StandsAsync() => Map.Locator(".strip").EvaluateAsync("async strip => { let was; do { was = strip.scrollLeft; for (let frame = 0; frame < 6; frame++) await new Promise(requestAnimationFrame); } while (strip.scrollLeft !== was); }").WaitAsync(LongerThanItEverTakes);

    private ILocator Bar(string folder) => Map.Locator($"[data-folder={folder}] > .bar");

    private ILocator Name(string row) => Map.Locator($".field > .name[data-row={row}]");

    private ILocator Level(int level) => Map.Locator($".strip [data-level='{level}']");

    private ILocator Arrow(int by) => Map.Locator($"[data-go='{by}']");

    private Task<string> LitAsync() => Page.EvaluateAsync<string>(WhatIsLit);

    private Task<int[]> InViewAsync() => Page.EvaluateAsync<int[]>(WhatIsInView);

    private Task<string> FocusedAsync() => Page.EvaluateAsync<string>("() => { const at = document.activeElement; return at.parentElement.dataset.folder ?? at.querySelector('span:last-child')?.textContent.replace('LevelMap: ', '') ?? at.textContent; }");

    private async Task<(float X, float Y)> AtAsync(string folder)
    {
        var box = (await Bar(folder).BoundingBoxAsync())!;
        return (box.X + box.Width / 2, box.Y + box.Height / 2);
    }

    private async Task MoveToAsync(Hand hand, string folder)
    {
        var (x, y) = await AtAsync(folder);
        await hand.MoveAsync(x, y);
    }

    private async Task StrokeAsync(Hand hand, string from, string to)
    {
        var ((x, y), (toX, _)) = (await AtAsync(from), await AtAsync(to));
        await hand.DownAsync(x, y);
        for (var step = 1; step <= Steps; step++) await hand.MoveAsync(x + (toX - x) * step / Steps, y);
    }

    private async Task PressAndExpectAsync(ILocator what, string lit, KeyboardModifier? held = null)
    {
        await what.ClickAsync(new LocatorClickOptions { Modifiers = held is { } key ? [key] : [] });
        Assert.Equal(lit, await LitAsync());
    }

    private async Task ExpectOverAsync(string cards, params string[] folders)
    {
        var number = (await Map.Locator(".other:visible").Filter(new LocatorFilterOptions { HasText = cards }).BoundingBoxAsync())!;
        var middle = 0f;
        foreach (var folder in folders) middle += (await AtAsync(folder)).X / folders.Length;
        Assert.InRange(number.X + number.Width / 2, middle - 2, middle + 2);
    }
}
