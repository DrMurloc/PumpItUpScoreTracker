using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class FilterFieldTests : ComponentTestBase
{
    private const string S20 = "level = S20";
    private const string Half = "level = S20 and passed ";

    private readonly List<string> _heard = [];
    private readonly List<FilterQuestion> _asked = [];
    private int _number;

    public FilterFieldTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-012")]
    public async Task ThePiecesOfTheTextGoToTheScriptByLengthAndWhatIsOpenStandsBehindThem()
    {
        var field = Draw();

        await AskAsync(field, "song contains 'lo", 17);

        Assert.Equal("f4 _1 g8 _1 v3", Answer(field).GetProperty("inks").GetString());
        Assert.Equal("'", Answer(field).GetProperty("ahead").GetString());
        Assert.Equal(0, Answer(field).GetProperty("wrong").GetArrayLength());
        await AskAsync(field, "level between S20-D22 or CoOp2", null);
        Assert.Equal("f5 _1 g7 _1 s3 g1 d3 _1 j2 _1 c5", Answer(field).GetProperty("inks").GetString());
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-013")]
    public async Task ARowIsReadWithItsNumberAndWritesOnlyWhatChanges()
    {
        var field = Draw();

        await AskAsync(field, "level between S20-S22 and skill = ", 34);

        var twists = field.Find("[role=listbox] > * [role=option][data-id=Twists]");
        Assert.Equal(("'Twists' 104 charts", "You turn sideways"), (AsRead(twists), twists.GetAttribute("aria-description")));
        Assert.Equal(("0 0 0", "'Twists' "), (twists.GetAttribute("data-takes"), twists.GetAttribute("data-writes")));
        Assert.Equal("combobox", field.Find("textarea").GetAttribute("role"));
        Assert.Equal(field.Find("[role=listbox]").Id, field.Find("textarea").GetAttribute("aria-controls"));
    }

    [Fact]
    public async Task EightyEightLevelsBesideALongFilterDontCarryItEachTime()
    {
        var before = new string('x', 200);
        var levels = SampleHelp.Answer(new FilterQuestion("level = ", 8)).List!;
        var field = Draw((question, _) => Task.FromResult(new FilterHelp(question.Text, [new FilterPiece(question.Text, FilterInk.Value)])
        {
            List = levels with { Groups = levels.Groups.Select(group => group with { Offers = group.Offers.Select(offer => offer with { Takes = new FilterText($"{question.Text}{offer.Takes!.Text}", question.Text.Length + offer.Takes.Caret) }).ToArray() }).ToArray() }
        }));

        await AskAsync(field, before, before.Length);

        Assert.Equal(88, field.FindAll(".f-row").Count);
        Assert.DoesNotContain("xx", field.Find(".f-rows").OuterHtml, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-014")]
    public async Task EnterGivesThePageTheFilterTheWayItIsKept()
    {
        var runs = new List<FilterRun>();
        var field = Draw(onRun: runs.Add);

        await AskAsync(field, "skill in ('Twists', 'Runs'", 26, FilterWish.Run);

        Assert.Equal([new FilterRun("skill in ('Twists', 'Runs')", 1896, RunBy.Enter)], runs);
        Assert.Equal(["skill in ('Twists', 'Runs'", "skill in ('Twists', 'Runs')"], _heard);
        Assert.True(Answer(field).GetProperty("ran").GetBoolean());
        Assert.Equal((26, 0, ")", 27), Change(field));
        Assert.Equal("1,896 charts", field.Find("[role=status]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-014")]
    public async Task HalfAConditionDoesntRunAndSaysWhereItGoesOn()
    {
        var runs = new List<FilterRun>();
        var field = Draw(onRun: runs.Add);

        await AskAsync(field, Half, 23, FilterWish.Run);

        Assert.Empty(runs);
        Assert.False(Answer(field).TryGetProperty("ran", out _));
        Assert.Equal(23, Answer(field).GetProperty("caret").GetInt32());
        Assert.NotEmpty(field.FindAll(".f-row[data-id='sign =']"));
        Assert.Equal("Pick what comes after passed.", field.Find(".f-wrong > p").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-015")]
    public async Task ANewerQuestionCancelsTheOlderOneAndItsAnswerNeverShows()
    {
        var waiting = new List<(FilterQuestion Question, CancellationToken Token, TaskCompletionSource<FilterHelp> Answer)>();
        var field = Draw((question, token) =>
        {
            var answer = new TaskCompletionSource<FilterHelp>();
            waiting.Add((question, token, answer));
            return answer.Task;
        });
        await waiting[0].Answer.SetAndSettleAsync(SampleHelp.Answer(waiting[0].Question));

        var first = AskAsync(field, "bpm >= 18", 9);
        var second = AskAsync(field, "bpm >= 180", 10);
        Assert.Equal((true, false), (waiting[1].Token.IsCancellationRequested, waiting[2].Token.IsCancellationRequested));
        await waiting[2].Answer.SetAndSettleAsync(SampleHelp.Answer(waiting[2].Question));
        await waiting[1].Answer.SetAndSettleAsync(SampleHelp.Answer(waiting[1].Question));
        await Task.WhenAll(first, second);

        Assert.Equal("1,680 charts", field.Find(".f-count").TextContent);
        Assert.Equal(2, Answer(field).GetProperty("number").GetInt32());
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-016")]
    public async Task TheRowsThatAreInSightGoAlongWithTheNextQuestionAndTheTicksComeBack()
    {
        var field = Draw();
        await AskAsync(field, "skill in (", 10);

        await AskAsync(field, "skill in ('Twists'", 18, keeps: true);

        Assert.Equal(SampleFields.Skills.Select(skill => skill.Name), _asked[^1].Open);
        Assert.Equal(["Twists"], field.FindAll(".f-row[aria-checked=true]").Select(row => row.GetAttribute("data-id")));
        Assert.Equal("1,896", field.Find(".f-row[data-id=Runs] .f-n > b").TextContent);
        Assert.Equal("true", field.Find("[role=listbox]").GetAttribute("aria-multiselectable"));
        Assert.Equal(["and", "or"], field.FindAll(".f-head .f-join").Select(join => join.TextContent));
        await AskAsync(field, "skill in ('Twists'", 18);
        Assert.Empty(_asked[^1].Open);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-017")]
    public async Task WhatTheFieldWritesByItselfReachesThePageAsWell()
    {
        var field = Draw();

        await AskAsync(field, "s20-22 ", 7, before: "s20-22");

        Assert.Equal(["s20-22 ", "level between S20-S22 "], _heard);
        Assert.Equal((0, 4, "level between S20-S", 22), Change(field));
        Assert.Equal("f5 _1 g7 _1 s3 g1 s3 _1", Answer(field).GetProperty("inks").GetString());
        await AskAsync(field, "s20-22 ", 7);
        Assert.False(Answer(field).TryGetProperty("letters", out _));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-018")]
    public async Task AfterAMendTheFieldSaysWhatItDidUntilTheTextChanges()
    {
        var field = Draw();
        await AskAsync(field, "level = S20 and mkae = 5", null);
        Assert.Equal("Take it out144", field.Find(".f-mend[data-mend='0']").TextContent);

        await AskAsync(field, S20, 11, mended: 0);

        Assert.Equal("Take it out", field.Find(".f-did > p").TextContent);
        Assert.Equal("Take it back", field.Find(".f-did button").TextContent);
        await AskAsync(field, "level = S2", 10);
        Assert.Empty(field.FindAll(".f-did"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-018")]
    public async Task AMendThatIsAFilterIsSaidAsWhatItWasChangedTo()
    {
        var field = Draw((question, _) => Task.FromResult(new FilterHelp(question.Text, SampleHelp.PiecesOf(question.Text))
        {
            Wrong = question.Text == S20 ? null : new FilterProblem([new FilterPlace(0, 3)], SampleHelp.Line("Which?"), [new FilterMend(SampleHelp.PiecesOf(S20), S20, 144)])
        }));
        await AskAsync(field, "S20", 3);

        await AskAsync(field, S20, 11, mended: 0);

        Assert.Equal("Changed to level = S20", field.Find(".f-did > p").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-019")]
    public async Task WhatIsWrongComesWithItsPlaceAndWhatMendsItAndTheNumberIsDimmed()
    {
        var field = Draw();

        await AskAsync(field, "level = S20 and mkae = 5", null);

        Assert.Equal("There’s no mkae here.", field.Find(".f-wrong > p").TextContent);
        Assert.Equal([16, 20], Answer(field).GetProperty("wrong")[0].EnumerateArray().Select(end => end.GetInt32()));
        Assert.Equal(("-13 13 0", ""), (field.Find(".f-mend").GetAttribute("data-takes"), field.Find(".f-mend").GetAttribute("data-writes")));
        Assert.NotNull(field.Find(".f-line").GetAttribute("data-dim"));
        Assert.All(field.FindAll("[data-does=run]"), button => Assert.NotNull(button.GetAttribute("data-dim")));
        await AskAsync(field, S20, null);
        Assert.Null(field.Find(".f-line").GetAttribute("data-dim"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-020")]
    public async Task AfterAPressOnAWordItsConditionStandsThereInPiecesWithTheWayOut()
    {
        var field = Draw();

        await AskAsync(field, "level = S20 and passed = false", 10, pressed: (8, 11));

        Assert.Equal(new FilterPlace(8, 11), _asked[^1].Pressed);
        Assert.Equal([("level", "false"), ("=", "false"), ("S20", "true")], field.FindAll(".f-part[data-from]").Select(part => (part.TextContent, part.GetAttribute("aria-pressed"))));
        Assert.Equal("Take it out1,734", field.Find(".f-part[data-out]").TextContent);
        Assert.Equal("S21 14 charts", AsRead(field.Find(".f-row[data-id='level S21']")));
        await AskAsync(field, "passed = false", 14, mended: -1);
        Assert.Equal("Without level = S20", field.Find(".f-did > p").TextContent);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-022")]
    [InlineData(true, "level = S20 and passed", "level = S20", "")]
    [InlineData(true, "level = S20 and ", "level = S20", "")]
    [InlineData(true, "level = S20", null, "")]
    [InlineData(false, "level = S20 and passed", null, "Pick what comes after passed.")]
    [InlineData(true, "mkae = 5 and level = S20", null, "There’s no mkae here.")]
    public async Task WhoeverLeavesTheLayerLeavesTheUnfinishedEndBehindAndAMistakeFurtherUpStays(bool isLaid, string text, string? after, string wrong)
    {
        var field = Draw();

        await AskAsync(field, text, null, leaves: true, isLaid: isLaid);

        Assert.Equal(after == null ? [text] : [text, after], _heard);
        Assert.Equal(after != null, Answer(field).TryGetProperty("letters", out _));
        Assert.Equal(wrong, string.Concat(field.FindAll(".f-wrong > p").Select(words => words.TextContent)));
        Assert.Empty(field.FindAll(".f-list"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-022")]
    public async Task WhoeverLeavesTellsThePageOnlyAboutAnotherFilterThanBefore()
    {
        var runs = new List<FilterRun>();
        var field = Draw(value: S20, onRun: runs.Add);

        await AskAsync(field, S20, null, leaves: true);
        await AskAsync(field, Half, null, leaves: true);
        Assert.Empty(runs);
        await AskAsync(field, "bpm >= 180", null, leaves: true);
        await AskAsync(field, "bpm >= 180", null, leaves: true);

        Assert.Equal([new FilterRun("bpm >= 180", 1680, RunBy.Left)], runs);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-023")]
    public async Task TheListOfAllFieldsIsSearchedOpenedAndAddsACondition()
    {
        var field = Draw();
        await AskAsync(field, S20, 11);

        await AskAsync(field, S20, 11, fields: true);
        Assert.Equal("27 fields on Phoenix 2", field.Find(".f-on").TextContent);
        Assert.Equal(27, field.FindAll(".f-fact").Count);
        Assert.Empty(field.FindAll(".f-list"));

        await field.Find(".f-fields input").ChangeAsync(new ChangeEventArgs { Value = "speed" });
        Assert.Equal(("speed", null), (_asked[^1].Search, _asked[^1].Opened));
        Assert.Equal(["bpm", "slowestBpm", "fastestBpm", "bpmChanges"], field.FindAll(".f-fact .f-main").Select(name => name.TextContent));
        await field.FindAll(".f-opens")[0].ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        Assert.Equal("4,903 of 4,940 charts have one.", field.Find(".f-have").TextContent);
        Assert.Equal(("0 0 0", " and bpm >= "), (field.Find(".f-give [data-id='sign >=']").GetAttribute("data-takes"), field.Find(".f-give [data-id='sign >=']").GetAttribute("data-writes")));

        await AskAsync(field, "level = S20 and bpm >= ", 23, fields: false);
        Assert.Empty(field.FindAll(".f-fields"));
        Assert.Null(_asked[^1].Search);
        Assert.Equal("BPM5 to 440 on Phoenix 2", field.Find(".f-head > p").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-023")]
    public async Task ASearchThatFindsNoFieldSaysSo()
    {
        var field = Draw();
        await AskAsync(field, "", 0, fields: true);

        await field.Find(".f-fields input").ChangeAsync(new ChangeEventArgs { Value = "xyzzy" });

        Assert.Equal("No field for that yet.", field.Find(".f-none").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-024")]
    public async Task ThePageHearsWhatARowWouldLeaveAndNothingAfterwards()
    {
        var looks = new List<string?>();
        var field = Draw(onLook: looks.Add);
        await AskAsync(field, "level between S20-S22 and skill = ", 34);

        await LookAsync(field, "Twists");
        await LookAsync(field, "Bursty");
        await LookAsync(field, "");
        await LookAsync(field, "");
        await AskAsync(field, S20, 11, fields: true);
        await LookAsync(field, "sign =");

        Assert.Equal(["level between S20-S22 and skill = 'Twists' ", "level between S20-S22 and skill = 'Bursty' ", null], looks);
    }

    [Fact]
    public async Task ATextFromThePageStandsThereBeforeItsAnswerAndAQuestionFromBeforeItIsDropped()
    {
        var waiting = new List<(FilterQuestion Question, TaskCompletionSource<FilterHelp> Answer)>();
        var field = Draw((question, _) =>
        {
            waiting.Add((question, new TaskCompletionSource<FilterHelp>()));
            return waiting[^1].Answer.Task;
        }, S20);
        await waiting[0].Answer.SetAndSettleAsync(SampleHelp.Answer(waiting[0].Question));
        Assert.Equal((S20, "1"), (field.Find(".piu-filterfield").GetAttribute("data-stands"), field.Find(".piu-filterfield").GetAttribute("data-puts")));

        field.SetParametersAndRender(parameters => parameters.Add(each => each.Value, "level = S21"));
        await AskAsync(field, "level = S20 a", 13, put: 1);

        Assert.Equal(("level = S21", "2"), (field.Find(".piu-filterfield").GetAttribute("data-stands"), field.Find(".piu-filterfield").GetAttribute("data-puts")));
        Assert.Equal(["level = S20", "level = S21"], waiting.Select(each => each.Question.Text));
        Assert.Empty(_heard);
        Assert.Equal(S20, field.Find("textarea").GetAttribute("value"));
    }

    [Fact]
    public async Task APageThatHandsBackWhatItHeardPutsNothing()
    {
        var field = Draw();
        await AskAsync(field, "level", 5);
        await AskAsync(field, "level ", 6);

        field.SetParametersAndRender(parameters => parameters.Add(each => each.Value, "level"));
        field.SetParametersAndRender(parameters => parameters.Add(each => each.Value, "level "));

        Assert.Equal("1", field.Find(".piu-filterfield").GetAttribute("data-puts"));
    }

    [Fact]
    public async Task ANewTextWhileSomebodyIsInTheFieldAsksForTheListAtItsEnd()
    {
        var field = Draw();
        await AskAsync(field, "level = S20", 11, finger: true);

        field.SetParametersAndRender(parameters => parameters.Add(each => each.Value, "level = S21"));

        Assert.Equal((11, FilterWish.Next, true), (_asked[^1].Caret, _asked[^1].Wish, _asked[^1].Finger));
        await AskAsync(field, "level = S21", null, leaves: true);
        field.SetParametersAndRender(parameters => parameters.Add(each => each.Value, S20));
        Assert.Null(_asked[^1].Caret);
    }

    [Fact]
    public async Task ThePagesOwnButtonRunsWhatStandsThereOrTheFieldSaysWhyNot()
    {
        var runs = new List<FilterRun>();
        var field = Draw(onRun: runs.Add);
        await AskAsync(field, "bpm >= 180", 10);

        Assert.True(await field.InvokeAsync(field.Instance.RunAsync));
        Assert.True(Answer(field).GetProperty("ran").GetBoolean());
        await AskAsync(field, "level = S20 and passed", 22);
        Assert.False(await field.InvokeAsync(field.Instance.RunAsync));

        Assert.True(Answer(field).GetProperty("goesOn").GetBoolean());
        Assert.Equal((22, 0, " ", 23), Change(field));
        Assert.Empty(runs);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-015")]
    [InlineData("bpm >= 180", true)]
    [InlineData("level = S20 and passed", false)]
    public async Task WhoeverLeavesByPressingThePagesButtonDoesntTakeItsAnswerAway(string text, bool runs)
    {
        var waiting = new List<(FilterQuestion Question, CancellationToken Token, TaskCompletionSource<FilterHelp> Answer)>();
        var field = Draw((question, token) =>
        {
            if (question.Wish != FilterWish.Run) return SampleHelp.AnswerAsync(question, token);
            waiting.Add((question, token, new TaskCompletionSource<FilterHelp>()));
            return waiting[^1].Answer.Task;
        });
        await AskAsync(field, text, text.Length);

        var ran = field.InvokeAsync(field.Instance.RunAsync);
        await AskAsync(field, text, null, leaves: true);
        Assert.False(waiting[0].Token.IsCancellationRequested);
        Assert.Equal(FilterWish.Run, _asked[^1].Wish);
        await waiting[0].Answer.SetAndSettleAsync(SampleHelp.Answer(waiting[0].Question));

        Assert.Equal(runs, await ran);
        Assert.Equal((_number, runs, !runs), (Answer(field).GetProperty("number").GetInt32(), Answer(field).TryGetProperty("ran", out _), Answer(field).TryGetProperty("goesOn", out _)));
        await AskAsync(field, text, null, leaves: true);
        Assert.Equal(FilterWish.Fits, _asked[^1].Wish);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-015")]
    public async Task AnotherTextThanTheOneThatRunsIsAskedAboutAlsoByWhoeverLeaves()
    {
        var field = Draw((question, token) => question.Wish == FilterWish.Run ? Task.Delay(Timeout.Infinite, token).ContinueWith<FilterHelp>(_ => throw new OperationCanceledException(token), TaskScheduler.Default) : SampleHelp.AnswerAsync(question, token));
        await AskAsync(field, "bpm >= 18", 9);

        var ran = field.InvokeAsync(field.Instance.RunAsync);
        await AskAsync(field, "bpm >= 180", null, leaves: true);

        Assert.False(await ran);
        Assert.Equal("1,680 charts", field.Find(".f-count").TextContent);
    }

    [Fact]
    public async Task AQuestionHoldsFourThousandLettersAtMostAndItsPlacesLieInThem()
    {
        var field = Draw();

        await AskAsync(field, new string('x', 30_000), 16_000, pressed: (3_990, 5_000));

        Assert.Equal((4_000, 4_000, new FilterPlace(3_990, 4_000)), (_asked[^1].Text.Length, _asked[^1].Caret, _asked[^1].Pressed));
        Assert.Equal(4_000, _heard[^1].Length);
        await AskAsync(field, "level", -1, pressed: (-2, 9));
        Assert.Equal((0, new FilterPlace(0, 5)), (_asked[^1].Caret, _asked[^1].Pressed));
        await AskAsync(field, "level", null);
        Assert.Equal((null, null), (_asked[^1].Caret, _asked[^1].Pressed));
    }

    [Fact]
    public async Task TheLastThreeFiltersThatRanGoAlongTheNewestFirst()
    {
        var field = Draw();

        foreach (var filter in new[] { "bpm >= 130", "bpm >= 150", "bpm >= 170", "bpm >= 150", "bpm >= 180", "" }) await AskAsync(field, filter, filter.Length, FilterWish.Run);
        await AskAsync(field, "", 0);

        Assert.Equal(["bpm >= 180", "bpm >= 150", "bpm >= 170"], _asked[^1].Recent);
    }

    [Fact]
    public async Task HowToFilterIsThereOnlyWithADialogBehindIt()
    {
        var (with, without) = (Draw(guide: "guide"), Draw());
        await AskAsync(with, "", 0);
        await AskAsync(without, "", 0);

        Assert.Equal(["", "#guide"], with.FindAll(".f-row[data-is=way]").Select(row => row.GetAttribute("data-opens")));
        Assert.Equal([""], without.FindAll(".f-row[data-is=way]").Select(row => row.GetAttribute("data-opens")));
    }

    [Fact]
    public async Task WordsGoInAsTextWhateverIsInThem()
    {
        const string bad = "<b onclick=\"x\">'</b>";
        var field = Draw((question, _) => Task.FromResult(new FilterHelp(question.Text, [new FilterPiece(question.Text)])
        {
            Example = bad, Words = [new FilterWord(bad, bad)], Wrong = new FilterProblem([new FilterPlace(0, 1)], [new FilterPiece(bad)], [new FilterMend([new FilterPiece(bad)], bad)]),
            List = new FilterOffers(FilterShape.Rows, [new OfferGroup(bad, [new FilterOffer(bad, [new FilterPiece(bad, FilterInk.Value)]) { Sample = bad, Name = bad, Says = bad, Group = bad, Found = [new FilterPiece(bad)], Takes = new FilterText(bad, 1) }])]) { Head = [new FilterPiece(bad)], Hint = [new FilterPiece(bad)] }
        }));

        await AskAsync(field, bad, 3);

        Assert.Empty(field.FindAll("b[onclick]"));
        Assert.Equal(bad, field.Find(".f-row").GetAttribute("data-id"));
        Assert.Equal(bad, field.Find(".f-row .f-main").TextContent);
    }

    [Fact]
    public async Task ADescriptionOfAChipIsInItsTipUntilTheListIsShort()
    {
        var chips = SampleHelp.Answer(new FilterQuestion("skill in (", 10)).List!;
        var field = Draw((question, _) => Task.FromResult(new FilterHelp(question.Text, []) { List = question.Text.Length > 0 ? chips with { Groups = [new OfferGroup(null, chips.Groups[0].Offers.Take(4).ToArray())] } : chips }));

        await AskAsync(field, "", 0);
        Assert.Equal(("You turn sideways", 0), (field.Find(".f-row").GetAttribute("data-tip"), field.FindAll(".f-row .f-says").Count));
        await AskAsync(field, "s", 1);
        Assert.Equal((null, 4), (field.Find(".f-row").GetAttribute("data-tip"), field.FindAll(".f-row .f-says").Count));
    }

    [Theory]
    [InlineData("level = S2", "level = S20 ", 10, 0, "0 ")]
    [InlineData("aba", "aa", 1, 1, "")]
    [InlineData("aa", "aaa", 2, 0, "a")]
    [InlineData("", "", 0, 0, "")]
    [InlineData("\U0001F600", "\U0001F601", 0, 2, "\U0001F601")]
    [InlineData("\U0001F600", "\U0001FA00", 0, 2, "\U0001FA00")]
    public async Task APressWritesTheSmallestChangeThatLeavesNoLetterInHalves(string was, string to, int from, int cut, string letters)
    {
        var field = Draw((question, _) => Task.FromResult(new FilterHelp(question.Text, [new FilterPiece(question.Text)]) { Note = new FilterNote([], [new FilterMend([new FilterPiece("Mend")], to)]) }));

        await AskAsync(field, was, 0);

        Assert.Equal(($"{from} {cut} {to.Length - from - letters.Length}", letters), (field.Find(".f-mend").GetAttribute("data-takes"), field.Find(".f-mend").GetAttribute("data-writes")));
    }

    private IRenderedComponent<FilterField> Draw(Func<FilterQuestion, CancellationToken, Task<FilterHelp>>? ask = null, string value = "", Action<FilterRun>? onRun = null, Action<string?>? onLook = null, string? guide = null) => RenderComponent<FilterField>(parameters =>
    {
        parameters.Add(field => field.Label, "Filter charts").Add(field => field.Value, value).Add(field => field.Guide, guide).Add(field => field.ValueChanged, _heard.Add).Add(field => field.Ask, (question, token) =>
        {
            _asked.Add(question);
            return (ask ?? SampleHelp.AnswerAsync)(question, token);
        });
        if (onRun != null) parameters.Add(field => field.OnRun, onRun);
        if (onLook != null) parameters.Add(field => field.OnLook, onLook);
    });

    private Task AskAsync(IRenderedComponent<FilterField> field, string text, int? caret, FilterWish wish = FilterWish.Fits, string? before = null, (int From, int To)? pressed = null, bool keeps = false, bool leaves = false, bool isLaid = false, bool finger = false, int? mended = null, bool? fields = null, int? put = null) =>
        field.Find(".piu-filterfield").TriggerEventAsync("onfilterasked", new FilterAskedEventArgs
        {
            Put = put ?? int.Parse(field.Find(".piu-filterfield").GetAttribute("data-puts")!), Number = ++_number, Text = text, Caret = caret, Wish = wish, Before = before, From = pressed?.From, To = pressed?.To, Keeps = keeps, Leaves = leaves, IsLaid = isLaid, Finger = finger, Mended = mended, Fields = fields
        });

    private static string AsRead(IElement row) => string.Join(" ", row.Children.Select(part => part.TextContent.Trim()));

    private static Task LookAsync(IRenderedComponent<FilterField> field, string id) => field.Find(".piu-filterfield").TriggerEventAsync("onfilterasked", new FilterAskedEventArgs { Put = 1, Looks = id });

    private static JsonElement Answer(IRenderedComponent<FilterField> field) => JsonDocument.Parse(field.Find(".piu-filterfield").GetAttribute("data-answer")!).RootElement;

    private static (int From, int Cut, string? Letters, int Caret) Change(IRenderedComponent<FilterField> field) => (Answer(field).GetProperty("from").GetInt32(), Answer(field).GetProperty("cut").GetInt32(), Answer(field).GetProperty("letters").GetString(), Answer(field).GetProperty("caret").GetInt32());
}

internal static class Settling
{
    public static async Task SetAndSettleAsync<T>(this TaskCompletionSource<T> source, T result)
    {
        source.SetResult(result);
        await Task.Yield();
    }
}
