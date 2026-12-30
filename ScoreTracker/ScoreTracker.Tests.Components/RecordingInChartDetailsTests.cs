using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartDetails;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.Web.Components.ChartDetailsDialog;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public sealed class RecordingInChartDetailsTests : OneChartTestBase
{
    private const string NothingTapped = "";
    private const string AnImportRuns = "An import is running on this mix. Save again once it finishes.";
    private const string ItFailed = "There was an error while recording the score";

    private readonly Dictionary<Guid, RecordedPhoenixScore?> _records = [];
    private readonly List<UpdatePhoenixBestAttemptCommand> _saved = [];

    private Func<Task> _theLedger = () => Task.CompletedTask;

    public RecordingInChartDetailsTests()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync((GetPhoenixRecordQuery q, CancellationToken _) => _records.GetValueOrDefault(q.ChartId));
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Returns(async (UpdatePhoenixBestAttemptCommand save, CancellationToken _) =>
        {
            _saved.Add(save);
            await _theLedger();
            _records[save.ChartId] = new RecordedPhoenixScore(save.ChartId, save.Score, save.Plate, save.IsBroken, When.AddDays(1));
            return new ScoreSaveResult(save.ChartId, ScoreSaveChange.None);
        });
        Mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetScoresAmongPeersQuery q, CancellationToken _) => ScoresAmongPeers.None with { Standings = q.Scores.Distinct().ToDictionary(score => score, score => Among(score < 990_000 ? 10 : 3)) });
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetScoreWorthsQuery q, CancellationToken _) => new ScoreWorths(q.Scores.Distinct().ToDictionary(score => score, score => new ScoreWorth(WorthOf(score), WorthOf(score) - Now(q.ChartId), 1)), null));
    }

    [Theory]
    [Trait("Verifies", "RECORD-014")]
    [Trait("Verifies", "DETAILS-002")]
    [InlineData(MixEnum.Phoenix2, "991204", "Superb Game", 991_204, PhoenixPlate.SuperbGame, false)]
    [InlineData(MixEnum.Phoenix, "845000", NothingTapped, 845_000, null, true)]
    [InlineData(MixEnum.RiseArcade, "1000000", NothingTapped, 1_000_000, PhoenixPlate.PerfectGame, false)]
    [InlineData(MixEnum.Rise, "930000", "Passed", 930_000, null, false)]
    [InlineData(MixEnum.Rise, "930000", NothingTapped, 930_000, null, true)]
    [InlineData(MixEnum.Rise, "991204", "Superb Game", 991_204, PhoenixPlate.SuperbGame, false)]
    public async Task ATapIsAPassAndNothingTappedABrokenRunOnTheMixTheDialogShows(MixEnum mix, string typed, string tapped, int score, PhoenixPlate? plate, bool isBroken)
    {
        var dialog = Open(mix: mix);

        await RecordAsync(dialog, typed, tapped);

        Assert.Equal([new UpdatePhoenixBestAttemptCommand(NineteenFifty.Id, isBroken, score, plate, Mix: mix)], _saved);
        Assert.Contains($"{score:N0}", Plain(dialog, ".piu-result"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-014")]
    [InlineData("", false)]
    [InlineData("12640500", true)]
    public async Task OnXxTheLetterIsSavedAndTheNumberOnlyWhereThereIsOne(string typed, bool isBroken)
    {
        var dialog = Open(mix: MixEnum.XX);
        await PressAsync(dialog, "[data-record]");
        await dialog.Find(".piu-rec").SubmitAsync();
        Mediator.Verify(m => m.Send(It.IsAny<UpdateXXBestAttemptCommand>(), It.IsAny<CancellationToken>()), Times.Never);

        await TypeAsync(dialog, typed);
        await TapAsync(dialog, "S");
        if (isBroken) await dialog.Find(".piu-rec .broke input").ChangeAsync(new ChangeEventArgs { Value = true });
        await dialog.Find(".piu-rec").SubmitAsync();

        Mediator.Verify(m => m.Send(new UpdateXXBestAttemptCommand(NineteenFifty.Id, XXLetterGrade.S, isBroken, typed == "" ? null : XXScore.From(int.Parse(typed)), MixEnum.XX), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(_saved);
    }

    [Theory]
    [Trait("Verifies", "RECORD-014")]
    [InlineData(MixEnum.Phoenix2, 988_643, PhoenixPlate.MarvelousGame, "988,643", "Marvelous Game", "The same as your score")]
    [InlineData(MixEnum.Phoenix, 970_512, null, "970,512", null, "Replaces a pass")]
    [InlineData(MixEnum.Rise, 985_204, null, "985,204", "Passed", "The same as your score")]
    [InlineData(MixEnum.Phoenix, null, PhoenixPlate.FairGame, "", "Fair Game", "")]
    public async Task ItOpensOnTheirRecordAndWhatGoesIsSaidBeforeThePress(MixEnum mix, int? score, PhoenixPlate? plate, string number, string? tapped, string line)
    {
        _records[NineteenFifty.Id] = new RecordedPhoenixScore(NineteenFifty.Id, score is { } known ? PhoenixScore.From(known) : null, plate, false, When);
        var dialog = Open(mix: mix);

        await PressAsync(dialog, "[data-record]");

        Assert.Equal((number, tapped, line), (Typed(dialog), dialog.FindAll(".piu-rec .pick > [data-on]").SingleOrDefault()?.GetAttribute("value"), Plain(dialog, ".piu-rec .line")));
        Assert.Equal("form", dialog.Find("dialog[data-cd]").GetAttribute("data-doing"));
        Assert.Empty(dialog.FindAll(".cd-yours, .cd-known, .cd-acts"));
        Assert.Equal(2, dialog.FindAll(".cd-film, .cd-about").Count);
    }

    [Fact]
    [Trait("Verifies", "RECORD-014")]
    public async Task CancelPutsTheScoreBackAndTheQuestionFitsWhatIsHalfDone()
    {
        _records[NineteenFifty.Id] = Best(988_643);
        var dialog = Open();
        Assert.Equal(("Discard this comment?", null), Asked());

        await PressAsync(dialog, "[data-record]");
        Assert.Equal(("Leave without saving?", "Your score stays as it is."), Asked());
        Assert.Equal(".piu-rec", dialog.Find(".foot > .piu-btn[data-kind=quiet]").GetAttribute("data-leaves"));
        await PressAsync(dialog, ".foot > .piu-btn[data-kind=quiet]");

        Assert.Equal(("Discard this comment?", null), Asked());
        Assert.Contains("988,643", Plain(dialog, ".cd-yours"));
        Assert.Empty(_saved);

        (string?, string?) Asked() => (dialog.FindComponent<Dialog>().Instance.Ask, dialog.FindComponent<Dialog>().Instance.AskNote);
    }

    [Fact]
    public void AVisitorHasNothingToRecordWith()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(false);

        Assert.Empty(Open().FindAll("[data-record]"));
    }

    [Fact]
    [Trait("Verifies", "RECORD-015")]
    [Trait("Verifies", "RECORD-008")]
    [Trait("Verifies", "HISTORY-016")]
    public async Task TheGoalReachedLeadsAndDoneGoesBackToEverythingAsItIsNow()
    {
        var (plays, told) = (new List<ScoreJournalEntry> { APlay(988_643) }, new List<ChartScored>());
        _records[NineteenFifty.Id] = Best(988_643);
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => plays.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => [On(Guid.NewGuid(), "PlayerTwo", 990_500), On(Owner.Id, "Owner", _records[NineteenFifty.Id]!.Score!.Value)]);
        var dialog = Open(more: p => p.Add(d => d.Score, Best(988_643)).Add(d => d.Standing, Among(10)).Add(d => d.OnScored, told.Add));
        await PressAsync(dialog, "[role=tab]:last-child");
        await PressAsync(dialog, "[role=tab]");
        Assert.Equal("You’re #2 of 2", Plain(dialog, ".cd-line .many"));
        await PressAsync(dialog, ".cd-yours .stop input[value=SSS]");
        _theLedger = () =>
        {
            plays.Add(APlay(991_204));
            return Task.CompletedTask;
        };

        await RecordAsync(dialog, "991204", "Superb Game");

        Assert.Equal("result", dialog.Find("dialog[data-cd]").GetAttribute("data-doing"));
        Assert.Equal(("What you aimed forSSS", "991,204"), (Plain(dialog, ".piu-result .say"), Plain(dialog, ".piu-result .now .n")));
        Assert.Equal(["+2,561 was 988,643", "351 worth", "+2.5 PUMBILITY"], dialog.FindAll(".piu-result .gains > div").Select(gain => $"{gain.QuerySelector("dd")!.TextContent} {gain.QuerySelector("dt")!.TextContent}"));
        Assert.Equal("12 Greats from SSS+", Plain(dialog, ".piu-result .next"));
        Assert.Equal((new ChartScored(NineteenFifty.Id, MixEnum.Phoenix2, new OwnBest(_records[NineteenFifty.Id], null), Among(3)), 0), (told.Single(), dialog.FindAll("[data-record]").Count));

        await PressAsync(dialog, ".piu-result .piu-btn[data-kind=primary]");

        Assert.Contains("991,204#4 of 27", Plain(dialog, ".cd-yours > .now"));
        Assert.DoesNotContain("988,643", Plain(dialog, ".cd-yours"));
        Assert.Equal((991_204, "SSS+"), (dialog.FindComponent<GradeGoals>().Instance.Best, dialog.FindComponent<GradeGoals>().Instance.Value));
        Assert.Equal("You’re #1 of 2", Plain(dialog, ".cd-line .many"));
        Assert.Contains("991,204", Plain(dialog, "[data-panel=History] tbody tr .got"));
        Assert.Single(dialog.FindAll("[data-record]"));
    }

    [Fact]
    [Trait("Verifies", "RECORD-015")]
    [Trait("Verifies", "HISTORY-016")]
    public async Task AFirstScoreBringsHistoryAndLeavesTheTabThatIsOpen()
    {
        UiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("History");
        Mediator.Setup(m => m.Send(It.IsAny<GetChartScoreJourneyQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _saved.Select(save => APlay(save.Score!.Value)).ToArray());
        var dialog = Open();
        Assert.DoesNotContain("History", Tabs());

        await RecordAsync(dialog, "955000", "Fair Game");

        Assert.Equal(("History", "Scores"), (Tabs()[^1], Plain(dialog, "[role=tab][aria-selected=true]")));
        await PressAsync(dialog, "[role=tab]:last-child");
        Assert.EndsWith("955,000", Plain(dialog, "[data-panel=History] tbody tr .got"));

        string[] Tabs() => dialog.FindAll("[role=tab]").Select(Plain).ToArray();
    }

    [Fact]
    [Trait("Verifies", "RECORD-015")]
    public async Task AFirstPassUnderEveryOtherIsMarkedAndCountedInTheGrades()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PopulationVerdict(20, .85) { PassesByGrade = new Dictionary<PhoenixLetterGrade, int> { [PhoenixLetterGrade.SS] = 7, [PhoenixLetterGrade.AA] = 10 } }]);
        var dialog = OpenOn(DetailsTab.Stats);
        Assert.Equal("Half of them have AA or better.", Plain(dialog, ".piu-graphcard .answer"));

        await RecordAsync(dialog, "612000", "Rough Game");

        Assert.Equal("18 of 18 have C or better, and so do you.", Plain(dialog, ".piu-graphcard .answer"));
    }

    [Fact]
    [Trait("Verifies", "RECORD-015")]
    public async Task ABrokenRunOverAPassShowsTheRunAndNothingOfWhatAPassBrings()
    {
        _records[NineteenFifty.Id] = Best(984_156);
        var dialog = Open();
        await PressAsync(dialog, ".cd-yours .stop input[value='SS+']");

        await RecordAsync(dialog, "991204", NothingTapped);

        Assert.Equal("Replaced 984,156", Plain(dialog, ".piu-result .plain"));
        Assert.Empty(dialog.FindAll(".piu-result :is(.gains, .moment, .next)"));
        await PressAsync(dialog, ".piu-result .piu-btn[data-kind=primary]");
        Assert.Contains("You haven’t passed it yet", Plain(dialog, ".cd-yours"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-015")]
    [InlineData(null, "3 Greats from SS+")]
    [InlineData("SSS", "18 Greats from SSS")]
    public async Task AGoalThatWasNotReachedStaysTheNextOne(string? aim, string next)
    {
        _records[NineteenFifty.Id] = Best(980_000);
        var dialog = Open();
        if (aim != null) await dialog.Find($".cd-yours .stop input[value='{aim}']").ChangeAsync(new ChangeEventArgs { Value = aim });

        await RecordAsync(dialog, "984156", "Marvelous Game");

        Assert.Empty(dialog.FindAll(".piu-result .moment"));
        Assert.Equal(next, Plain(dialog, ".piu-result .next"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-015")]
    [InlineData("988643", "Marvelous Game")]
    [InlineData("000000", NothingTapped)]
    public async Task ASaveThatChangedNothingSaysSo(string typed, string tapped)
    {
        _records[NineteenFifty.Id] = Best(988_643);
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoreSaveResult(NineteenFifty.Id, ScoreSaveChange.None));
        var dialog = Open();

        await RecordAsync(dialog, typed, tapped);

        Assert.Equal(("988,643", "Same as before. Nothing changed"), (Plain(dialog, ".piu-result .now .n"), Plain(dialog, ".piu-result .plain")));
        Assert.DoesNotContain("PUMBILITY", Plain(dialog, ".piu-result .gains"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-006")]
    [Trait("Verifies", "RECORD-007")]
    [InlineData(true, AnImportRuns)]
    [InlineData(false, ItFailed)]
    public async Task WhatIsNotSavedSaysWhyAndWhatWasTypedStaysToSaveAgain(bool anImportRuns, string says)
    {
        _records[NineteenFifty.Id] = Best(984_156);
        var dialog = Open();
        Mediator.Setup(m => m.Send(new GetImportInProgressQuery(Owner.Id, MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync(anImportRuns);
        if (!anImportRuns) _theLedger = () => throw new InvalidOperationException("Raw words");

        await RecordAsync(dialog, "991,204", "Superb Game");

        Assert.Equal((says, "991,204", "Superb Game"), (Plain(dialog, ".piu-rec [role=alert]"), Typed(dialog), dialog.Find(".piu-rec .pick > [data-on]").GetAttribute("value")));
        Assert.Equal((anImportRuns ? 0 : 1, 984_156), (_saved.Count, (int)_records[NineteenFifty.Id]!.Score!.Value));
        Assert.DoesNotContain("Raw words", dialog.Markup);

        Mediator.Setup(m => m.Send(It.IsAny<GetImportInProgressQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _theLedger = () => Task.CompletedTask;
        await dialog.Find(".piu-rec").SubmitAsync();
        Assert.Contains("991,204", Plain(dialog, ".piu-result"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-014")]
    [Trait("Verifies", "RECORD-007")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WhoeverClosesItWhileItSavesHasTheScoreSavedOnceOrHearsThatItIsNot(bool fails)
    {
        var (ledger, told) = (new TaskCompletionSource(), 0);
        _theLedger = () => ledger.Task;
        var dialog = Open(more: p => p.Add(d => d.OnScored, _ => told++));
        await PressAsync(dialog, "[data-record]");
        await TypeAsync(dialog, "991204");
        var (first, second) = (dialog.Find(".piu-rec").SubmitAsync(), dialog.Find(".piu-rec").SubmitAsync());
        Assert.True(dialog.Find(".foot > .piu-btn[data-kind=quiet]").HasAttribute("disabled"));

        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, false));
        await dialog.InvokeAsync(() =>
        {
            if (fails) ledger.SetException(new InvalidOperationException("Raw words"));
            else ledger.SetResult();
        });
        await Task.WhenAll(first, second);

        Assert.Single(_saved);
        Assert.Equal(fails ? (0, 1) : (1, 0), (told, JSInterop.Invocations["PIU.toast"].Count(toast => $"{toast.Arguments[1]}".Contains(ItFailed))));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, true));
        Assert.Empty(dialog.FindAll(".piu-rec, .piu-result"));
        Assert.Equal(!fails, Plain(dialog, ".cd-yours").Contains("991,204"));
    }

    [Fact]
    [Trait("Verifies", "RECORD-015")]
    public async Task AScoreSavedOnAChartSteppedIntoStandsInItsRowOnTheOneItCameFrom()
    {
        var kugutsu = Named("Kugutsu", 21);
        AreAlike((kugutsu, .8));
        _records[NineteenFifty.Id] = Best(984_156);
        _records[kugutsu.Id] = Best(912_345, on: kugutsu);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([_records[kugutsu.Id]!]);
        var dialog = OpenOn(DetailsTab.Stats);
        Assert.Contains("912,345", Plain(dialog, ".like .piu-chartrow"));
        await dialog.InvokeAsync(() => dialog.FindComponent<ChartRow>().Instance.OnOpen.InvokeAsync());
        Assert.StartsWith("Back to 1950Kugutsu", Plain(dialog, ".titles"));

        await RecordAsync(dialog, "955000", "Fair Game");
        await PressAsync(dialog, ".foot > .piu-walk");

        Assert.Contains("955,000", Plain(dialog, ".like .piu-chartrow"));
        Assert.Contains("984,156", Plain(dialog, ".cd-yours"));
        Assert.Empty(dialog.FindAll(".piu-result"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-015")]
    [Trait("Verifies", "DETAILS-015")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AScoreSavedOnAChartSteppedIntoMovesThePlaceOfTheOneItCameFrom(bool endsAfterGoingBack)
    {
        var (kugutsu, ledger) = (Named("Kugutsu", 21), new TaskCompletionSource());
        AreAlike((kugutsu, .8));
        _records[NineteenFifty.Id] = Best(984_156);
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetScoreWorthsQuery q, CancellationToken _) => new ScoreWorths(q.Scores.Distinct().ToDictionary(score => score,
                score => new ScoreWorth(WorthOf(score), 0, 1 + _records.Count(other => other.Key != q.ChartId && other.Value?.Score > score))), null));
        var dialog = OpenOn(DetailsTab.Stats);
        Assert.EndsWith("#1 in your top 50", Plain(dialog, ".cd-yours .worth"));
        await dialog.InvokeAsync(() => dialog.FindComponent<ChartRow>().Instance.OnOpen.InvokeAsync());

        if (endsAfterGoingBack) _theLedger = () => ledger.Task;
        var saving = RecordAsync(dialog, "991204", "Superb Game");
        if (endsAfterGoingBack) await PressAsync(dialog, ".titles .where");
        await dialog.InvokeAsync(ledger.SetResult);
        await saving;
        if (!endsAfterGoingBack) await PressAsync(dialog, ".foot > .piu-walk");

        Assert.Contains("984,156", Plain(dialog, ".cd-yours"));
        Assert.EndsWith("#2 in your top 50", Plain(dialog, ".cd-yours .worth"));
    }

    [Theory]
    [Trait("Verifies", "RECORD-015")]
    [Trait("Verifies", "CHARTLB-020")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ABoardThatFailsAfterASaveComesBackWithTheNewScore(bool byAnotherBoard)
    {
        var isDown = false;
        _records[NineteenFifty.Id] = Best(984_156);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => isDown ? throw new InvalidOperationException() : [On(Guid.NewGuid(), "PlayerTwo", 990_500), On(Owner.Id, "Owner", _records[NineteenFifty.Id]!.Score!.Value)]);
        Mediator.Setup(m => m.Send(It.IsAny<GetCompetitivePlayersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Owner.Id]);
        var dialog = Open();
        await dialog.Find(".cd-line .whose").PointerDownAsync(new PointerEventArgs());
        Assert.Equal("You’re #2 of 2", Plain(dialog, ".cd-line .many"));

        isDown = true;
        await RecordAsync(dialog, "991204", "Superb Game");
        Assert.Single(dialog.FindAll(".cd-panel .piu-notice"));
        isDown = false;
        if (byAnotherBoard) await dialog.Find(".cd-line select").ChangeAsync(new ChangeEventArgs { Value = "Competitive level ±0.5" });
        else await PressAsync(dialog, ".cd-panel .piu-notice button");

        Assert.Equal(byAnotherBoard ? "You’re #1 of 1" : "You’re #1 of 2", Plain(dialog, ".cd-line .many"));
        Assert.Contains("991,204", Plain(dialog, ".piu-board > .row[data-you], .piu-board > .row"));
    }

    [Fact]
    public async Task RecordPressedBeforeTheirRecordIsThereWaitsForIt()
    {
        var record = new TaskCompletionSource<RecordedPhoenixScore?>();
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>())).Returns(record.Task);
        var dialog = Open();

        var press = PressAsync(dialog, "[data-record]");
        Assert.Empty(dialog.FindAll(".piu-rec"));
        await dialog.InvokeAsync(() => record.SetResult(Best(984_156)));
        await press;

        Assert.Equal("984,156", Typed(dialog));
        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WhatIsPutInIsNotReplacedByAnAnswerThatWasOnItsWay()
    {
        var (answer, late) = (new Answer<string>(), new TaskCompletionSource<string?>());
        var coming = answer.ComeAsync(() => late.Task);

        answer.Put("new");
        late.SetResult("old");
        await coming;

        Assert.Equal(("new", true, false), (answer.Value, answer.IsHere, answer.IsStillToAsk));
    }

    private static double WorthOf(PhoenixScore score) => score / 1000d - 640;

    private double Now(Guid chart) => _records.GetValueOrDefault(chart) is { IsBroken: false, Score: { } score } ? WorthOf(score) : 0;

    private static PeerStanding Among(int better) => new(30, 26, better, 0, 0, [], null);

    private static ScoreJournalEntry APlay(int score) => new(When, ScoreJournalEntry.ManualSource, Owner.Id, NineteenFifty.Id, score, PhoenixPlate.SuperbGame, false, MixEnum.Phoenix2);

    private static string? Typed(IRenderedFragment dialog) => dialog.Find(".piu-rec .digits > input").GetAttribute("value");

    private static Task PressAsync(IRenderedFragment dialog, string what) => dialog.Find(what).ClickAsync(new MouseEventArgs());

    private static Task TypeAsync(IRenderedFragment dialog, string text) => dialog.Find(".piu-rec .digits > input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task TapAsync(IRenderedFragment dialog, string plate) => dialog.Find(plate == NothingTapped ? ".piu-rec .set > [data-none]" : $".piu-rec .pick > [value='{plate}']").ChangeAsync(new ChangeEventArgs { Value = plate });

    private static async Task RecordAsync(IRenderedFragment dialog, string typed, string tapped)
    {
        await PressAsync(dialog, "[data-record]");
        await TypeAsync(dialog, typed);
        await TapAsync(dialog, tapped);
        await dialog.Find(".piu-rec").SubmitAsync();
    }
}
