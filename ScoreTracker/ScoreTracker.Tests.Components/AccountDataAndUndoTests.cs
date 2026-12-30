using System.Text;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Pages.YourData;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using Checkbox = ScoreTracker.Components.Checkbox;

namespace ScoreTracker.Tests.Components;

public sealed class AccountDataAndUndoTests : AccountTestBase
{
    private const string Gone = "That session can’t be undone. It’s gone from the list, so it was probably undone somewhere else.";

    private static readonly ScoreSessionRecord Import = Session(12, 29, new DateTimeOffset(2026, 12, 22, 19, 42, 0, TimeSpan.Zero));
    private static readonly ScoreSessionRecord Typed = Session(1, 2, new DateTimeOffset(2026, 12, 19, 23, 5, 0, TimeSpan.Zero), ScoreJournalEntry.ManualSource, MixEnum.Phoenix);
    private static readonly ScoreSessionRecord Upload = Session(1, 0, new DateTimeOffset(2026, 12, 14, 21, 18, 0, TimeSpan.Zero), ScoreJournalEntry.CsvSource);
    private static readonly ScoreSessionRecord TooOld = Session(4, 0, ScoreSessionRecord.UndoFloor.AddMinutes(-1));

    private readonly List<Chart> _charts = new();
    private readonly List<ScoreSessionUndoChange> _changes = new();
    private List<ScoreSessionRecord> _sessions = [Import, Typed, Upload, TooOld];

    public AccountDataAndUndoTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreSessionsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _sessions.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<GetMixesWithScoresQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Kept(MixEnum.XX, 412), Kept(MixEnum.Phoenix, 1876), Kept(MixEnum.Phoenix2, 2314), Kept(MixEnum.Rise, 0), Kept(MixEnum.Prime2, 6) });
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreSessionUndoChangesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<IReadOnlyList<ScoreSessionUndoChange>?> query, CancellationToken _) =>
                _sessions.Any(s => s.Id == ((GetScoreSessionUndoChangesQuery)query).SessionId) ? _changes.ToArray() : null);
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>())).ReturnsAsync(() => _charts.ToArray());
        Mediator.Setup(m => m.Send(It.IsAny<UndoScoreSessionCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<ScoreSessionUndoResult> command, CancellationToken _) =>
                new ScoreSessionUndoResult(_sessions.RemoveAll(s => s.Id == ((UndoScoreSessionCommand)command).SessionId) > 0 ? ScoreSessionUndoOutcome.Undone : ScoreSessionUndoOutcome.NotFound));
    }

    private static ScoreSessionRecord Session(int fresh, int better, DateTimeOffset began, string source = ScoreJournalEntry.OfficialImportSource, MixEnum mix = MixEnum.Phoenix2)
    {
        var isImport = source == ScoreJournalEntry.OfficialImportSource;
        return new ScoreSessionRecord(Guid.NewGuid(), MyId, mix, source, isImport ? "NIGHTJAR" : null, isImport ? "made-up-card" : null, began, began, fresh + better, fresh, better);
    }

    private static MixScoreCount Kept(MixEnum mix, int count) => new(mix, count, false);

    private void Changes(ScoreAfterUndo after, string song, int level, int? now, int? then, bool isBroken = false)
    {
        var chart = ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, song, ChartType.Double, level);
        _charts.Add(chart);
        _changes.Add(new ScoreSessionUndoChange(chart.Id, after, Of(now, false), Of(then, isBroken)));

        RecordedPhoenixScore? Of(int? score, bool broken) => score is { } points ? new RecordedPhoenixScore(chart.Id, points, null, broken, Import.StartedAt) : null;
    }

    private void AnOrdinaryImport()
    {
        Changes(ScoreAfterUndo.GoesAway, "Hi Bi", 22, 984_877, null);
        Changes(ScoreAfterUndo.Stays, "Darkside", 21, 985_045, 985_045);
        Changes(ScoreAfterUndo.GoesBack, "ALiVE", 21, 992_458, 991_000);
        Changes(ScoreAfterUndo.GoesBack, "Star Command", 23, 971_066, 700_000, true);
        Changes(ScoreAfterUndo.GoesBack, "Showdown", 20, null, 978_864);
        Changes(ScoreAfterUndo.GoesBack, "Conflict", 19, 950_000, 940_000);
        Changes(ScoreAfterUndo.GoesAway, "The Reverie", 20, 989_982, null);
    }

    private static string Corner(IRenderedFragment page) => page.Find(".ac-pane figcaption [role=status]").TextContent.Trim();

    private static string Heading(IRenderedFragment page) => page.Find(".ac-pane figcaption b").TextContent;

    private static string InTheWindow(IRenderedFragment page) => page.Find(".ac-pane .ac-none").TextContent.Trim();

    private static string Flat(IElement element) => string.Join(" ", element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static string[] Rows(IRenderedFragment page) => page.FindAll(".ac-every .piu-listrow")
        .Select(row => string.Join(" ", new[] { ".title", ".note", ".end" }.Select(part => Flat(row.QuerySelector(part)!)))).ToArray();

    private static Task Press(IRenderedFragment page, string words) => page.FindAll(".ac-pane .piu-btn").First(button => Flat(button) == words).ClickAsync(new MouseEventArgs());

    private static Task Pick(IRenderedFragment page, int row) => page.FindAll(".ac-every button.title")[row].ClickAsync(new MouseEventArgs());

    private UndoScoreSessionCommand[] Undone => Mediator.Invocations.Select(call => call.Arguments[0]).OfType<UndoScoreSessionCommand>().ToArray();

    private void VerifyForgotten(Times times) => Mediator.Verify(m => m.Send(It.IsAny<ForgetAllImportCredentialsCommand>(), It.IsAny<CancellationToken>()), times);

    [Fact]
    [Trait("Verifies", "ACCOUNT-025")]
    public async Task YourDataShowsWhatIsKeptTheFilesTheThreeNewestImportsAndTheWayToDeleting()
    {
        var page = Open("/Account?open=data");

        Assert.Equal(("Scores kept, by mix", "Only you see this"), (Heading(page), Corner(page)));
        Assert.Equal(new[] { "Phoenix 2 2,314 --share:1", "Phoenix 1,876 --share:0.8107", "XX 412 --share:0.178", "Prime 2 6 --share:0.0026" },
            page.FindAll(".ac-bars > div").Select(bar => $"{bar.QuerySelector("dt img")?.GetAttribute("alt") ?? Flat(bar.QuerySelector("dt")!)} {bar.QuerySelector("b")!.TextContent} {bar.QuerySelector("i")!.GetAttribute("style")}"));
        Assert.Equal(new[]
        {
            "Download your scores scores.csv, your best scores on Phoenix 2. Switch the mix in the top bar for another. | Download Scores ",
            "Scores from XX From a file: song, difficulty, letter grade. | Upload XX Scores /UploadXXScores",
            "PIUGAME, NIGHTJAR 22 Dec 2026 UTC · Phoenix 2 · 12 new, 29 improved | Undo ",
            "Manual entry 19 Dec 2026 UTC · Phoenix · 1 new, 2 improved | Undo ",
            "CSV Upload 14 Dec 2026 UTC · Phoenix 2 · 1 new, 0 improved | Undo ",
            "Delete Scores for one mix or all of them, or your whole account. | Manage or delete my data "
        }, page.FindAll(".ac-line").Select(line => $"{string.Join(" ", line.QuerySelectorAll("p > *").Select(Flat))} | {Flat(line.QuerySelector(".piu-btn")!)} {line.QuerySelector(".piu-btn")!.GetAttribute("href")}"));
        Assert.Contains("All 4 of them", page.Find(".ac-newest").TextContent);
        await Press(page, "All 4 of them");
        Assert.Equal("Pick one below to see what undoing it does.", InTheWindow(page));
        Assert.Equal(new[] { nameof(GetMixesWithScoresQuery), nameof(GetScoreSessionsQuery) }, AskedBeside("api"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-025")]
    public void ANewPlayersDataSaysThatItIsEmptyAndHasNothingToUndo()
    {
        _sessions = [];
        Mediator.Setup(m => m.Send(It.IsAny<GetMixesWithScoresQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Kept(MixEnum.Phoenix2, 0) });

        var page = Open("/Account?open=data");

        Assert.Equal("Nothing yet. Your first import fills this.", InTheWindow(page));
        Assert.Equal("Nothing to undo yet. Every import and play session shows up here, and you can take any of them back.", page.Find(".ac-newest .ac-note").TextContent);
        Assert.DoesNotContain("of them", page.Find(".ac-newest").TextContent.Replace("any of them", ""));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-025")]
    [InlineData(1)]
    [InlineData(3)]
    public void WhereEveryImportIsListedNothingLeadsToTheRest(int imports)
    {
        _sessions = _sessions[..imports];

        var page = Open("/Account?open=data");

        Assert.Equal(Enumerable.Repeat("Undo", imports), page.FindAll(".ac-newest .piu-btn").Select(Flat));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-025")]
    public void AnImportThatIsTooOldHasNoUndoAmongTheNewestEither()
    {
        _sessions = [Import, TooOld];

        var page = Open("/Account?open=data");

        Assert.Equal(new[] { true, false }, page.FindAll(".ac-newest li").Select(line => line.QuerySelector(".piu-btn") != null));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-010")]
    [InlineData(MixEnum.Phoenix2, "Difficulty,RecordedDate,Song,IsBroken,LetterGrade,Score,Plate")]
    [InlineData(MixEnum.XX, "Difficulty,Song,LetterGrade,IsBroken,Score")]
    public async Task DownloadScoresHandsOverTheMixInView(MixEnum mix, string columns)
    {
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        var chart = ScoreFileRoundTrip.CatalogChart(mix, "Conflict", ChartType.Single, 17);
        _charts.Add(chart);
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.Mix == mix && q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(chart.Id, 991_250, null, false, Import.StartedAt) });
        Mediator.Setup(m => m.Send(It.Is<GetXXBestChartAttemptsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new BestXXChartAttempt(chart, new XXChartAttempt(XXLetterGrade.S, false, 991_250, Import.StartedAt)) });
        var helpers = JSInterop.SetupModule("./js/helpers.js");
        helpers.SetupVoid("downloadFileFromStream", _ => true).SetVoidResult();
        var page = Open("/Account?open=data");

        await Press(page, "Download Scores");

        var download = helpers.VerifyInvoke("downloadFileFromStream");
        var lines = Encoding.UTF8.GetString(ScoreFileRoundTrip.DownloadedBytes(download)).TrimStart('\uFEFF').Split("\r\n");
        Assert.Equal(("scores.csv", columns), (download.Arguments[0], lines[0]));
        Assert.Contains("Conflict", lines[1]);
        Assert.Null(page.Find(".ac-line .piu-btn").GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-025")]
    [Trait("Verifies", "ACCOUNT-020")]
    public async Task UndoBesideAnImportOpensUndoAnImportWithItPickedAndNothingIsUndoneYet()
    {
        AnOrdinaryImport();
        var page = Open("/Account?open=data");

        await Press(page, "Undo");

        Assert.Equal(("Undo an import", "Your scores, once it’s undone"), (page.Find("dialog .head h2").TextContent, Heading(page)));
        Assert.StartsWith("PIUGAME, NIGHTJAR 22 Dec 2026 UTC · Phoenix 2", Flat(page.Find("#account-setting[data-led] .ac-ask[data-from-the-top] h3[tabindex='-1']")));
        Assert.Equal("data", Assert.Single(page.FindAll(".ac-list [data-open]")).GetAttribute("data-row"));
        Assert.Contains("Address = /Account?open=undo, Row = data", Script.Invocations["show"][^1].Arguments[0]!.ToString());
        Assert.Empty(Undone);

        Assert.Equal("Your data", Flat(page.Find(".ac-up")));
        await page.Find("dialog > .head > [data-back]").ClickAsync(new MouseEventArgs());

        Assert.Equal("Scores kept, by mix", Heading(page));
        Assert.Empty(page.FindAll(".ac-up, dialog > .head > [data-back]"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    public async Task PressingTheWayBackTwiceGoesBackOnce()
    {
        var page = Open("/Account?open=undo");
        var back = page.FindComponent<ScoreTracker.Components.Dialog>().Instance.OnBack;

        await page.InvokeAsync(() => back.InvokeAsync());
        await page.InvokeAsync(() => back.InvokeAsync());

        Assert.Equal("Scores kept, by mix", Heading(page));
        Assert.Equal("data", Assert.Single(page.FindAll(".ac-list [data-open]")).GetAttribute("data-row"));
    }

    [Fact]
    [Trait("Verifies", "UNDO-005")]
    [Trait("Verifies", "UNDO-007")]
    public async Task EveryImportIsListedNewestFirstAndOneThatIsTooOldSaysSoAndCannotBePicked()
    {
        _sessions.AddRange(Enumerable.Range(1, 5).Select(day => Session(day, 0, TooOld.StartedAt.AddDays(-day))));

        var page = Open("/Account?open=undo");

        Assert.Equal(("Your scores", "Pick one below to see what undoing it does."), (Heading(page), InTheWindow(page)));
        Assert.Equal(new[]
        {
            "PIUGAME, NIGHTJAR 22 Dec 2026 UTC · Phoenix 2 · 12 new, 29 improved 41 scores", "Manual entry 19 Dec 2026 UTC · Phoenix · 1 new, 2 improved 3 scores",
            "CSV Upload 14 Dec 2026 UTC · Phoenix 2 · 1 new, 0 improved 1 score", "PIUGAME, NIGHTJAR 1 Aug 2026 UTC · Phoenix 2 · 4 new, 0 improved Too old to undo"
        }, Rows(page)[..4]);
        Assert.Equal(new[] { "Card made-up-card", null, null, "Card made-up-card" }, page.FindAll(".ac-every .piu-listrow").Take(4).Select(row => row.GetAttribute("data-tip")));
        Assert.Equal(3, page.FindAll(".ac-every button.title").Count);
        Assert.Contains("only the day they were played is known. You can still delete them.", Flat(page.FindAll(".ac-note")[^1]));
        Assert.Equal(6, Rows(page).Length);
        await Press(page, "Show 3 more");
        Assert.Equal(9, Rows(page).Length);
        Assert.Empty(page.FindAll("[data-more]"));

        await page.Find(".ac-note .piu-link").ClickAsync(new MouseEventArgs());
        Assert.Equal("Delete scores and other data", page.Find("dialog .head h2").TextContent);
    }

    [Fact]
    [Trait("Verifies", "UNDO-006")]
    public async Task WithNothingToUndoThePageSaysSoAndLeadsToDeleting()
    {
        _sessions = [];

        var page = Open("/Account?open=undo");

        Assert.Equal("Nothing to undo yet.", InTheWindow(page));
        Assert.StartsWith("Nothing to undo yet", Flat(page.Find(".ac-line")));
        Assert.Empty(page.FindAll(".ac-every"));

        await Press(page, "Go to Delete");
        Assert.Equal("Delete scores and other data", page.Find("dialog .head h2").TextContent);
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task ThePickShowsHowManyGoBackGoAwayAndStayAndEachChartsScoreNowAndThen()
    {
        AnOrdinaryImport();
        var page = Open("/Account?open=undo");
        Mediator.Invocations.Clear();

        await Pick(page, 0);

        Assert.Equal(new[] { "4 go back", "2 go away", "1 stays, beaten since" }, page.FindAll(".ac-tallies li").Select(Flat));
        Assert.Equal(new[] { "Star Command 971,066 Broken 700,000", "ALiVE 992,458 991,000", "Showdown No score 978,864", "Hi Bi 984,877 No score", "The Reverie 989,982 No score" }, Shown());
        Assert.Contains("_broken", page.Find(".ac-after li .new .piu-grade").GetAttribute("src"));
        Assert.Equal(new[] { nameof(GetChartsQuery), nameof(GetScoreSessionUndoChangesQuery) }, Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).Order());

        await Press(page, "Show all 7");
        Assert.Equal(new[] { "Darkside 985,045 stays", "Conflict 950,000 940,000" }, Shown()[5..]);
        await Press(page, "Show fewer");
        Assert.Equal(5, Shown().Length);

        string[] Shown() => page.FindAll(".ac-after li").Select(line => string.Join(" ", new[] { ".name", "s, .n", ".new", "small" }.SelectMany(part => line.QuerySelectorAll($":scope > :is({part})").Select(Read)))).ToArray();
        string Read(IElement part) => string.Join(" ", part.Children.Length == 0 ? [Flat(part)] : part.QuerySelectorAll(".piu-hide, .n").Select(Flat));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task OneOfEachIsSaidAsOneAndFiveChartsNeedNoShowAll()
    {
        Changes(ScoreAfterUndo.GoesBack, "ALiVE", 21, 992_458, 991_000);
        Changes(ScoreAfterUndo.GoesAway, "Hi Bi", 22, 984_877, null);
        Changes(ScoreAfterUndo.Stays, "Darkside", 21, 985_045, 985_045);
        Changes(ScoreAfterUndo.Stays, "Conflict", 21, 985_045, 985_045);
        Changes(ScoreAfterUndo.Stays, "Showdown", 21, 985_045, 985_045);
        var page = Open("/Account?open=undo");

        await Pick(page, 0);

        Assert.Equal(new[] { "1 goes back", "1 goes away", "3 stay, beaten since" }, page.FindAll(".ac-tallies li").Select(Flat));
        Assert.False(page.Find(".ac-after").HasAttribute("data-some"));
        Assert.Empty(page.FindAll(".ac-more"));

        await Press(page, "Undo this import");
        Assert.Equal("1 chart went back to what you had, and 1 went away.", InTheWindow(page));
    }

    [Fact]
    [Trait("Verifies", "UNDO-009")]
    [Trait("Verifies", "UNDO-014")]
    public async Task UndoingAnImportForgetsThePasswordSaysHowItWentAndReadsTheListAgain()
    {
        AnOrdinaryImport();
        var page = Open("/Account?open=undo");
        await Pick(page, 0);
        Assert.Contains("Importing again will bring these scores straight back.", page.Find(".ac-ask").TextContent);

        await Press(page, "Undo this import");

        Assert.Equal(new UndoScoreSessionCommand(MyId, Import.Id, true), Assert.Single(Undone));
        VerifyForgotten(Times.Once());
        Assert.Equal(("4 charts went back to what you had, and 2 went away.", "Import undone"), (InTheWindow(page), Corner(page)));
        Assert.Empty(page.FindAll(".ac-ask"));
        Assert.StartsWith("Manual entry", Rows(page)[0]);
    }

    [Fact]
    [Trait("Verifies", "UNDO-009")]
    public async Task ThePasswordIsTickedAtEachPickAndOnlyAnImportAsksForIt()
    {
        var page = Open("/Account?open=undo");
        await Pick(page, 0);
        await page.InvokeAsync(() => page.FindComponent<Checkbox>().Instance.ValueChanged.InvokeAsync(false));
        Assert.False(page.FindComponent<Checkbox>().Instance.Value);

        await Pick(page, 1);
        Assert.Empty(page.FindComponents<Checkbox>());
        Assert.DoesNotContain("Importing again", page.Find(".ac-ask").TextContent);
        await Press(page, "Undo this import");
        VerifyForgotten(Times.Never());
        Assert.Equal("Import undone", Corner(page));

        await Pick(page, 0);
        Assert.True(page.FindComponent<Checkbox>().Instance.Value);
        await page.InvokeAsync(() => page.FindComponent<Checkbox>().Instance.ValueChanged.InvokeAsync(false));
        await Press(page, "Undo this import");
        Assert.Equal(2, Undone.Length);
        VerifyForgotten(Times.Never());
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    [Trait("Verifies", "UNDO-014")]
    public async Task AnImportUndoneInAnotherTabChangesNothingAndSaysSoAtTheUndoAndAtThePick()
    {
        AnOrdinaryImport();
        var page = Open("/Account?open=undo");
        await Pick(page, 0);
        _sessions.Remove(Import);

        await Press(page, "Undo this import");

        Assert.Equal((Gone, "Nothing changed"), (InTheWindow(page), Corner(page)));
        VerifyForgotten(Times.Never());
        Assert.StartsWith("Manual entry", Rows(page)[0]);

        _sessions.Remove(Typed);
        await Pick(page, 0);
        Assert.Equal((Gone, "Nothing changed"), (InTheWindow(page), Corner(page)));
        Assert.StartsWith("CSV Upload", Rows(page)[0]);
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task WhileAnUndoRunsNoOtherCanStart()
    {
        AnOrdinaryImport();
        var running = new TaskCompletionSource<ScoreSessionUndoResult>();
        Mediator.Setup(m => m.Send(It.IsAny<UndoScoreSessionCommand>(), It.IsAny<CancellationToken>())).Returns(running.Task);
        var page = Open("/Account?open=undo");
        await Pick(page, 0);

        var undo = Press(page, "Undo this import");

        Assert.Equal("true", page.Find(".ac-ask .piu-btn[data-kind=primary]").GetAttribute("aria-busy"));
        Assert.True(page.FindAll(".ac-ask .piu-btn")[1].HasAttribute("disabled"));
        Assert.True(page.Find(".ac-every").HasAttribute("inert"));
        await Press(page, "Undo this import");
        await Pick(page, 1);
        Assert.StartsWith("PIUGAME", Flat(page.Find(".ac-ask h3")));
        Assert.Single(Undone);

        await page.InvokeAsync(() => running.SetResult(new ScoreSessionUndoResult(ScoreSessionUndoOutcome.Undone)));
        await undo;
        Assert.Equal("Import undone", Corner(page));
        Assert.False(page.Find(".ac-every").HasAttribute("inert"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task AnUndoThatBreaksIsSaidAndTheQuestionStays()
    {
        AnOrdinaryImport();
        Mediator.Setup(m => m.Send(It.IsAny<UndoScoreSessionCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open("/Account?open=undo");
        await Pick(page, 0);

        await Press(page, "Undo this import");

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.Equal("Only you see this", Corner(page));
        Assert.Null(page.Find(".ac-ask .piu-btn[data-kind=primary]").GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task ThePickThatCountsIsTheLastOne()
    {
        AnOrdinaryImport();
        var slow = new TaskCompletionSource<IReadOnlyList<ScoreSessionUndoChange>?>();
        Mediator.Setup(m => m.Send(new GetScoreSessionUndoChangesQuery(MyId, Import.Id), It.IsAny<CancellationToken>())).Returns(slow.Task);
        var page = Open("/Account?open=undo");

        var first = Pick(page, 0);
        Assert.Empty(page.FindAll(".ac-ask"));
        Assert.Equal("true", page.FindAll(".ac-every .piu-listrow")[0].GetAttribute("aria-busy"));
        await Pick(page, 1);
        await page.InvokeAsync(() => slow.SetResult(Array.Empty<ScoreSessionUndoChange>()));
        await first;

        Assert.StartsWith("Manual entry", Flat(page.Find(".ac-ask h3")));
        Assert.Equal("4 go back", Flat(page.Find(".ac-tallies li")));

        await Press(page, "Cancel");
        Assert.Equal("Pick one below to see what undoing it does.", InTheWindow(page));
        Assert.Empty(Undone);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task ASettingThatWasHandedSomethingAndClosedLeavesNothingForTheOneAWiderPageOpens()
    {
        TheWindowIs(wide: false);
        var page = Open("/Account?open=data");
        var account = page.FindComponent<AccountPage>().Instance;
        await Press(page, "Undo");

        await page.InvokeAsync(() => account.Closed(1));
        await page.InvokeAsync(() => account.Turned(true, true));

        Assert.StartsWith("How you turn up in front of other players", page.Find(".ac-pane .ac-lede").TextContent);

        await page.InvokeAsync(() => account.OpenAsync(DataSetting.Setting));
        await Press(page, "Undo");
        await page.InvokeAsync(() => account.Turned(false, false));
        await page.InvokeAsync(() => account.Turned(true, true));

        Assert.StartsWith("How you turn up in front of other players", page.Find(".ac-pane .ac-lede").TextContent);
    }

    [Fact]
    [Trait("Verifies", "UNDO-005")]
    [Trait("Verifies", "UNDO-007")]
    public void TheAddressOfTodayOpensTheNewOneAndSendsAVisitorToSignIn()
    {
        Assert.Equal("Undo an import", RenderComponent<DataUndo>().Find("dialog .head h2").TextContent);

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        CurrentUser.SetupGet(c => c.User).Throws(new InvalidOperationException());
        RenderComponent<DataUndo>();

        Assert.EndsWith("/Login", Nav.Uri);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhereItIsNotOnTheAddressIsTodaysPageForPlayerAndVisitor(FeatureState state)
    {
        Toggles.Set(FeatureToggle.AccountPage, state);

        var page = RenderComponent<DataUndo>();

        Assert.Empty(page.FindAll(".ac-page"));
        Assert.Equal(3, page.FindAll(".undo-row button").Count);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        CurrentUser.SetupGet(c => c.User).Throws(new InvalidOperationException());
        Assert.Throws<InvalidOperationException>(() => RenderComponent<DataUndo>());
        Assert.DoesNotContain("/Login", Nav.Uri);
    }

    private string[] AskedBeside(string other)
    {
        var asked = Names();
        Mediator.Invocations.Clear();
        Open($"/Account?open={other}");
        var usual = Names();
        return asked.Except(usual).Order().ToArray();

        string[] Names() => Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).ToArray();
    }
}
