using Bunit;
using Xunit;
using ScoreTracker.Components;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Pql;
using ScoreTracker.Web.Components.Randomizer;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class TheDrawTests : RandomizerTestBase
{
    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task AStrokeWritesTheLevelsAndLeavesTheRestOfTheFilterAlone()
    {
        SignIn();
        var page = await PageOfAsync("3 level between S20-S22 and passed = false");
        Assert.Single(JSInterop.Invocations["start"]);
        page.HasWhatItsScriptLooksFor(".rz[data-settles][data-form][data-rz-look='tile'][data-rz-rows='0'] .rz-head", ".rz-deck > .rz-board", ".rz-deck > .rz-go .rz-draw .label .whole", ".rz-draw .label .short",
            ".rz-cards > .rz-line > [data-card] .dots button", ".rz-cards > .rz-line > .rz-more");

        await StrokeAsync(page, "s21 s22 s23");

        Assert.Equal("level between S21-S23 and passed = false", FilterOn(page));
        Assert.All(CardsOn(page), card => Assert.EndsWith("(back)", card));
        Assert.Equal("Draw 3 from S21–S23", DrawSays(page));
        Assert.Equal("Back to S20–S22", page.Find(".rz-offer button").TextContent);
        await page.Find(".rz-offer button").ClickAsync(new MouseEventArgs());
        Assert.Equal("level between S20-S22 and passed = false", FilterOn(page));
        Assert.Equal("Draw 3", DrawSays(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public async Task OneStepBackBringsTheFilterBackThatTheCardsWereDealtFrom()
    {
        var page = await PageOfAsync("3 level between S15-S18");
        var cards = CardsOn(page);

        await WriteAsync(page, "level between D20-D22");
        await PressAsync(page, "Undo");

        Assert.Equal(cards, CardsOn(page));
        Assert.Equal("level between S15-S18", FilterOn(page));
        await DrawAsync(page);
        Assert.All(CardsOn(page), card => Assert.Contains(" S1", card));
    }

    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task LevelsNobodyChoseMakeWayForTheFirstStroke()
    {
        var page = Page();
        Assert.Equal("level between S15-S18", FilterOn(page));
        Assert.NotNull(page.Find(".rz-map .piu-levelmap").GetAttribute("data-suggested"));

        await StrokeAsync(page, "d20 d21 d22");

        Assert.Equal("level between D20-D22", FilterOn(page));
        Assert.Null(page.Find(".rz-map .piu-levelmap").GetAttribute("data-suggested"));
    }

    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task WhatSomebodyWritesLightsTheMapAndCountsOnceItIsFinished()
    {
        var page = await PageOfAsync("3 level between S20-S22");

        await WriteAsync(page, "level = d21 and bpm", isDone: false);
        Assert.Equal("d21", LitOn(page));
        Assert.Equal("Draw 3 from D21", DrawSays(page));

        await WriteAsync(page, "level = d2", isDone: false);
        Assert.Equal("Draw 3 from D21", DrawSays(page));

        await WriteAsync(page, "level = d22");
        Assert.Equal("Draw 3 from D22", DrawSays(page));
        Assert.Equal("6", page.Find(".rz-map .count > b").TextContent);
    }

    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task ThePressOnTheNumberListsTheCharts()
    {
        var page = await PageOfAsync("3 level between S20-S21");

        await page.Find($"#{ChartsOfABucket.Name}").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = ChartsOfABucket.Name, Open = true });

        Assert.Equal(["6", "6"], page.FindAll(".rz-levelbars > li > b").Select(number => number.TextContent));
        Assert.Equal(12, page.FindAll($"#{ChartsOfABucket.Name} .piu-chartrow").Count);
    }

    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task ACoOpInTheListOfChartsIsShownByItsPlayers()
    {
        Charts.With("Song for two CoOp2");
        var page = await PageOfAsync("1 type = CoOp");

        await page.Find($"#{ChartsOfABucket.Name}").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = ChartsOfABucket.Name, Open = true });

        Assert.Equal("Co-op, 2 players", page.Find(".rz-levelbars img.piu-bubble").GetAttribute("alt"));
    }

    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task OneOfEachIsThreeCardsAndPressedAgainAnyLevel()
    {
        var page = await PageOfAsync("5 level between S20-S22");

        await PressAsync(page, "1 each");
        await DrawAsync(page);

        Assert.Equal(["S20", "S21", "S22"], CardsOn(page).Select(card => card[^3..]).Order());
        await PressAsync(page, "1 each");
        Assert.Equal("Draw 3", DrawSays(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    public async Task ANewBucketDealsFromTheLevelsRightAboveWithTheSameFilters()
    {
        var page = await PageOfAsync("3 level between S20-S22 and songType = 'Arcade'");
        Assert.Empty(RowsOn(page));

        await PressAsync(page, "New bucket");

        Assert.Equal(["3 cards from S20–S22, Arcade only", "1 card from S23+, Arcade only"], RowsOn(page));
        Assert.Equal(4, CardsOn(page).Length);
        Assert.Single(CardsOn(page), card => card.EndsWith("S23") || card.EndsWith("S24"));
        Assert.Equal("whole", page.Find(".rz").GetAttribute("data-form"));
        await StrokeAsync(page, "d20");
        Assert.Equal("level = D20 and songType = 'Arcade'", FilterOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    public async Task ABucketAboveTheHighestLevelsDealsFromRightBelow()
    {
        var page = await PageOfAsync("2 level between S23-S24");

        await PressAsync(page, "New bucket");

        Assert.Equal("1 card from S21–S22", RowsOn(page)[1]);
    }

    [Fact]
    [Trait("Verifies", "RAND-001")]
    public async Task AVisitorsFilterAboutThePlayerIsRefusedInTheFieldInTheCountAndFromALink()
    {
        var page = await PageOfAsync("2 level = S20");

        await WriteAsync(page, "level = S20 and passed = false");

        Assert.Contains("passed is about you. Sign in to use it.", page.Find(".f-wrong > p").TextContent);
        Assert.Empty(page.FindAll(".f-note"));
        Assert.DoesNotContain("passed", FilterOn(PageThatWaits("2 level = S20 and passed = false")));
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    public async Task AConditionThatIsNewInOneBucketGoesIntoAllOfThemAtOnePress()
    {
        SignIn();
        var page = await PageOfAsync("2 level = S20", "2 level = S21", "2 level = S22");

        await WriteAsync(page, "level = S20 and passed = false");
        Assert.Equal("Add “Not passed” to all 3", page.Find(".rz-offer button").GetAttribute("aria-label"));
        await page.Find(".rz-offer button").ClickAsync(new MouseEventArgs());

        Assert.All(RowsOn(page), row => Assert.EndsWith("Not passed", row));
        await WriteAsync(page, "level = S20");
        Assert.Equal("Take “Not passed” out of all 3", page.Find(".rz-offer button").GetAttribute("aria-label"));
        await page.Find(".rz-offer button").ClickAsync(new MouseEventArgs());
        Assert.All(RowsOn(page), row => Assert.DoesNotContain("Not passed", row));
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    public async Task AConditionThatIsGoneGoesFromTheOthersWhateverElseTheyAskFor()
    {
        var page = await PageOfAsync("2 level = S20 and noteCount <> 5", "2 noteCount <> 5 and level = S21 and songType = 'Arcade'", "2 level = S22");

        await WriteAsync(page, "level = S20");
        await page.Find(".rz-offer button").ClickAsync(new MouseEventArgs());

        Assert.Equal(["2 cards from S20", "2 cards from S21, Arcade only", "2 cards from S22"], RowsOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-020")]
    public async Task WhatIsKnownOfAFilterGrowsWithItsLettersAndNotWithEachOfItsConditions()
    {
        var filter = string.Join(" and ", Enumerable.Range(1, 40).Select(notes => $"noteCount <> {notes}"));
        var readings = new FilterReadings(Mediator.Object, new PqlWords(Services.GetRequiredService<IStringLocalizer<App>>(), MixEnum.Phoenix2), MixEnum.Phoenix2, null);
        await readings.OpenAsync();

        var reading = await readings.ReadAsync(filter);

        Assert.Equal(40, reading.Also.Count);
        Assert.InRange(reading.Also.Sum(asked => asked.ToString().Length), filter.Length, 5 * filter.Length);
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    public async Task WhoeverDrawsRightAfterWritingAConditionIsStillOfferedItForTheOthers()
    {
        var page = await PageOfAsync("2 level = S20", "2 level = S21");
        await WriteAsync(page, "level = S20 and songtype = arcade", isDone: false);

        await DrawAsync(page);

        Assert.DoesNotContain(CardsOn(page), card => card.EndsWith("(back)"));
        await page.Find(".rz-offer button").ClickAsync(new MouseEventArgs());
        Assert.All(RowsOn(page), row => Assert.EndsWith("Arcade only", row));
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    [Trait("Verifies", "RAND-022")]
    public async Task EnterInTheFilterDrawsAtADeskAndStillOffersTheConditionToTheOthers()
    {
        SignIn();
        var page = await PageOfAsync("2 level = S20", "2 level = S21");
        var before = CardsOn(page);
        await page.InvokeAsync(() => page.FindComponent<TheDraw>().Instance.Stands(true));

        await WriteAsync(page, "level = S20 and songtype = arcade");

        Assert.Equal(before.Where(card => card.EndsWith("S21")), CardsOn(page).Where(card => card.EndsWith("S21")));
        Assert.NotEqual(before, CardsOn(page));
        Assert.DoesNotContain(CardsOn(page), card => card.EndsWith("(back)"));
        Assert.Contains("'Arcade'", page.Find(".piu-filterfield").GetAttribute("data-answer")!.Replace("\\u0027", "'"));
        Assert.Equal("Add “Arcade only” to all 2", page.Find(".rz-offer button").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "RAND-021")]
    public async Task ABucketCanGoAndTheLastOneStays()
    {
        var page = await PageOfAsync("1 level = S20", "2 level = S21");

        await PressAsync(page, "Take this bucket out");

        Assert.Equal(2, CardsOn(page).Length);
        Assert.Empty(RowsOn(page));
        Assert.Equal("level = S21", FilterOn(page));
        Assert.DoesNotContain(page.FindAll("button"), button => button.GetAttribute("aria-label") == "Take this bucket out");
    }

    [Fact]
    [Trait("Verifies", "RAND-022")]
    public async Task OnlyTheCardsOfABucketThatChangedStepBack()
    {
        var page = await PageOfAsync("2 level between D20-D22", "4 level between S18-S22");
        Assert.Equal("Draw 6", DrawSays(page));

        await StrokeAsync(page, "d21 d22 d23");

        var before = CardsOn(page);
        Assert.Equal(2, before.Count(card => card.EndsWith("(back)")));
        Assert.All(before.Where(card => card.EndsWith("(back)")), card => Assert.Contains(" D2", card));
        Assert.Equal("Draw 2 from D21–D23", DrawSays(page));
        await DrawAsync(page);
        Assert.Equal(before.Where(card => !card.EndsWith("(back)")), CardsOn(page).Where(card => card.Contains(" S")));
        Assert.Equal("Draw 6", DrawSays(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-022")]
    public async Task ACardThatIsStillToComeIsDealtWhereItLies()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        await NumberAsync(page, 5);
        Assert.Equal(2, page.FindAll(".rz-line > [data-down]").Count);
        var line = page.FindAll(".rz-line > li").ToList();
        var place = line.FindIndex(card => card.HasAttribute("data-down"));

        await page.Find(".rz-line > [data-down] > .back").ClickAsync(new MouseEventArgs());

        Assert.Single(page.FindAll(".rz-line > [data-down]"));
        Assert.True(page.FindAll(".rz-line > li")[place].HasAttribute("data-card"));
        Assert.Equal("Draw 1 from S20–S22", DrawSays(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-022")]
    public async Task AFilterNobodyCanReadStopsTheDrawAndComesUp()
    {
        var page = await PageOfAsync("1 level = S21", "1 level = S20");
        await page.FindAll(".rz-bucket .what")[1].ClickAsync(new MouseEventArgs());
        await WriteAsync(page, "level = S20 and songType = 'Remixx'");
        await page.FindAll(".rz-bucket .what")[0].ClickAsync(new MouseEventArgs());
        var cards = CardsOn(page);

        await DrawAsync(page);

        Assert.Equal(cards, CardsOn(page));
        Assert.Equal("level = S20 and songType = 'Remixx'", FilterOn(page));
        Assert.NotNull(page.Find(".f-wrong"));
        Assert.Equal("whole", page.Find(".rz").GetAttribute("data-form"));
    }

    [Fact]
    [Trait("Verifies", "RAND-023")]
    public async Task TwoConditionsThatShutEachOtherOutCanEachBeDropped()
    {
        On(MixEnum.Phoenix2, new AMixToFilter().With("Twisty D20", skills: ["Twists"]).With("Twistier D21", skills: ["Twists"]).With("Bendy D22", skills: ["Twists"])
            .With("New D20", chart => chart.WithAddedIn("1.03.0")).With("Newer D21", chart => chart.WithAddedIn("1.03.0")));
        var page = PageThatWaits("2 level between D20-D22 and skill = 'Twists' and version = '1.03.0'");

        Assert.Equal("No chart fits all of this. One of these is enough:", page.Find(".rz-few p").TextContent);
        Assert.Equal(["Drop “With Twists”2 charts", "Drop “Added in 1.03.0”3 charts"], page.FindAll(".rz-few .way").Select(way => string.Concat(way.TextContent.Split('\n').Select(line => line.Trim()))));
        Assert.Equal("true", page.Find(".rz-draw button").GetAttribute("aria-disabled"));
        Assert.Equal("Nothing to draw", DrawSays(page));

        await page.Find(".rz-few .way").ClickAsync(new MouseEventArgs());
        Assert.Equal("level between D20-D22 and version = '1.03.0'", FilterOn(page));
        Assert.Empty(page.FindAll(".rz-few"));
    }

    [Fact]
    [Trait("Verifies", "RAND-023")]
    public async Task FewerCardsHelpToo()
    {
        On(MixEnum.Phoenix2, new AMixToFilter().With("One D20", "Two D20", "Three S20"));
        var page = PageThatWaits("5 level = D20");

        Assert.StartsWith("Only 2 charts fit.", page.Find(".rz-few p").TextContent);
        await PressAsync(page, "Make it 2");

        Assert.Equal("Draw 2 from D20", DrawSays(page).Replace("Doubles", "D20"));
        Assert.Empty(page.FindAll(".rz-few"));
    }

    [Fact]
    [Trait("Verifies", "RAND-024")]
    public async Task SwapPutsAnotherChartInACardsPlaceWithAWayBack()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        var before = CardsOn(page);

        await OpenMenuAsync(page, 1, "Swap");

        var after = CardsOn(page);
        Assert.Equal((before[0], before[2]), (after[0], after[2]));
        Assert.DoesNotContain(after[1], before);
        var message = JSInterop.Messages().Last();
        Assert.Equal(($"{after[1]} for {before[1][..^4]}", "Undo"), (message.Words, message.Label));
        await JSInterop.PressInAMessage(page, "PutBack", message.Act);
        Assert.Equal(before, CardsOn(page));
        Assert.Equal($"{before[1]} is back", JSInterop.Messages().Last().Words);
    }

    [Fact]
    [Trait("Verifies", "RAND-024")]
    public async Task AKeptCardStaysAndOneThatWasTakenOutDoesNotComeBack()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        var before = CardsOn(page);

        await OpenMenuAsync(page, 1, "Keep");
        Assert.Equal("Draw 2", DrawSays(page));
        await DrawAsync(page);
        Assert.Equal(before[1] + ", Kept", CardsOn(page)[1]);
        Assert.DoesNotContain(CardsOn(page)[0], before);

        await OpenMenuAsync(page, 1, "Take out");
        Assert.Equal(2, CardsOn(page).Length);
        Assert.Equal("2", page.Find(".rz-number input").GetAttribute("value"));
    }

    [Fact]
    [Trait("Verifies", "RAND-024")]
    public async Task TheOnlyCardOfTheOnlyBucketStaysAndHasNoOrder()
    {
        var page = await PageOfAsync("1 level = S20");

        await page.Find(".rz-line .dots button").ClickAsync(new MouseEventArgs());

        Assert.True(page.FindAll(".rz-change .act").Single(act => act.TextContent == "Take out").HasAttribute("disabled"));
        Assert.DoesNotContain(page.FindAll(".rz-change .act"), act => act.TextContent == "Later");
    }

    [Fact]
    [Trait("Verifies", "RAND-024")]
    public async Task ACardMovesOnePlaceOrToWhereItWasDropped()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        var cards = CardsOn(page);

        await OpenMenuAsync(page, 0, "Later");
        Assert.Equal([cards[1], cards[0], cards[2]], CardsOn(page));
        Assert.Equal($"{cards[0][..^4]} is number 2 now", JSInterop.Messages().Last().Words);

        var last = Guid.Parse(page.FindAll(".rz-line > [data-card]")[2].GetAttribute("data-card")!);
        await page.InvokeAsync(() => page.FindComponent<TheDraw>().Instance.Move(last, 0));
        Assert.Equal([cards[2], cards[1], cards[0]], CardsOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-025")]
    public async Task OneMoreAsksFromWhichBucketAndComesLast()
    {
        var page = await PageOfAsync("1 level = S20", "1 level = D20");

        await page.FindAll(".rz-from > button")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(3, CardsOn(page).Length);
        Assert.EndsWith("D20", CardsOn(page)[2]);
        Assert.Equal(["1 card from S20", "2 cards from D20"], RowsOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-025")]
    public async Task AChartByItsSongJoinsTheDrawAndStays()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        await page.Find($"#{AddAChart.Name}").TriggerEventAsync("onopenchanged", new OpenChangedEventArgs { Id = AddAChart.Name, Open = true });
        Assert.Equal("The newest songs", page.Find(".rz-songs .head").TextContent);

        await page.Find(".rz-songs input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = "tune 14 3" });
        Assert.Equal("1 song", page.Find(".rz-songs .head").TextContent);
        await page.Find(".rz-songs .levels button").ClickAsync(new MouseEventArgs());

        Assert.Equal("Tune 14 3 D14, Picked", CardsOn(page)[3]);
        Clock.Goes(2);
        await DrawAsync(page);
        Assert.Equal("Tune 14 3 D14, Picked", CardsOn(page)[3]);
        Assert.True(page.Find(".rz-songs .levels button").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "RAND-026")]
    public async Task AnotherOrderLaysTheCardsAtOnceAndStandsUnderTheTitle()
    {
        var page = await PageOfAsync("5 level between S16-S20");

        await page.InvokeAsync(() => page.FindComponent<DealingRules>().Instance.OnOrder.InvokeAsync(DrawOrder.EasiestFirst));

        Assert.Equal(CardsOn(page).OrderBy(card => card[^2..]), CardsOn(page));
        Assert.Equal("Easiest first", page.Find(".piu-lede").TextContent);
        var plan = page.FindComponent<DealingRules>().Instance.Plan;
        await page.InvokeAsync(() => page.FindComponent<DealingRules>().Instance.OnPlan.InvokeAsync(plan.WithChartsThatCanComeTwice(true)));
        Assert.Equal("Easiest first and charts can come twice", page.Find(".piu-lede").TextContent);
        plan = page.FindComponent<DealingRules>().Instance.Plan;
        await page.InvokeAsync(() => page.FindComponent<DealingRules>().Instance.OnPlan.InvokeAsync(plan.WithChartsThatCanComeTwice(false)));
        Assert.Equal("Easiest first and songs can come twice", page.Find(".piu-lede").TextContent);
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public async Task TheArrowLeadsBackToADrawAsItLayThere()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        var first = CardsOn(page);
        await StrokeAsync(page, "d20 d21");
        await DrawAsync(page);
        var second = CardsOn(page);

        await PressAsync(page, "Undo");

        Assert.Equal(first, CardsOn(page));
        Assert.Equal("level between S20-S22", FilterOn(page));
        var message = JSInterop.Messages().Last();
        Assert.Equal(("Back to the last draw, 3 from S20–S22", "Redo"), (message.Words, message.Label));
        await JSInterop.PressInAMessage(page, "TryAgain", message.Act);
        page.WaitForAssertion(() => Assert.Equal(second, CardsOn(page)));
    }

    [Theory]
    [InlineData("Undo")]
    [InlineData("Back to S15–S18")]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-005")]
    public async Task TakingBackAndRedoingWhatWasNeverDrawnTellsThePageNothing(string back)
    {
        var (draw, told) = ADrawThatTells();
        var opened = CardsOn(draw);

        await StrokeAsync(draw, "s20 s21 s22");
        await PressAsync(draw, back);

        Assert.Equal((opened.Length, "level between S15-S18"), (CardsOn(draw).Length, FilterOn(draw)));
        Assert.Equal(opened, CardsOn(draw));
        await StrokeAsync(draw, "s20 s21 s22");
        await PressAsync(draw, "Undo");
        await JSInterop.PressInAMessage(draw, "TryAgain", JSInterop.Messages().Last().Act);
        Assert.Equal("level between S20-S22", FilterOn(draw));
        Assert.Empty(told);
    }

    [Fact]
    [Trait("Verifies", "RAND-004")]
    [Trait("Verifies", "RAND-027")]
    public async Task AStepBackOverADrawIsToldAndSoIsTheWayForward()
    {
        var (draw, told) = ADrawThatTells();
        var opened = CardsOn(draw);
        await StrokeAsync(draw, "s20 s21 s22");
        await DrawAsync(draw);
        var dealt = Assert.Single(told);

        await PressAsync(draw, "Undo");
        Assert.Equal(opened, CardsOn(draw));
        Assert.Equal(("level between S15-S18", 2), (told[^1].Plan.Buckets.Single().Filter, told.Count));

        await JSInterop.PressInAMessage(draw, "TryAgain", JSInterop.Messages().Last().Act);
        Assert.Equal((dealt.Cards, 3), (told[^1].Cards, told.Count));
    }

    [Fact]
    [Trait("Verifies", "RAND-027")]
    public async Task ADrawFromEarlierInTheVisitIsAPressAway()
    {
        var page = await PageOfAsync("3 level between S20-S22");
        var first = CardsOn(page);
        await DrawAsync(page);
        await DrawAsync(page);
        Assert.Contains(page.FindAll(".piu-menu button"), row => row.TextContent.Trim() == "Last draws");

        await page.FindAll(".rz-draws button")[^1].ClickAsync(new MouseEventArgs());

        Assert.Equal(first, CardsOn(page));
    }

    [Fact]
    [Trait("Verifies", "RAND-028")]
    public async Task TheCardsCanBeCopiedAsLines()
    {
        var page = await PageOfAsync("2 level = S20");

        var copied = page.FindAll(".piu-menu [data-copy]").Single(row => row.TextContent.Contains("Copy the cards")).GetAttribute("data-copy");

        Assert.Equal(CardsOn(page).Select((card, i) => $"{i + 1}. {card}"), copied!.Split('\n'));
    }

    [Fact]
    [Trait("Verifies", "RAND-029")]
    public async Task DrawPressedTwiceInARowDealsOnce()
    {
        var page = await PageOfAsync("3 level between S20-S22");

        await page.Find(".rz-draw button").ClickAsync(new MouseEventArgs());
        var dealt = CardsOn(page);
        Clock.Goes(.3);
        await page.Find(".rz-draw button").ClickAsync(new MouseEventArgs());

        Assert.Equal(dealt, CardsOn(page));
        Clock.Goes(.3);
        await page.Find(".rz-draw button").ClickAsync(new MouseEventArgs());
        Assert.NotEqual(dealt, CardsOn(page));
    }

    private (IRenderedComponent<TheDraw> Draw, List<OpenDraw> Told) ADrawThatTells()
    {
        var opens = Page().FindComponent<TheDraw>().Instance.Opens;
        var told = new List<OpenDraw>();
        return (RenderComponent<TheDraw>(draw => draw.Add(d => d.Opens, opens).Add(d => d.Head, _ => "").Add(d => d.OnChanged, lies => told.Add(lies.AsItWasDealt()))), told);
    }

    private static string? LitOn(IRenderedFragment page) => page.Find(".rz-map .piu-levelmap").GetAttribute("data-holds");

    private static Task NumberAsync(IRenderedFragment page, int cards) => page.Find(".rz-go .rz-number input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = cards.ToString() });
}
