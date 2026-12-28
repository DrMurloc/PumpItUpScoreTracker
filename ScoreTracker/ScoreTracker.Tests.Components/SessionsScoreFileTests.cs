using System.Text;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Dtos;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsScoreFileTests : SessionsOptionsTestBase
{
    private const string Said = ".sn-options .folds .piu-notice";

    private readonly List<UpdatePhoenixBestAttemptCommand> _saved = [];
    private readonly List<string> _order = [];
    private RecordedPhoenixScore[] _records = [];

    public SessionsScoreFileTests()
    {
        Nights.Night(At(6, 25), Passes(2));
        Answer<GetPhoenixRecordsQuery, IEnumerable<RecordedPhoenixScore>>(_ => _records);
        Answer<UpdatePhoenixBestAttemptCommand, ScoreSaveResult>(saved =>
        {
            _saved.Add(saved);
            _order.Add("row");
            return default!;
        });
        Mediator.Setup(m => m.Send(It.IsAny<DrainScoreBatchCommand>(), It.IsAny<CancellationToken>())).Callback(() => _order.Add("announced")).Returns(Task.CompletedTask);
    }

    [Fact]
    [Trait("Verifies", "SHEET-006")]
    public async Task AFileIsReadAndNothingIsSavedUntilSaveScores()
    {
        Holds([Pass(900_000), Pass(910_000)], [Failed("Simon Says"), Failed("Bee")]);

        var page = await WithAFileAsync();

        Assert.Equal("2 scores read", page.Find($"{Said} b").TextContent);
        Assert.Equal("2 rows couldn’t be read. Your file becomes your records, even where it scores lower. Broken scores never lower a record. Saving can’t be undone.", page.Find($"{Said} p").TextContent);
        Assert.Equal(["Save Scores", "Download Failures", "Cancel"], Buttons(page));

        await PressAsync(page, Said, "Cancel");

        Assert.Empty(page.FindAll(Said));
        Assert.Single(page.FindAll(".piu-drop[data-drop=empty]"));
        Assert.Empty(_order);
    }

    [Fact]
    [Trait("Verifies", "SHEET-006")]
    public async Task WhileItIsReadThePageSaysSoAndCancelGoesBackToTheStart()
    {
        var reading = new TaskCompletionSource<(IEnumerable<RecordedPhoenixScore>, IEnumerable<SpreadsheetScoreErrorDto>)>();
        CancellationToken given = default;
        Extractor.Setup(e => e.GetScores(It.IsAny<IBrowserFile>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).Callback((IBrowserFile _, MixEnum _, CancellationToken token) => given = token).Returns(reading.Task);
        var page = await WithTheOptionsAsync();
        var upload = Task.Run(() => page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Song", "scores.csv")));
        page.WaitForAssertion(() => Assert.Equal("Phoenix Import Uploading", page.Find($"{Said} p").TextContent));

        await PressAsync(page, Said, "Cancel");
        await page.InvokeAsync(() => reading.SetResult(([Pass(900_000)], [])));
        await upload;

        Assert.True(given.IsCancellationRequested);
        Assert.Empty(page.FindAll(Said));
    }

    [Fact]
    [Trait("Verifies", "SHEET-007")]
    [Trait("Verifies", "SHEET-009")]
    [Trait("Verifies", "BATCH-006")]
    [Trait("Verifies", "BEST-003")]
    public async Task APassLowersARecordOneThatIsTheSameIsSkippedAndTheRestIsAnnouncedAtOnce()
    {
        var (lower, same, fresh) = (Pass(880_000), Pass(870_000), Pass(860_000));
        Holds([lower, same, fresh]);
        _records = [lower with { Score = PhoenixScore.From(900_000) }, same];
        var page = await WithAFileAsync();

        await PressAsync(page, Said, "Save Scores");

        Assert.Equal([lower.ChartId, fresh.ChartId], _saved.Select(saved => saved.ChartId));
        Assert.All(_saved, saved => Assert.Equal((MixEnum.Phoenix2, ScoreJournalEntry.CsvSource, false, false, null), (saved.Mix, saved.Source, saved.KeepBestStats, saved.DeferAnnouncement, saved.SessionId)));
        Assert.Equal(["row", "row", "announced"], _order);
        Assert.False(AreTheOptionsOpen(page));
        Assert.Contains(JSInterop.Invocations["PIU.toast"], call => $"{call.Arguments[1]}".Contains("2 scores saved from your file", StringComparison.Ordinal));
        Assert.Empty(page.FindAll(Said));
    }

    [Theory]
    [Trait("Verifies", "SHEET-008")]
    [Trait("Verifies", "BEST-008")]
    [InlineData(null, 2)]
    [InlineData("False", 0)]
    public async Task ABrokenRowOnlyRaisesABreakAndOnlyWhileThatIsWanted(string? choice, int kept)
    {
        if (choice != null) Settings["Universal__RecordBrokenAsBest"] = choice;
        var (none, raises, lowers, passed) = (Break(702_300), Break(702_300), Break(702_300), Break(702_300));
        Holds([none, raises, lowers, passed]);
        _records = [raises with { Score = PhoenixScore.From(426_227) }, lowers with { Score = PhoenixScore.From(944_503) }, passed with { IsBroken = false, Score = PhoenixScore.From(500_000), Plate = PhoenixPlate.FairGame }];
        var page = await WithAFileAsync();

        await PressAsync(page, Said, "Save Scores");

        Assert.Equal(new[] { none.ChartId, raises.ChartId }.Take(kept), _saved.Select(saved => saved.ChartId));
        Assert.All(_saved, saved => Assert.True(saved is { IsBroken: true, KeepBestStats: true }));
    }

    [Fact]
    [Trait("Verifies", "SHEET-009")]
    [Trait("Verifies", "SHEET-010")]
    public async Task RowsThatFailedAreHandedBackAfterTheRestIsSaved()
    {
        const string title = "Simon Says, EURODANCE!! (feat. Sara☆M)";
        var helpers = JSInterop.SetupModule("./js/helpers.js");
        helpers.SetupVoid("downloadFileFromStream", _ => true).SetVoidResult();
        Holds([Pass(900_000)], [Failed(title)]);
        var page = await WithAFileAsync();

        await PressAsync(page, Said, "Save Scores");

        Assert.True(AreTheOptionsOpen(page));
        Assert.Equal(("1 score saved from your file", "Import Failures"), (page.Find($"{Said} b").TextContent, page.Find($"{Said} p").TextContent));
        await PressAsync(page, Said, "Download Failures");
        var download = helpers.VerifyInvoke("downloadFileFromStream");
        Assert.Equal("failedUploads.csv", download.Arguments[0]);
        Assert.Contains($"D24,\"{title}\"", Encoding.UTF8.GetString(ScoreFileRoundTrip.DownloadedBytes(download)), StringComparison.Ordinal);

        await PressAsync(page, Said, "Restart");
        Assert.Empty(page.FindAll(Said));
        Assert.Single(page.FindAll(".piu-drop[data-drop=empty]"));
    }

    [Fact]
    [Trait("Verifies", "SHEET-009")]
    public async Task ItSaysHowFarItIsAndCancelKeepsWhatIsIn()
    {
        Holds([Pass(900_000), Pass(910_000), Pass(920_000)], [Failed("Bee")]);
        var second = new TaskCompletionSource<ScoreSaveResult>();
        Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>())).Returns((IRequest<ScoreSaveResult> saved, CancellationToken _) =>
        {
            _saved.Add((UpdatePhoenixBestAttemptCommand)saved);
            return _saved.Count == 2 ? second.Task : Task.FromResult<ScoreSaveResult>(default!);
        });
        var page = await WithAFileAsync();

        var save = PressAsync(page, Said, "Save Scores");
        page.WaitForAssertion(() => Assert.Equal(("33", "Import Saving"), (page.Find(".saving [role=progressbar]").GetAttribute("aria-valuenow"), page.FindAll(".saving > p")[1].TextContent)));
        await CloseAsync(page, ".sn-options");
        await OpenTheOptionsAsync(page);
        await PressAsync(page, ".saving", "Cancel");
        second.SetResult(default!);
        await save;

        Assert.Equal((2, "announced"), (_saved.Count, _order.Single()));
        Assert.Empty(page.FindAll($"{Said}, .saving"));
        Assert.Empty(JSInterop.Invocations["PIU.toast"]);
    }

    [Fact]
    [Trait("Verifies", "SHEET-009")]
    [Trait("Verifies", "IMPORT-013")]
    [Trait("Verifies", "SESSIMP-012")]
    public async Task WhileTheMixImportsNothingIsSavedAndTheFileStays()
    {
        Holds([Pass(900_000)]);
        var page = await WithAFileAsync();
        IsRunning = true;

        await PressAsync(page, Said, "Save Scores");

        Assert.Empty(_order);
        Assert.Equal("1 score read", page.Find($"{Said} b").TextContent);
        Assert.Contains(JSInterop.Invocations["PIU.toast"], call => $"{call.Arguments[1]}".Contains("An import is running on this mix. Save again once it finishes.", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "SHEET-009")]
    [Trait("Verifies", "BATCH-006")]
    public async Task ARowThatCannotBeSavedEndsItAndWhatIsInIsAnnounced()
    {
        var (saved, failing, never) = (Pass(900_000), Pass(910_000), Pass(920_000));
        Holds([saved, failing, never]);
        Mediator.Setup(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == failing.ChartId), It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException("sql"));
        var page = await WithAFileAsync();

        await Assert.ThrowsAsync<TimeoutException>(() => PressAsync(page, Said, "Save Scores"));

        Assert.Equal([saved.ChartId], _saved.Select(row => row.ChartId));
        Assert.Equal(["row", "announced"], _order);
    }

    [Theory]
    [Trait("Verifies", "SHEET-002")]
    [Trait("Verifies", "SHEET-005")]
    [InlineData("Difficulty", "Spreadsheet is missing Difficulty column")]
    [InlineData(null, "There was an unknown error while parsing the file")]
    public async Task AFileThatCannotBeReadSaysWhy(string? column, string says)
    {
        Extractor.Setup(e => e.GetScores(It.IsAny<IBrowserFile>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ThrowsAsync(column == null ? new InvalidOperationException("secret") : ScoreFileParseException.Missing(column));

        var page = await WithAFileAsync();

        Assert.Equal((says, "alert"), (page.Find($"{Said} p").TextContent, page.Find(Said).GetAttribute("role")));
        Extractor.Verify(e => e.GetScores(It.IsAny<IBrowserFile>(), MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "GHOST-004")]
    public async Task ARowOnAChartOnlyHeldFromBeforeIsComparedToo()
    {
        Holds([Pass(900_000)]);
        var page = await WithAFileAsync();

        await PressAsync(page, Said, "Save Scores");

        Mediator.Verify(m => m.Send(It.Is<GetPhoenixRecordsQuery>(asked => asked.IncludeGhosts && asked.Mix == MixEnum.Phoenix2 && asked.UserId == Reno), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SHEET-011")]
    public async Task TheExampleGoesStraightBackIn()
    {
        var catalog = new[] { ("BRAIN POWER", ChartType.Single, 16), ("Conflict", ChartType.Single, 17), ("Chinese restaurant", ChartType.Single, 18), ("Final Audition 2", ChartType.Double, 20), ("Switronic", ChartType.Double, 22) }
            .Select(chart => ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, chart.Item1, chart.Item2, chart.Item3)).ToArray();
        var helpers = JSInterop.SetupModule("./js/helpers.js");
        helpers.SetupVoid("downloadFileFromStream", _ => true).SetVoidResult();
        var page = await WithTheOptionsAsync();
        Answer<GetChartsQuery, IEnumerable<Chart>>(_ => catalog);

        await PressAsync(page, ".sn-options .folds", "Download an example");

        var download = helpers.VerifyInvoke("downloadFileFromStream");
        Assert.Equal("piu-scores-example-phoenix-2.csv", download.Arguments[0]);
        var (scores, errors) = await ScoreFileRoundTrip.ReadBack(ScoreFileRoundTrip.DownloadedBytes(download), MixEnum.Phoenix2, catalog);
        Assert.Equal((5, 0), (scores.Count(), errors.Count()));
    }

    private static RecordedPhoenixScore Pass(int score) => new(Guid.NewGuid(), PhoenixScore.From(score), PhoenixPlate.FairGame, false, At(7, 12));

    private static RecordedPhoenixScore Break(int score) => new(Guid.NewGuid(), PhoenixScore.From(score), null, true, At(7, 12));

    private static SpreadsheetScoreErrorDto Failed(string song) => new() { Song = song, Difficulty = "D24", Error = "Could not parse row" };

    private static string[] Buttons(IRenderedFragment page) => page.FindAll($"{Said} button").Select(button => button.TextContent.Trim()).ToArray();

    private void Holds(RecordedPhoenixScore[] scores, SpreadsheetScoreErrorDto[]? failures = null) =>
        Extractor.Setup(e => e.GetScores(It.IsAny<IBrowserFile>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync((scores.AsEnumerable(), (failures ?? []).AsEnumerable()));

    private async Task<IRenderedComponent<LiveSessions>> WithAFileAsync()
    {
        var page = await WithTheOptionsAsync();
        page.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Song,Difficulty,Score,Plate", "scores.csv"));
        page.WaitForAssertion(() => Assert.Single(page.FindAll(Said)));
        return page;
    }
}
