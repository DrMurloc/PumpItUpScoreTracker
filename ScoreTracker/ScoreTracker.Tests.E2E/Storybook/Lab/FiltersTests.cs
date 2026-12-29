using System.Text.RegularExpressions;
using Microsoft.Playwright;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class FiltersTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string FiltersScript = "filters.";
    private const float TwelveASecond = 1000f / 12;
    private const string ItsClockStandsStill = "window.passed = 0; performance.now = () => passed; Object.defineProperty(Event.prototype, 'timeStamp', { get: () => passed });";

    private static readonly TimeSpan HalfOfASlowLine = TimeSpan.FromMilliseconds(150);

    private ILocator Field => Box("field");

    private ILocator Text => Field.Locator("textarea");

    private ILocator Count => Field.Locator(".f-count:not([data-late])");

    private ILocator List => Field.Locator(".f-list:not([data-late])");

    private ILocator Lit => List.Locator(".f-row[aria-selected=true]");

    private ILocator Wrong => Field.Locator(".f-wrong:not([data-late] *)");

    private ILocator Heard => Box("heard");

    private ILocator Runs => Box("runs");

    [Theory]
    [Trait("Verifies", "CHOOSE-012")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALetterShowsInTheColorOfItsWordBeforeTheServerHasSeenItAndWhatIsOpenIsClosedFaintly(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("song contains 'l");
        await Expect(Field.Locator(".f-ink > [data-ink=value]")).ToHaveTextAsync("'l");

        Line.Hold();
        await Page.Keyboard.TypeAsync("o");
        Assert.Equal(["song field", "contains sign", "'lo value"], await WordsAsync());
        Line.LetGo();

        await Expect(Field.Locator(".f-ahead")).ToHaveTextAsync("'");
        await Expect(Count).ToHaveTextAsync("244 charts");
        await Expect(Wrong).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-012")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TheLettersOfTheBoxStandOverTheColoredOnesWhateverTheWidth(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await PutAsync(SampleHelp.Long);
        foreach (var (width, isFolded) in phone ? new[] { (390, true), (411, true), (750, false) } : [(1280, false), (700, true), (420, true)])
        {
            await Page.SetViewportSizeAsync(width, 800);
            await FramesAsync(3);

            Assert.True(await SameShapeAsync(), $"another shape at {width}");
            Assert.True(await Field.Locator(".f-scroll").EvaluateAsync<int>("pane => pane.clientHeight") <= 98, $"more than three lines at {width}");
            await Expect(Field.Locator(".f-folded:visible")).ToHaveCountAsync(isFolded ? 1 : 0);
        }

        if (!phone) await Expect(Field.Locator(".f-folded")).ToContainTextAsync("more line");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-013")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task ASignAndThenALevelAreWrittenByTwoPressesAndTheListCoversNeitherTheFilterNorItsNumber(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await GoInAsync(phone);
        await PressRowAsync("level", phone);
        await Expect(Text).ToHaveValueAsync("level ");

        await PressRowAsync("sign =", phone);
        await Expect(Row("level S20")).ToHaveAccessibleNameAsync("S20 144 charts");
        await AssertNothingIsCoveredAsync();
        await PressRowAsync("level S20", phone);

        await Expect(Text).ToHaveValueAsync("level = S20 ");
        await Expect(Count).ToHaveTextAsync("144 charts");
        await Expect(Heard).ToHaveTextAsync("level  | level =  | level = S20 ");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EnterAndTabTakeTheRowThatIsLitAndWithNoneLitEnterRunsTheFilter(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Expect(Lit).ToHaveAttributeAsync("data-id", "level");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(Lit).ToHaveAttributeAsync("data-id", "passed");
        await Page.Keyboard.PressAsync("ArrowUp");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(Text).ToHaveValueAsync("level ");

        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(Lit).ToHaveAttributeAsync("data-id", "sign <>");
        await Page.Keyboard.PressAsync("ArrowLeft");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Text).ToHaveValueAsync("level = ");
        await Page.Keyboard.TypeAsync("S20");
        await Expect(List).ToBeVisibleAsync();
        await Expect(Lit).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Runs).ToHaveTextAsync("Enter level = S20 144");
        await Expect(List).ToBeHiddenAsync();
        await Expect(Text).ToBeFocusedAsync();
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-014")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task HalfAConditionUnderTheFootsButtonStaysWithTheCaretWhereItGoesOn(Engine engine)
    {
        await OpenFieldAsync(engine, "S20", phone: true);
        await GoInAsync(phone: true);
        await Page.Keyboard.TypeAsync(" and passed ");
        await ExpectRowAsync("sign =");

        await Foot("run").TapAsync();

        await Expect(Wrong).ToContainTextAsync("Pick what comes after passed.");
        await ExpectLaidAsync(true);
        await ExpectRowAsync("sign =");
        await Expect(Text).ToHaveValueAsync("level = S20 and passed ");
        Assert.Equal(23, await CaretAsync());
        await Expect(Runs).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task EnterRightBehindTheLastDigitRunsAllOfTheNumberHoweverLateTheServerIs(Engine engine)
    {
        await OpenFieldAsync(engine);
        Line.EachWay = HalfOfASlowLine;
        await Text.ClickAsync();

        await Page.Keyboard.TypeAsync("bpm >= 180");
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Runs).ToHaveTextAsync("Enter bpm >= 180 1680");
        await Expect(Text).ToHaveValueAsync("bpm >= 180");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task AnAnswerToATextThatIsGoneShowsNothingAndWritesNothing(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("level = S2");
        await Expect(Count).ToHaveTextAsync("33 charts");
        await Page.EvaluateAsync("""
            () => { window.asked = 0; window.seen = new Set(); const field = document.getElementById('field'); field.addEventListener('filterasked', () => { asked++; });
              const look = () => { for (const part of field.querySelectorAll('.f-count, .f-words, .f-list [aria-checked=true]')) if (part.checkVisibility()) seen.add(part.textContent); requestAnimationFrame(look); }; requestAnimationFrame(look); }
            """);

        Line.Hold();
        await TypeAndAskAsync("0", 1);
        await TypeAndAskAsync("x", 2);
        Line.LetGo();
        await Expect(Count).ToHaveTextAsync("4,940 charts");
        Assert.DoesNotContain(await Page.EvaluateAsync<string[]>("[...window.seen]"), words => words.Contains("144", StringComparison.Ordinal) || words.Contains("S20", StringComparison.Ordinal));

        await PutAsync("");
        await Page.Keyboard.TypeAsync("s20-22");
        await Expect(Count).ToHaveTextAsync("449 charts");
        var asked = await Page.EvaluateAsync<int>("window.asked");
        Line.Hold();
        await TypeAndAskAsync(" ", asked + 1);
        await TypeAndAskAsync("mkae", asked + 2);
        Line.LetGo();
        await Expect(Text).ToHaveValueAsync("level between S20-S22 mkae");
        Assert.Equal(26, await CaretAsync());

        async Task TypeAndAskAsync(string letters, int questions)
        {
            await Page.Keyboard.TypeAsync(letters);
            await Page.WaitForFunctionAsync("many => window.asked >= many", questions);
        }
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData("s20-22 ", "level between S20-S22", "Enter level between S20-S22 449", Engine.Chrome)]
    [InlineData("s20-22 ", "level between S20-S22", "Enter level between S20-S22 449", Engine.Safari)]
    [InlineData("bpm >= 180", "bpm >= 180", "Enter bpm >= 180 1680", Engine.Chrome)]
    [InlineData("bpm >= 180", "bpm >= 180", "Enter bpm >= 180 1680", Engine.Safari)]
    [InlineData("theendoftheworld", "theendoftheworld", null, Engine.Chrome)]
    [InlineData("theendoftheworld", "theendoftheworld", null, Engine.Safari)]
    public async Task TypedFastOrSlowlyItEndsTheSame(string typed, string ends, string? run, Engine engine)
    {
        await OpenFieldAsync(engine);
        foreach (var (delay, times) in new[] { (0, 1), (TwelveASecond, 2), (400, 3) })
        {
            await PutAsync("");
            await Text.ClickAsync();
            await Expect(List).ToBeVisibleAsync();

            await Page.Keyboard.TypeAsync(typed, new KeyboardTypeOptions { Delay = delay });
            await Page.Keyboard.PressAsync("Enter");

            await Expect(Text).ToHaveValueAsync(ends);
            if (run == null) await Expect(Wrong).ToContainTextAsync("There’s no theendoftheworld here.");
            await Expect(Runs).ToHaveTextAsync(run == null ? "" : string.Join(" | ", Enumerable.Repeat(run, times)));
        }
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ARowThatWasPressedBeforeTheAnswerIsTakenOnlyIfItIsStillThere(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await ExpectRowAsync("passed");

        Line.Hold();
        await Page.Keyboard.TypeAsync("p");
        await Row("passed").First.ClickAsync();
        Line.LetGo();
        await Expect(Text).ToHaveValueAsync("passed ");

        await PutAsync("");
        await Text.ClickAsync();
        await ExpectRowAsync("grade");
        Line.Hold();
        await Page.Keyboard.TypeAsync("p");
        await Row("grade").First.ClickAsync();
        Line.LetGo();
        await Expect(Row("passed").Locator("[data-typed]")).ToHaveTextAsync("p");
        await TicksAsync(2);
        await Expect(Text).ToHaveValueAsync("p");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task APressBetweenAnOldAnswerAndTheRightOneCountsUnderAThumbToo(Engine engine)
    {
        await OpenFieldAsync(engine, phone: true, before: page => page.Clock.InstallAsync());
        await GoInAsync(phone: true);
        await ExpectRowAsync("passed");
        await StopTheClockAsync();
        Line.Hold();
        await Page.Keyboard.TypeAsync("p");
        await Page.Clock.RunForAsync(31);
        await Page.Keyboard.TypeAsync("a");
        Line.LetGo();

        var before = Field.Locator(".f-list[data-was]");
        await Expect(before).ToHaveCountAsync(1);
        await before.Locator(".f-row[data-id=passed]").TapAsync();

        await Expect(Text).ToHaveValueAsync("passed ");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-016")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task TwoSkillsAreTickedWhereTheyStoodAndTheListStaysWhereItWasScrolledTo(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await GoInAsync(phone);
        await Page.Keyboard.TypeAsync("skill in (");
        await ExpectRowAsync("Twists");
        await PressRowAsync("Twists", phone);
        await Expect(Row("Twists")).ToHaveAttributeAsync("aria-checked", "true");
        await Row("Runs").ScrollIntoViewIfNeededAsync();
        await List.Locator(".f-rows").EvaluateAsync("rows => { rows.scrollTop = 60; }");
        var (stood, number) = (await Row("Runs").BoundingBoxAsync(), await Row("Drills").Locator(".f-n").InnerTextAsync());

        await PressRowAsync("Runs", phone);

        await Expect(Row("Runs")).ToHaveAttributeAsync("aria-checked", "true");
        await Expect(Row("Twists")).ToHaveAttributeAsync("aria-checked", "true");
        Assert.Equal((stood!.X, stood.Y), ((await Row("Runs").BoundingBoxAsync())!.X, (await Row("Runs").BoundingBoxAsync())!.Y));
        await Expect(Row("Drills").Locator(".f-n")).Not.ToHaveTextAsync(number);
        await Expect(Text).ToHaveValueAsync("skill in ('Twists', 'Runs'");
        await PressRowAsync("Runs", phone);
        await Expect(Text).ToHaveValueAsync("skill in ('Twists'");
        await Expect(Row("Runs")).ToHaveAttributeAsync("aria-checked", "false");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-017")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhoeverTypesOnFindsAllOfTheirLettersInTheirOrder(Engine engine)
    {
        await OpenFieldAsync(engine);
        Line.EachWay = HalfOfASlowLine;
        await Text.ClickAsync();

        await Page.Keyboard.TypeAsync("s20-22 and pas", new KeyboardTypeOptions { Delay = TwelveASecond });

        await Expect(Text).ToHaveValueAsync("level between S20-S22 and pas");
        Assert.Equal(29, await CaretAsync());
        await Page.Keyboard.TypeAsync("sed");
        await Expect(Text).ToHaveValueAsync("level between S20-S22 and passed");
        await Expect(Heard).ToContainTextAsync("| level between S20-S22 and passed");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-018")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OneStepBackTakesBackOneThingAndTheFieldDoesntWriteItAnew(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("s20-22 ");
        await Expect(Text).ToHaveValueAsync("level between S20-S22 ");
        await Field.Locator(".f-join").First.ClickAsync();
        await PressRowAsync("skill", phone: false);
        await Expect(Text).ToHaveValueAsync("level between S20-S22 and skill ");

        foreach (var before in new[] { "level between S20-S22 and ", "level between S20-S22 ", "s20-22 " })
        {
            await Page.Keyboard.PressAsync("ControlOrMeta+z");
            await Expect(Text).ToHaveValueAsync(before);
        }

        await TicksAsync(2);
        await Expect(Text).ToHaveValueAsync("s20-22 ");
        Assert.Equal(7, await CaretAsync());
        await Expect(Count).ToHaveTextAsync("449 charts");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-018")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task AMendIsSaidAndCanBeTakenBack(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await PutAsync("level = S20 and mkae = 5");

        await PressAsync(Field.Locator(".f-mend"), phone);
        await Expect(Text).ToHaveValueAsync("level = S20");
        await Expect(Field.Locator(".f-did > p")).ToHaveTextAsync("Take it out");
        await Expect(Heard).ToHaveTextAsync("level = S20");
        await PressAsync(Field.Locator(".f-did button"), phone);

        await Expect(Text).ToHaveValueAsync("level = S20 and mkae = 5");
        await Expect(Wrong).ToBeVisibleAsync();
        await ExpectLaidAsync(false);
        await Expect(Heard).ToHaveTextAsync("level = S20 | level = S20 and mkae = 5");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatIsWrongWaitsForAPauseAndShowsAtOnceOnceTheFieldIsLeft(Engine engine)
    {
        await OpenFieldAsync(engine, before: page => page.Clock.InstallAsync());
        await Text.ClickAsync();
        await ExpectRowAsync("level");
        await StopTheClockAsync();
        await Page.Keyboard.TypeAsync("level = S20 and mkae = 5");
        await Page.Clock.RunForAsync(31);
        await Expect(Field.Locator(".f-line")).ToHaveAttributeAsync("data-dim", "");
        await Page.Clock.RunForAsync(500);
        await Expect(Wrong).ToBeHiddenAsync();
        await Expect(Field.Locator(".f-words")).ToHaveTextAsync("Level: S20");

        await Box("after").ClickAsync();
        await Page.Clock.RunForAsync(1);

        await Expect(Wrong).ToBeVisibleAsync();
        await Expect(Wrong).ToContainTextAsync("There’s no mkae here.");
        await Expect(Field.Locator(".f-ink > [data-wrong]")).ToHaveTextAsync("mkae");
        Assert.Contains("wavy", await Field.Locator(".f-ink > [data-wrong]").EvaluateAsync<string>("word => getComputedStyle(word).textDecorationStyle + getComputedStyle(word).textDecoration"), StringComparison.Ordinal);
        await Expect(Field.Locator(".f-mend")).ToHaveTextAsync("Take it out144");
        await Expect(Text).ToHaveValueAsync("level = S20 and mkae = 5");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-019")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItComesAfterSixTenthsOfASecondToWhoeverStaysInTheField(Engine engine)
    {
        await OpenFieldAsync(engine, before: page => page.Clock.InstallAsync());
        await Text.ClickAsync();
        await ExpectRowAsync("level");
        await StopTheClockAsync();
        await Page.Keyboard.TypeAsync("mkae");
        await Page.Clock.RunForAsync(31);
        await Expect(Field.Locator(".f-line")).ToHaveAttributeAsync("data-dim", "");
        await Page.EvaluateAsync("() => { }");

        await Page.Clock.RunForAsync(599);
        await Expect(Wrong).ToBeHiddenAsync();
        await Page.Clock.RunForAsync(1);
        await Expect(Wrong).ToBeVisibleAsync();
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-020")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task APressOnS20ShowsWhatElseCanStandThereAndS21TakesItsPlace(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await PutAsync("level = S20 and passed = false");
        await GoInAsync(phone);

        await PressWordAsync("S20", phone);
        await Expect(Field.Locator(".f-ink > [data-pressed]")).ToHaveTextAsync("S20");
        await Expect(List.Locator(".f-part[aria-pressed=true]")).ToHaveTextAsync("S20");
        await PressRowAsync("level S21", phone);

        await Expect(Text).ToHaveValueAsync("level = S21 and passed = false");
        await Expect(Count).ToHaveTextAsync("14 charts");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-020")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ThePressThatOpensItOnAPhoneAsksWhatCanComeNextWhereverItLandsAndSoDoesOneBesideTheWords(Engine engine)
    {
        await OpenFieldAsync(engine, phone: true);
        await PutAsync("level = S20 and passed = false");

        await PressWordAsync("S20", phone: true);
        await ExpectRowAsync("and");
        await Expect(List.Locator(".f-part")).ToHaveCountAsync(0);
        await HalfASecondLaterAsync();
        await PressWordAsync("S20", phone: true);
        await ExpectRowAsync("level S20");
        await HalfASecondLaterAsync();
        var box = (await Text.BoundingBoxAsync())!;
        await Page.Touchscreen.TapAsync(box.X + box.Width - 30, box.Y + 20);

        await ExpectRowAsync("and");
        await PressRowAsync("and", phone: true);
        await Expect(Text).ToHaveValueAsync("level = S20 and passed = false and ");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-021")]
    [InlineData(Engine.Chrome, 390, 844)]
    [InlineData(Engine.Chrome, 750, 740)]
    [InlineData(Engine.Safari, 390, 844)]
    [InlineData(Engine.Safari, 750, 740)]
    public async Task UnderAThumbItLiesOverThePageWithNothingBehindTheKeyboard(Engine engine, int width, int height)
    {
        const int keyboard = 336;
        await OpenFieldAsync(engine, "Map", phone: true);
        await Page.SetViewportSizeAsync(width, height);
        await PutAsync("level between S20-S22 and ");
        await GoInAsync(phone: true);
        await ExpectRowAsync("level");

        await Page.EvaluateAsync("keyboard => { const high = innerHeight - keyboard; Object.defineProperty(visualViewport, 'height', { get: () => high }); visualViewport.dispatchEvent(new Event('resize')); }", keyboard);
        await StillAsync(Field.Locator(".frame"));

        var parts = new List<(string What, LocatorBoundingBoxResult At)>();
        foreach (var part in new[] { ".f-field", ".f-count", ".f-words", "#along", ".f-list", ".f-bar" }) parts.Add((part, (await Field.Locator(part).First.BoundingBoxAsync())!));
        foreach (var (above, below) in parts.Where(part => part.What != ".f-words").Zip(parts.Where(part => part.What != ".f-words").Skip(1)))
            Assert.True(above.At.Y + above.At.Height <= below.At.Y + 1, $"{above.What} reaches into {below.What}");
        Assert.Equal((0f, 0f), (parts[0].At.X, parts[0].At.Y));
        Assert.InRange(parts[^1].At.Y + parts[^1].At.Height, height - keyboard - 1, height - keyboard + 1);
        await Expect(Foot("close")).ToBeInViewportAsync();
        await Expect(Foot("undo")).ToBeInViewportAsync();
        await Expect(Foot("run")).ToHaveTextAsync("Show 449 charts");
        await Expect(Text).ToBeFocusedAsync();
        foreach (var button in await Field.Locator(".f-bar button, .f-row").AllAsync()) Assert.InRange((await button.BoundingBoxAsync())!.Height, 44, 400);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-021")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ASecondPressLandsOnNothingThatHasJustComeUpButTheFilterItself(Engine engine)
    {
        const string filter = "level = S20 and passed = false";
        await OpenFieldAsync(engine, phone: true);
        await PutAsync(filter);
        await Text.TapAsync();
        await ExpectRowAsync("and");
        await StillAsync(Field.Locator(".frame"));

        await PassAsync(333);
        await Foot("run").TapAsync();
        await Foot("close").TapAsync();
        await PassAsync(166);
        await Row("and").TapAsync();
        await TicksAsync(1);
        await ExpectLaidAsync(true);
        await Expect(Text).ToHaveValueAsync(filter);
        await Expect(Runs).ToHaveTextAsync("");

        await PressWordAsync("S20", phone: true);
        await ExpectRowAsync("level S21");
        await HalfASecondLaterAsync();
        await Foot("run").TapAsync();
        await Expect(Runs).ToHaveTextAsync($"Enter {filter} 0");
        await ExpectLaidAsync(false);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-022")]
    [InlineData("Back", Engine.Chrome)]
    [InlineData("Close", Engine.Chrome)]
    [InlineData("Escape", Engine.Chrome)]
    [InlineData("Back", Engine.Safari)]
    [InlineData("Close", Engine.Safari)]
    [InlineData("Escape", Engine.Safari)]
    public async Task WhoeverLeavesInTheMiddleOfAConditionTakesAlongWhatIsFinished(string way, Engine engine)
    {
        await OpenFieldAsync(engine, "S20", phone: true, before: FromAnotherPageAsync);
        await GoInAsync(phone: true);
        await Page.Keyboard.TypeAsync(" and passed");
        await HalfASecondLaterAsync();

        await (way switch
        {
            "Back" => BackAsync(),
            "Close" => Foot("close").TapAsync(),
            _ => Page.Keyboard.PressAsync("Escape")
        });

        await ExpectLaidAsync(false);
        await Expect(Text).ToHaveValueAsync("level = S20");
        await Expect(Wrong).ToHaveCountAsync(0);
        Assert.EndsWith("/Lab/LiveFiltersS20", Page.Url, StringComparison.Ordinal);
        await Expect(Heard).ToHaveTextAsync(new Regex(@"level = S20 and passed \| level = S20$"));
        await Expect(Runs).ToHaveTextAsync("");
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-022")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnADeskEscapeClosesTheListAloneAndANumberAtTheEndCountsForWhoeverLeaves(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("level = S20 and passed ");
        await ExpectRowAsync("sign =");

        await Page.Keyboard.PressAsync("Escape");
        await Expect(List).ToBeHiddenAsync();
        await Expect(Text).ToBeFocusedAsync();
        await Expect(Text).ToHaveValueAsync("level = S20 and passed ");
        await Box("after").ClickAsync();
        await Expect(Wrong).ToContainTextAsync("Pick what comes after passed.");
        await Expect(Text).ToHaveValueAsync("level = S20 and passed ");
        await Expect(Runs).ToHaveTextAsync("Left level = S20 144");

        await PutAsync("");
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("bpm >= 180");
        await Box("after").ClickAsync();
        await Expect(Runs).ToHaveTextAsync("Left level = S20 144 | Left bpm >= 180 1680");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-023")]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task ASignFromTheListOfAllFieldsAddsAConditionToTheFilter(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await GoInAsync(phone);
        await Page.Keyboard.TypeAsync("level = S20 and xy");
        await PressRowAsync("all", phone);
        await Expect(Field.Locator(".f-fields input")).ToHaveValueAsync("xy");
        await Field.Locator(".f-fields input").FillAsync("bpm");
        await Expect(Field.Locator(".f-fact")).ToHaveCountAsync(4);
        await PressAsync(Field.Locator(phone ? ".f-back button" : ".f-shut button"), phone);
        await Expect(Text).ToHaveValueAsync("level = S20 and xy");
        await Expect(Text).ToBeFocusedAsync();

        await PutAsync("level = S20");
        await GoInAsync(phone);
        await Page.Keyboard.TypeAsync(" and ");
        await PressRowAsync("all", phone);
        await PressAsync(Field.Locator("[data-goes-to=Song]"), phone);
        await PressAsync(Field.Locator(".f-opens", new LocatorLocatorOptions { HasText = "Every speed the song reaches" }), phone);
        await Expect(Field.Locator(".f-have")).ToContainTextAsync("4,903 of 4,940 charts have one.");
        await PressAsync(Field.Locator(".f-give [data-id='sign >=']"), phone);

        await Expect(Text).ToHaveValueAsync("level = S20 and bpm >= ");
        await Expect(Field.Locator(".f-fields")).ToHaveCountAsync(0);
        await ExpectRowAsync("bpm 130");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-023")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task BackClosesWhatIsOnTopOneByOneAndTheGuidesOwnFieldLiesOverTheGuide(Engine engine)
    {
        await OpenFieldAsync(engine, phone: true, before: FromAnotherPageAsync);
        await Page.EvaluateAsync("scrollTo({ top: 60, behavior: 'instant' })");
        await GoInAsync(phone: true);
        await PressRowAsync("all", phone: true);
        await Expect(Field.Locator(".f-fields")).ToBeVisibleAsync();
        await BackAsync();
        await Expect(Field.Locator(".f-fields:not([data-shut])")).ToHaveCountAsync(0);
        await ExpectRowAsync("guide");
        await Expect(Text).ToBeFocusedAsync();

        await PressRowAsync("guide", phone: true);
        await ExpectOpenAsync("guide");
        await StillAsync(Box("guide"));
        await Box("play").Locator("textarea").TapAsync();
        await Expect(Box("play")).ToHaveAttributeAsync("data-laid", "");
        await BackAsync();
        await Expect(Box("play")).Not.ToHaveAttributeAsync("data-laid", "");
        await ExpectOpenAsync("guide");
        await ExpectStepAsync();
        await BackAsync();
        await ExpectClosedAsync("guide");
        await ExpectLaidAsync(true);
        await ExpectStepAsync();
        await BackAsync();
        await ExpectLaidAsync(false);
        Assert.Equal(60, await Page.EvaluateAsync<int>("Math.round(scrollY)"));
        await ExpectOneBackToLeaveAsync();
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-022")]
    [Trait("Verifies", "CHOOSE-023")]
    public async Task ChromesOwnBackTwiceInARowClosesTheListOfAllFieldsAndThenTheFieldAndStaysOnThePage()
    {
        await OpenFieldAsync(Engine.Chrome, phone: true, before: FromAnotherPageAsync, backButton: true);
        await GoInAsync(phone: true);
        await PressRowAsync("all", phone: true);
        await Expect(Field.Locator(".f-fields")).ToBeVisibleAsync();

        await ChromesOwnBackAsync("field.dataset.laid !== undefined && !field.querySelector('.f-fields:not([data-shut])') && history.state?.piuDialog");
        await ChromesOwnBackAsync("field.dataset.laid === undefined");
        await ExpectLaidAsync(false);

        await GoInAsync(phone: true);
        await PressRowAsync("guide", phone: true);
        await ExpectOpenAsync("guide");
        await StillAsync(Box("guide"));
        await Box("play").Locator("textarea").TapAsync();
        await Expect(Box("play")).ToHaveAttributeAsync("data-laid", "");
        await ChromesOwnBackAsync("play.dataset.laid === undefined && guide.open && history.state?.piuDialog");
        await ChromesOwnBackAsync("!guide.open && field.dataset.laid !== undefined && history.state?.piuDialog");
        await ChromesOwnBackAsync("field.dataset.laid === undefined");
        await ExpectLaidAsync(false);

        Assert.EndsWith("/Lab/LiveFilters", Page.Url, StringComparison.Ordinal);
        await ExpectOneBackToLeaveAsync();
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-024")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LookingAtTwistsShowsWhatTheyWouldLeaveOnTheMapAndAfterwardsItIsAsBefore(Engine engine)
    {
        await OpenFieldAsync(engine, "Map");
        var number = Box("map").Locator(".count");
        await Text.ClickAsync();
        await ExpectRowAsync("Twists");
        await Expect(number).ToHaveTextAsync("449 charts");

        await Row("Twists").HoverAsync();
        await Expect(number).ToHaveTextAsync("104 of 449 charts");
        await Expect(Box("looked")).ToHaveTextAsync("level between S20-S22 and skill = 'Twists' ");
        await Page.Mouse.MoveAsync(5, 5);
        await Expect(number).ToHaveTextAsync("449 charts");
        await Expect(Box("looked")).ToHaveTextAsync("nothing");

        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowUp");
        await Expect(Box("looked")).ToHaveTextAsync("level between S20-S22 and skill = 'Twists' ");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Box("looked")).ToHaveTextAsync("nothing");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task FoldedUnfoldedAndTurnedTheFilterTheCaretAndBothTicksAreStillThere(Engine engine)
    {
        await OpenFieldAsync(engine, phone: true);
        await Page.SetViewportSizeAsync(411, 923);
        await GoInAsync(phone: true);
        await Page.Keyboard.TypeAsync("skill in (");
        foreach (var skill in new[] { "Twists", "Runs" })
        {
            await PressRowAsync(skill, phone: true);
            await Expect(Row(skill)).ToHaveAttributeAsync("aria-checked", "true");
        }

        foreach (var (width, height, isLaid, losesTheKeyboard) in new[] { (750, 740, true, false), (984, 970, false, false), (411, 923, true, true), (923, 411, false, false), (411, 923, true, false), (984, 970, false, true), (750, 740, true, true) })
        {
            if (losesTheKeyboard) await Page.EvaluateAsync("document.activeElement.blur()");
            await Page.SetViewportSizeAsync(width, height);
            await ExpectLaidAsync(isLaid);

            await Expect(List.Locator(".f-row[aria-checked=true]")).ToHaveCountAsync(2);
            await Expect(List).ToBeVisibleAsync();
            await Expect(Text).ToBeFocusedAsync();
            Assert.Equal((26, "skill in ('Twists', 'Runs'"), (await CaretAsync(), await Text.InputValueAsync()));
        }

        await Expect(Runs).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithoutALineTheLettersStillGoInTheListTakesNoPressAndAfterwardsItFits(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("level");
        await Expect(Lit).ToHaveAttributeAsync("data-id", "level");
        await LoseTheLineAsync();

        await Page.Keyboard.TypeAsync(" = S2");
        await Row("level").First.ClickAsync(new LocatorClickOptions { Force = true });
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Text).ToHaveValueAsync("level = S2");
        await BringTheLineBackAsync();

        await ExpectRowAsync("level S20");
        await Expect(Count).ToHaveTextAsync("33 charts");
        await Expect(Text).ToHaveValueAsync("level = S2");
        await Expect(Heard).ToHaveTextAsync(new Regex(@"(^|\| )level \| level = S2$"));
        await Expect(Runs).ToHaveTextAsync("");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheListOfAllFieldsClosedWithoutALineMakesWayForTheListAgain(Engine engine)
    {
        await OpenFieldAsync(engine);
        await GoInAsync(phone: false);
        await PressRowAsync("all", phone: false);
        await Expect(Field.Locator(".f-fields")).ToBeVisibleAsync();

        await LoseTheLineAsync();
        await PressAsync(Field.Locator(".f-shut button"), phone: false);
        await BringTheLineBackAsync();
        await Page.Keyboard.TypeAsync("level = S2");

        await ExpectRowAsync("level S20");
        await Expect(Field.Locator(".f-fields")).ToHaveCountAsync(0);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task LettersTypedJustAsTheFieldAsksAgainAfterALostLineAreWhatItAsksAbout(Engine engine)
    {
        await OpenFieldAsync(engine);
        await GoInAsync(phone: false);
        await LoseTheLineAsync();
        await Page.EvaluateAsync("""
            () => {
                const later = window.setTimeout;
                let isTyped = false;
                window.setTimeout = (act, wait, ...more) => later(() => {
                    if (wait === 300 && !isTyped && !document.querySelector('[data-offline]')) isTyped = document.execCommand('insertText', false, 'level = S2');
                    act(...more);
                }, wait);
            }
            """);

        await BringTheLineBackAsync();

        await Expect(Text).ToHaveValueAsync("level = S2");
        await ExpectRowAsync("level S20");
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-025")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatWasLookedAtWhenTheLineBrokeIsLookedAtNoLongerThanTheMouseRestsOnIt(Engine engine)
    {
        await OpenFieldAsync(engine, "Map");
        await Text.ClickAsync();
        await ExpectRowAsync("Twists");
        await Row("Twists").HoverAsync();
        await Expect(Box("map").Locator(".count")).ToHaveTextAsync("104 of 449 charts");

        await LoseTheLineAsync();
        await Page.Mouse.MoveAsync(5, 5);
        await BringTheLineBackAsync();

        await Expect(Box("looked")).ToHaveTextAsync("nothing");
        await Expect(Box("map").Locator(".count")).ToHaveTextAsync("449 charts");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ATextFromThePageStandsThereAtOnceAndLettersTypedAfterItWin(Engine engine)
    {
        await OpenFieldAsync(engine);
        await Text.ClickAsync();
        await Page.Keyboard.TypeAsync("bpm >= 180");
        await Expect(Count).ToHaveTextAsync("1,680 charts");

        await PutAsync("level = S21");
        await Expect(Text).ToBeFocusedAsync();
        Assert.Equal(11, await CaretAsync());
        Line.Hold();
        await Page.Keyboard.TypeAsync(" and pas");
        Line.LetGo();
        await Expect(Row("passed").Or(Wrong)).ToHaveCountAsync(1);
        await Expect(Text).ToHaveValueAsync("level = S21 and pas");
        await Page.Keyboard.PressAsync("ControlOrMeta+z");
        await Expect(Text).ToHaveValueAsync("level = S21");
        await Page.Keyboard.PressAsync("ControlOrMeta+z");
        await Expect(Text).ToHaveValueAsync("bpm >= 180");
    }

    [Theory]
    [InlineData(Engine.Chrome, false)]
    [InlineData(Engine.Chrome, true)]
    [InlineData(Engine.Safari, false)]
    [InlineData(Engine.Safari, true)]
    public async Task ThePagesOwnButtonHearsTheLastDigitTooAndOtherwiseTheFieldSaysWhyWithTheCaretInIt(Engine engine, bool phone)
    {
        await OpenFieldAsync(engine, phone: phone);
        await PutAsync("bpm >= 18");
        if (!phone)
        {
            await Text.ClickAsync();
            await Page.Keyboard.PressAsync("End");
            await Page.Keyboard.TypeAsync("0");
        }

        await PressAsync(Box("deal"), phone);
        await Expect(Box("dealt")).ToHaveTextAsync($"Dealt bpm >= 18{(phone ? "" : "0")}");

        await PutAsync("level = S20 and passed");
        await PressAsync(Box("deal"), phone);
        await Expect(Box("dealt")).ToHaveTextAsync("Nothing dealt");
        await Expect(Text).ToBeFocusedAsync();
        await Expect(Text).ToHaveValueAsync("level = S20 and passed ");
        await Expect(Wrong).ToContainTextAsync("Pick what comes after passed.");
        await ExpectRowAsync("sign =");
        Assert.Equal(23, await CaretAsync());
        await ExpectLaidAsync(phone);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAWideTouchScreenThePagesOwnButtonGetsItsAnswerAlthoughTheSamePressLeavesTheField(Engine engine)
    {
        await OpenFieldAsync(engine, "Slow", phone: true);
        await Page.SetViewportSizeAsync(984, 970);
        await Text.TapAsync();
        await Page.Keyboard.TypeAsync("bpm >= 180");
        await Expect(Count).ToHaveTextAsync("1,680 charts");

        await PressAsync(Box("deal"), phone: true);
        await Expect(Box("dealt")).ToHaveTextAsync("Dealt bpm >= 180");
        await ExpectLaidAsync(false);

        await PutAsync("");
        await Text.TapAsync();
        await Page.Keyboard.TypeAsync("level = S20 and passed");
        await Expect(Count).ToHaveTextAsync("144 charts");
        await PressAsync(Box("deal"), phone: true);
        await Expect(Box("dealt")).ToHaveTextAsync("Nothing dealt");
        await Expect(Text).ToHaveValueAsync("level = S20 and passed ");
        await Expect(Text).ToBeFocusedAsync();
        await Expect(Wrong).ToContainTextAsync("Pick what comes after passed.");
    }

    [Fact]
    public async Task OnAndroidTheListFollowsAWordThatIsStillPutTogetherAndGoDoesWhatEnterDoes()
    {
        await OpenFieldAsync(Engine.Chrome, phone: true);
        await GoInAsync(phone: true);
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);

        await ComposeAsync(keyboard, "s");
        await Expect(List.Locator(".f-row [data-typed]").First).ToHaveTextAsync("s");
        await ComposeAsync(keyboard, "so");
        await ExpectRowAsync("songType");
        await Expect(Row("skill")).ToHaveCountAsync(0);
        await ComposeAsync(keyboard, "s20-22");
        await ExpectRowAsync("level between S20-S22");
        await Expect(Text).ToHaveValueAsync("s20-22");
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "s20-22" });
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = " " });
        await Expect(Text).ToHaveValueAsync("level between S20-S22 ");
        await ComposeAsync(keyboard, "and");
        await PressGoAsync(keyboard);

        await Expect(Wrong).ToBeVisibleAsync();
        await PutAsync("");
        await GoInAsync(phone: true);
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "bpm >= " });
        await ComposeAsync(keyboard, "180");
        await PressGoAsync(keyboard);
        await Expect(Runs).ToHaveTextAsync("Enter bpm >= 180 1680");
    }

    [Fact]
    public async Task AKoreanSyllableThatIsntFinishedIsLeftAlone()
    {
        await OpenFieldAsync(Engine.Chrome);
        await Text.ClickAsync();
        var keyboard = await Page.Context.NewCDPSessionAsync(Page);
        await Page.Keyboard.TypeAsync("s20-22");
        await Expect(Count).ToHaveTextAsync("449 charts");

        Line.Hold();
        await Page.Keyboard.TypeAsync(" ");
        await ComposeAsync(keyboard, "ㄱ");
        Line.LetGo();
        await ComposeAsync(keyboard, "구");
        await ComposeAsync(keyboard, "국");
        await TicksAsync(2);
        await Expect(Text).ToHaveValueAsync("s20-22 국");
        await keyboard.SendAsync("Input.insertText", new Dictionary<string, object> { ["text"] = "국" });

        await Expect(Text).ToHaveValueAsync("level between S20-S22 국");
        Assert.Equal(23, await CaretAsync());
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ItsScriptComesOnlyWhereAFieldIsAndOnlyOnce(Engine engine)
    {
        var scripts = new List<string>();
        await OpenAsync("Lights", engine, before: page =>
        {
            page.Request += (_, request) => { if (request.Url.Contains(FiltersScript, StringComparison.Ordinal) && request.ResourceType == "script") scripts.Add(request.Url); };
            return Task.CompletedTask;
        });
        await FramesAsync(5);
        Assert.Empty(scripts);

        await Page.GotoAsync("/Lab/LiveFilters");
        await Expect(Field).ToHaveAttributeAsync("data-inked", "");
        await Expect(Box("play")).ToHaveAttributeAsync("data-inked", "");
        Assert.Single(scripts);
    }

    private Task ChromesOwnBackAsync(string until) => ChromesBackButton.PressWithoutTouchingThePageAsync(Page, until);

    private async Task OpenFieldAsync(Engine engine, string starts = "", bool phone = false, Func<IPage, Task>? before = null, bool backButton = false)
    {
        await OpenAsync($"LiveFilters{starts}", engine, phone, async page =>
        {
            if (before != null) await before(page);
            await page.AddInitScriptAsync(ItsClockStandsStill);
        }, backButton: backButton);
        await Expect(Field).ToHaveAttributeAsync("data-inked", "");
    }

    private Task HalfASecondLaterAsync() => PassAsync(500);

    private Task PassAsync(int milliseconds) => Page.EvaluateAsync("by => { window.passed += by; }", milliseconds);

    private async Task GoInAsync(bool phone)
    {
        if (!phone)
        {
            await Text.ClickAsync();
            await Text.PressAsync("End");
            return;
        }

        await Text.TapAsync();
        await ExpectLaidAsync(true);
        await StillAsync(Field.Locator(".frame"));
        await Expect(List).ToBeVisibleAsync();
        await HalfASecondLaterAsync();
    }

    private async Task PutAsync(string text)
    {
        await Box("put").EvaluateAsync("(box, text) => { box.value = text; box.dispatchEvent(new Event('change', { bubbles: true })); }", text);
        await Expect(Text).ToHaveValueAsync(text);
    }

    private ILocator Row(string id) => List.Locator($".f-row[data-id=\"{id}\"]");

    private Task ExpectRowAsync(string id) => Expect(Row(id)).ToBeVisibleAsync();

    private async Task PressRowAsync(string id, bool phone)
    {
        await ExpectRowAsync(id);
        await PressAsync(Row(id), phone);
    }

    private async Task PressAsync(ILocator what, bool phone)
    {
        await HalfASecondLaterAsync();
        await (phone ? what.TapAsync() : what.ClickAsync());
    }

    private async Task PressWordAsync(string word, bool phone)
    {
        await Expect(Field.Locator(".f-ink")).ToContainTextAsync(word);
        var middle = await Field.EvaluateAsync<float[]>("(field, word) => { const { left, top, width, height } = [...field.querySelectorAll('.f-ink > span')].find(span => span.textContent.includes(word)).getBoundingClientRect(); return [left + width / 2, top + height / 2]; }", word);
        var (x, y) = (middle[0], middle[1]);
        if (phone) await Page.Touchscreen.TapAsync(x, y);
        else await Page.Mouse.ClickAsync(x, y);
    }

    private Task ExpectLaidAsync(bool isLaid) => Expect(Page.Locator("#field[data-laid]")).ToHaveCountAsync(isLaid ? 1 : 0);

    private ILocator Foot(string does) => Field.Locator($".f-bar [data-does={does}]");

    private Task<int> CaretAsync() => Text.EvaluateAsync<int>("box => box.selectionStart === box.selectionEnd ? box.selectionStart : -1");

    private Task<string[]> WordsAsync() => Field.EvaluateAsync<string[]>("field => [...field.querySelectorAll('.f-ink > [data-ink]:not([data-ink=space])')].map(word => `${word.textContent} ${word.dataset.ink}`)");

    private Task<bool> SameShapeAsync() => Field.EvaluateAsync<bool>("""
        field => { const box = field.querySelector('textarea'), ink = field.querySelector('.f-ink'), of = el => { const css = getComputedStyle(el); return ['fontFamily', 'fontSize', 'fontWeight', 'lineHeight', 'letterSpacing', 'padding', 'whiteSpace', 'overflowWrap', 'tabSize'].map(name => css[name]).join(); };
          return of(box) === of(ink) && Math.abs(box.clientWidth - ink.clientWidth) < 1 && Math.abs(box.scrollHeight - ink.clientHeight) < 2; }
        """);

    private async Task AssertNothingIsCoveredAsync()
    {
        var list = (await List.BoundingBoxAsync())!;
        foreach (var part in new[] { ".f-field", ".f-count" })
        {
            var at = (await Field.Locator(part).First.BoundingBoxAsync())!;
            Assert.True(at.Y + at.Height <= list.Y + 1, $"the list lies over {part}");
        }
    }

    private static Task ComposeAsync(ICDPSession keyboard, string text) => keyboard.SendAsync("Input.imeSetComposition", new Dictionary<string, object> { ["text"] = text, ["selectionStart"] = text.Length, ["selectionEnd"] = text.Length });

    private static Task PressGoAsync(ICDPSession keyboard) => keyboard.SendAsync("Input.dispatchKeyEvent", new Dictionary<string, object> { ["type"] = "rawKeyDown", ["key"] = "Enter", ["code"] = "Enter", ["windowsVirtualKeyCode"] = 13 });
}
