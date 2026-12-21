using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Dtos;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class UploadPhoenixScoresPageTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();
    private readonly Mock<IImportCredentialClientStore> _clientStore = new();
    private readonly Mock<IUiNotificationHub> _uiHub = new();
    private readonly Mock<IPhoenixScoreFileExtractor> _extractor = new();
    private readonly Guid _me = Guid.NewGuid();

    public UploadPhoenixScoresPageTests()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>()))
            .ReturnsAsync(MixEnum.Phoenix);
        _uiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>()))
            .ReturnsAsync((string?)null);
        _uiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        Services.AddSingleton(_uiSettings.Object);

        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { MakeChart() });
        _mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<Guid, PeerStanding>)new Dictionary<Guid, PeerStanding>());
        _mediator.Setup(m => m.Send(It.IsAny<GetImportHistoryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ImportAttemptRecord>());
        Services.AddSingleton(_mediator.Object);
        Services.AddScoped<ChartScoringLevels>();
        Services.AddScoped<BrokenScorePreference>();

        _clientStore.Setup(s => s.Read(It.IsAny<CancellationToken>()))
            .ReturnsAsync((StoredCredentialBlob?)null);
        Services.AddSingleton(_clientStore.Object);

        _uiHub.Setup(h => h.Subscribe(It.IsAny<string>(), It.IsAny<Func<ImportStatusUpdatedEvent, Task>>()))
            .Returns(Mock.Of<IDisposable>());
        _uiHub.Setup(h => h.Subscribe(It.IsAny<string>(), It.IsAny<Func<ImportStatusErrorEvent, Task>>()))
            .Returns(Mock.Of<IDisposable>());
        Services.AddSingleton(_uiHub.Object);

        Services.AddSingleton(_extractor.Object);
        Services.AddScoped<PageDockService>();
        Services.AddLogging();

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(
            _me, "Tester", true, null, new Uri("https://piu.test/avatar.png"), null));
    }

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "IMPORT-002")]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "IMPORT-004")]
    public void ARiseMixOffersTheCaptureAppBesideTheSpreadsheetUpload(MixEnum mix)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

        var cut = RenderComponent<UploadPhoenixScores>();

        Assert.DoesNotContain(cut.FindAll("input"), i => i.GetAttribute("type") == "password");
        Assert.Empty(ImportButtons(cut));
        Assert.DoesNotContain("Manual import", cut.Markup);
        Assert.Equal(CommunityToolLinks.ScoresWatcherInstaller,
            cut.Find("[data-testid=scores-watcher-download]").GetAttribute("href"));
        var privacy = cut.Find($"a[href='{CommunityToolLinks.ScoresWatcherPrivacy}']");
        Assert.Equal("_blank", privacy.GetAttribute("target"));
        Assert.Single(cut.FindAll("a[href='/Account?tab=api']"));
        Assert.Contains("Upload CSV", cut.Markup);
        Assert.Contains(cut.FindAll("button"), b => b.TextContent.Contains("Download Example"));
        Assert.Single(cut.FindAll("input#uploadInput"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "IMPORT-002")]
    [Trait("Verifies", "IMPORT-004")]
    public void AMixWithAnOfficialSiteOffersNoCaptureApp(MixEnum mix)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

        var cut = RenderComponent<UploadPhoenixScores>();

        Assert.Single(ImportButtons(cut));
        Assert.Empty(cut.FindAll("[data-testid=scores-watcher-download]"));
    }

    [Fact]
    [Trait("Verifies", "SHEET-001")]
    [Trait("Verifies", "SHEET-009")]
    public async Task ASiteLessMixConfirmsAndSavesTheFileOnItsOwnCard()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Rise);
        var chartId = Guid.NewGuid();
        GivenTheFileParsesTo(new RecordedPhoenixScore(chartId, 950000, null, false, Uploaded));

        var cut = RenderComponent<UploadPhoenixScores>();
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Song,Difficulty,Score,Plate", "rise-scores.csv"));
        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll("button"), b => b.TextContent.Contains("Save Scores")));
        await cut.FindAll("button").First(b => b.TextContent.Contains("Save Scores")).ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            _mediator.Verify(m => m.Send(
                It.Is<UpdatePhoenixBestAttemptCommand>(c =>
                    c.ChartId == chartId && c.Mix == MixEnum.Rise && !c.IsBroken && c.Plate == null),
                It.IsAny<CancellationToken>()), Times.Once);
            Assert.Contains("Phoenix Import Saving Success", cut.Markup);
        });
    }

    [Fact]
    [Trait("Verifies", "GHOST-004")]
    public async Task AFileRowOnAGhostChartIsSavedAndOneAlreadyHeldIsNot()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Rise);
        var fresh = MakeChart() with { Mix = MixEnum.Rise, IsGhost = true };
        var held = MakeChart() with { Mix = MixEnum.Rise, IsGhost = true };
        GivenTheFileParsesTo(new RecordedPhoenixScore(fresh.Id, 950000, null, false, Uploaded),
            new RecordedPhoenixScore(held.Id, 940000, null, false, Uploaded));
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { fresh, held });
        _mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(held.Id, 940000, null, false, Uploaded) });

        var cut = RenderComponent<UploadPhoenixScores>();
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Song,Difficulty,Score,Plate", "rise-scores.csv"));
        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll("button"), b => b.TextContent.Contains("Save Scores")));
        await cut.FindAll("button").First(b => b.TextContent.Contains("Save Scores")).ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(
            It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == fresh.Id && c.Mix == MixEnum.Rise),
            It.IsAny<CancellationToken>()), Times.Once));
        _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == held.Id),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Chart MakeChart() =>
        new(Guid.NewGuid(), MixEnum.Phoenix,
            new Song("District 1", SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromMinutes(2), "Doin", Bpm.From(195, 195)),
            ChartType.Single, 20, MixEnum.Phoenix, null, 1200);

    private void StoreCredential() =>
        _clientStore.Setup(s => s.Read(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredCredentialBlob(Guid.NewGuid(), "sealed", 0));

    private IReadOnlyList<AngleSharp.Dom.IElement> ImportButtons(IRenderedComponent<UploadPhoenixScores> cut) =>
        cut.FindAll("button").Where(b => b.TextContent.Trim() == "Import").ToArray();

    [Fact]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "IMPORT-005")]
    public void TheFormIsThePage()
    {
        var cut = RenderComponent<UploadPhoenixScores>();

        Assert.Contains(cut.FindAll("input"), i => i.GetAttribute("type") == "password");
        Assert.Contains("Import Lede", cut.Markup);
        Assert.DoesNotContain("Phoenix Import Info", cut.Markup);
        var imports = ImportButtons(cut);
        Assert.Equal(1, imports.Count);
        Assert.All(imports, b => Assert.True(b.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "IMPORT-005")]
    public void SavedCredentialSwapsOnlyTheCredentialFields()
    {
        StoreCredential();

        var cut = RenderComponent<UploadPhoenixScores>();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Saved on this device", cut.Markup);
            Assert.DoesNotContain(cut.FindAll("input"), i => i.GetAttribute("type") == "password");
            Assert.DoesNotContain("Remember my password on this device", cut.Markup);
            Assert.Contains("Record broken scores as your best", cut.Markup);
            Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled")));
        });
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, false)]
    [InlineData(MixEnum.Phoenix2, true)]
    [Trait("Verifies", "BEST-009")]
    public void RecordBrokenAsBestDefaultsOnOnlyForPhoenix2(MixEnum mix, bool expectedChecked)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

        var cut = RenderComponent<UploadPhoenixScores>();

        Assert.Equal(expectedChecked, BrokenBox(cut).HasAttribute("checked"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, "True", true)]
    [InlineData(MixEnum.Phoenix2, "False", false)]
    [Trait("Verifies", "BEST-009")]
    public void AStoredBrokenScoreChoiceOutranksTheMixDefault(MixEnum mix, string stored, bool expectedChecked)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        _uiSettings.Setup(u => u.GetSetting(BrokenScorePreference.SettingKey, It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync(stored);

        var cut = RenderComponent<UploadPhoenixScores>();

        Assert.Equal(expectedChecked, BrokenBox(cut).HasAttribute("checked"));
    }

    [Fact]
    [Trait("Verifies", "BEST-009")]
    public async Task TickingTheBrokenScoreBoxRecordsTheChoiceOnTheAccount()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);

        var cut = RenderComponent<UploadPhoenixScores>();
        await BrokenBox(cut).ChangeAsync(new ChangeEventArgs { Value = true });

        _uiSettings.Verify(u => u.SetSetting(BrokenScorePreference.SettingKey, "True",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static AngleSharp.Dom.IElement BrokenBox(IRenderedComponent<UploadPhoenixScores> cut)
    {
        var label = cut.FindAll("label").First(l => l.TextContent.Contains("Record broken scores as your best"));
        var input = label.QuerySelector("input");
        Assert.NotNull(input);
        return input!;
    }

    [Fact]
    [Trait("Verifies", "IMPORT-005")]
    public void CredentialFieldsCarryPasswordManagerAttributes()
    {
        var cut = RenderComponent<UploadPhoenixScores>();

        var username = cut.Find("input[name=username]");
        Assert.Equal("username", username.GetAttribute("autocomplete"));
        var password = cut.Find("input[name=password]");
        Assert.Equal("current-password", password.GetAttribute("autocomplete"));
        Assert.Equal("password", password.GetAttribute("type"));
    }

    [Fact]
    [Trait("Verifies", "SHEET-001")]
    [Trait("Verifies", "IMPORT-003")]
    public void ManualImportIsCollapsedByDefault()
    {
        var cut = RenderComponent<UploadPhoenixScores>();

        Assert.Contains("Manual import — console script + CSV", cut.Markup);
        Assert.Empty(cut.FindAll(".mud-expand-panel.mud-panel-expanded"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, "phoenix.piugame.com")]
    [InlineData(MixEnum.Phoenix2, "piugame.com")]
    [Trait("Verifies", "SHEET-013")]
    public async Task CopyScriptHandsOutTheSelectedMixesSite(MixEnum mix, string site)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        var cut = RenderComponent<UploadPhoenixScores>();
        await cut.Find(".mud-expand-panel-header").ClickAsync(new MouseEventArgs());

        await cut.FindAll("button").First(b => b.TextContent.Contains("Copy Script")).ClickAsync(new MouseEventArgs());

        var copied = Assert.Single(JSInterop.Invocations, i => i.Identifier == "navigator.clipboard.writeText");
        Assert.Contains($"const site = \"{site}\";", Assert.IsType<string>(copied.Arguments[0]));
    }

    [Fact]
    [Trait("Verifies", "SHEET-008")]
    public async Task ABrokenCsvRowSavesAsBroken()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        var chartId = Guid.NewGuid();
        GivenTheFileParsesTo(new RecordedPhoenixScore(chartId, 590032, null, true, Uploaded));

        var cut = await UploadAndSave();

        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(
            It.Is<UpdatePhoenixBestAttemptCommand>(c =>
                c.ChartId == chartId && c.IsBroken && c.Plate == null && c.Mix == MixEnum.Phoenix2
                && c.KeepBestStats),
            It.IsAny<CancellationToken>()), Times.Once));
    }

    [Fact]
    [Trait("Verifies", "BEST-008")]
    [Trait("Verifies", "SHEET-008")]
    public async Task BrokenCsvRowsStayOutWhileTheBrokenScoreBoxIsUnticked()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);
        var passId = Guid.NewGuid();
        var brokenId = Guid.NewGuid();
        GivenTheFileParsesTo(
            new RecordedPhoenixScore(passId, 990032, PhoenixPlate.FairGame, false, Uploaded),
            new RecordedPhoenixScore(brokenId, 590032, null, true, Uploaded));

        var cut = await UploadAndSave();

        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(
            It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == passId && !c.IsBroken),
            It.IsAny<CancellationToken>()), Times.Once));
        _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == brokenId),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BEST-003")]
    [Trait("Verifies", "SHEET-008")]
    public async Task ABrokenCsvRowOnlyRaisesARecord()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        var wouldLower = Guid.NewGuid();
        var passed = Guid.NewGuid();
        var raises = Guid.NewGuid();
        GivenTheFileParsesTo(
            new RecordedPhoenixScore(wouldLower, 426227, null, true, Uploaded),
            new RecordedPhoenixScore(passed, 990000, null, true, Uploaded),
            new RecordedPhoenixScore(raises, 944503, null, true, Uploaded));
        GivenTheRecords(
            new RecordedPhoenixScore(wouldLower, 944503, null, true, Uploaded),
            new RecordedPhoenixScore(passed, 900000, PhoenixPlate.FairGame, false, Uploaded),
            new RecordedPhoenixScore(raises, 426227, null, true, Uploaded));

        var cut = await UploadAndSave();

        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(
            It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == raises && c.IsBroken && c.KeepBestStats),
            It.IsAny<CancellationToken>()), Times.Once));
        _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == wouldLower),
            It.IsAny<CancellationToken>()), Times.Never);
        _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == passed),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SHEET-010")]
    public async Task DownloadFailuresHandsBackAUtf8FileWithTheTitlesIntact()
    {
        const string title = "Simon Says, EURODANCE!! (feat. Sara☆M)";
        _extractor.Setup(e => e.GetScores(It.IsAny<IBrowserFile>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Enumerable.Empty<RecordedPhoenixScore>(), new[]
            {
                new SpreadsheetScoreErrorDto { Song = title, Difficulty = "D24", Error = "Chart not found" }
            }.AsEnumerable()));
        var helpers = JSInterop.SetupModule("./js/helpers.js");
        helpers.SetupVoid("downloadFileFromStream", _ => true).SetVoidResult();
        var cut = RenderComponent<UploadPhoenixScores>();
        await cut.Find(".mud-expand-panel-header").ClickAsync(new MouseEventArgs());
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Song,Difficulty,Score,Plate", "piu-scores.csv"));
        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll("button"), b => b.TextContent.Contains("Download Failures")));

        await cut.FindAll("button").First(b => b.TextContent.Contains("Download Failures")).ClickAsync(new MouseEventArgs());

        var download = helpers.VerifyInvoke("downloadFileFromStream");
        Assert.Equal("failedUploads.csv", download.Arguments[0]);
        var file = Assert.IsType<MemoryStream>(Assert.IsType<DotNetStreamReference>(download.Arguments[1]).Stream).ToArray();
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, file.Take(3).ToArray());
        Assert.Contains(title, Encoding.UTF8.GetString(file, 3, file.Length - 3));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "SHEET-011")]
    public async Task TheExampleUploadsAsItIs(MixEnum mix)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        var twoPad = MixProfiles.For(mix).ChartTypes.Contains(ChartType.Double) ? ChartType.Double : ChartType.HalfDouble;
        var catalog = new[]
        {
            ScoreFileRoundTrip.CatalogChart(mix, "BRAIN POWER", ChartType.Single, 16),
            ScoreFileRoundTrip.CatalogChart(mix, "Conflict", ChartType.Single, 17),
            ScoreFileRoundTrip.CatalogChart(mix, "Chinese restaurant", ChartType.Single, 18),
            ScoreFileRoundTrip.CatalogChart(mix, "Final Audition 2", twoPad, 20),
            ScoreFileRoundTrip.CatalogChart(mix, "Switronic", twoPad, 18),
            ScoreFileRoundTrip.CatalogChart(mix, "Switronic", twoPad, 22)
        };
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        var helpers = JSInterop.SetupModule("./js/helpers.js");
        helpers.SetupVoid("downloadFileFromStream", _ => true).SetVoidResult();
        var cut = RenderComponent<UploadPhoenixScores>();
        if (mix.HasOfficialSite()) await cut.Find(".mud-expand-panel-header").ClickAsync(new MouseEventArgs());

        await cut.FindAll("button").First(b => b.TextContent.Contains("Download Example")).ClickAsync(new MouseEventArgs());

        var download = helpers.VerifyInvoke("downloadFileFromStream");
        Assert.Equal(PhoenixScoreFileExample.FileName(mix), download.Arguments[0]);
        var file = ScoreFileRoundTrip.DownloadedBytes(download);
        Assert.StartsWith("Song,Difficulty,Score,Plate,IsBroken,Notes (not imported)\r\n",
            Encoding.UTF8.GetString(file, 3, file.Length - 3));
        var (scores, errors) = await ScoreFileRoundTrip.ReadBack(file, mix, catalog);

        Assert.Empty(errors);
        Assert.Equal(5, scores.Count());
        Assert.Null(Assert.Single(scores, s => s.IsBroken).Plate);
    }

    [Fact]
    [Trait("Verifies", "BEST-003")]
    [Trait("Verifies", "SHEET-007")]
    public async Task APassingCsvRowStillLowersARecord()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        var chartId = Guid.NewGuid();
        GivenTheFileParsesTo(new RecordedPhoenixScore(chartId, 880000, PhoenixPlate.FairGame, false, Uploaded));
        GivenTheRecords(new RecordedPhoenixScore(chartId, 900000, PhoenixPlate.FairGame, false, Uploaded));

        var cut = await UploadAndSave();

        cut.WaitForAssertion(() => _mediator.Verify(m => m.Send(
            It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == chartId && !c.IsBroken && !c.KeepBestStats),
            It.IsAny<CancellationToken>()), Times.Once));
    }

    [Fact]
    [Trait("Verifies", "BATCH-006")]
    [Trait("Verifies", "SHEET-009")]
    public async Task AnUploadSavesIntoTheLedgersCsvSessionAndAnnouncesTheMomentItEnds()
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        var first = Guid.NewGuid();
        var last = Guid.NewGuid();
        GivenTheFileParsesTo(
            new RecordedPhoenixScore(first, 950000, PhoenixPlate.FairGame, false, Uploaded),
            new RecordedPhoenixScore(last, 960000, PhoenixPlate.FairGame, false, Uploaded));
        var order = new List<string>();
        _mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ScoreSaveResult>, CancellationToken>((c, _) =>
                order.Add(((UpdatePhoenixBestAttemptCommand)c).ChartId == last ? "last" : "first"))
            .ReturnsAsync(default(ScoreSaveResult));
        _mediator.Setup(m => m.Send(It.IsAny<DrainScoreBatchCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("drain"))
            .Returns(Task.CompletedTask);

        var cut = await UploadAndSave();

        cut.WaitForAssertion(() => Assert.Equal(new[] { "first", "last", "drain" }, order));
        _mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c =>
                c.SessionId == null && c.Source == ScoreJournalEntry.CsvSource && !c.DeferAnnouncement),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
        _mediator.Verify(m => m.Send(It.Is<DrainScoreBatchCommand>(c => c.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-006")]
    [Trait("Verifies", "SHEET-009")]
    public async Task AnUploadThatFailsPartWayStillAnnouncesWhatItSaved()
    {
        var saved = Guid.NewGuid();
        var failing = Guid.NewGuid();
        GivenTheFileParsesTo(
            new RecordedPhoenixScore(saved, 950000, PhoenixPlate.FairGame, false, Uploaded),
            new RecordedPhoenixScore(failing, 960000, PhoenixPlate.FairGame, false, Uploaded));
        _mediator.Setup(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == failing),
            It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException("sql"));

        try
        {
            await UploadAndSave();
        }
        catch (TimeoutException)
        {
        }

        _mediator.Verify(m => m.Send(It.Is<DrainScoreBatchCommand>(c => c.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private void GivenTheRecords(params RecordedPhoenixScore[] records)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
    }

    private static readonly DateTimeOffset Uploaded = new(2026, 9, 11, 0, 0, 0, TimeSpan.Zero);

    private void GivenTheFileParsesTo(params RecordedPhoenixScore[] scores)
    {
        _extractor.Setup(e => e.GetScores(It.IsAny<IBrowserFile>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((scores.AsEnumerable(), Enumerable.Empty<SpreadsheetScoreErrorDto>()));
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
    }

    private async Task<IRenderedComponent<UploadPhoenixScores>> UploadAndSave()
    {
        var cut = RenderComponent<UploadPhoenixScores>();
        await cut.Find(".mud-expand-panel-header").ClickAsync(new MouseEventArgs());
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("Song,Difficulty,Score,Plate", "piu-scores.csv"));
        cut.WaitForAssertion(() => Assert.Contains(cut.FindAll("button"), b => b.TextContent.Contains("Save Scores")));
        await cut.FindAll("button").First(b => b.TextContent.Contains("Save Scores")).ClickAsync(new MouseEventArgs());
        return cut;
    }

    [Fact]
    [Trait("Verifies", "IMPORT-005")]
    public void ImportRegistersOnThePageDock()
    {
        var cut = RenderComponent<UploadPhoenixScores>();

        var dock = Services.GetRequiredService<PageDockService>();
        Assert.NotNull(dock.DockContent);
        Assert.False(dock.FocusMode);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-005")]
    [Trait("Verifies", "IMPORT-008")]
    public void StartingAnImportDisablesTheFormAndShapesTheIncomingResults()
    {
        StoreCredential();
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.Started));

        var cut = RenderComponent<UploadPhoenixScores>();
        cut.WaitForAssertion(() => Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled"))));

        ImportButtons(cut).First().Click();

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("You can leave this page.", cut.Markup);
            Assert.All(ImportButtons(cut), b => Assert.True(b.HasAttribute("disabled")));
            Assert.NotEmpty(cut.FindAll(".mud-skeleton"));
        });
        _mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-006")]
    [Trait("Verifies", "IMPORT-015")]
    public async Task RememberingAPasswordKeepsTheActiveCardOnTheAccount()
    {
        GivenTheAccountHoldsCards(
            new GameCardRecord("SIDECARD", "9990001", false),
            new GameCardRecord("MAINCARD", "9990002", true));

        var cut = RenderComponent<UploadPhoenixScores>();
        await RememberAPassword(cut);

        cut.WaitForAssertion(() =>
        {
            _uiSettings.Verify(u => u.SetSetting("PhoenixScoreUpload__LastGameId", "9990002",
                It.IsAny<CancellationToken>()), Times.Once);
            _uiSettings.Verify(u => u.SetSetting("PhoenixScoreUpload__LastGameTag", "MAINCARD",
                It.IsAny<CancellationToken>()), Times.Once);
        });
    }

    [Fact]
    [Trait("Verifies", "IMPORT-006")]
    [Trait("Verifies", "IMPORT-016")]
    public async Task ASavedPasswordImportSendsAndKeepsTheCardChosenOnThePage()
    {
        GivenTheAccountHoldsCards(
            new GameCardRecord("SIDECARD", "9990001", false),
            new GameCardRecord("MAINCARD", "9990002", true));
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.Started));
        var cut = RenderComponent<UploadPhoenixScores>();
        await RememberAPassword(cut);
        cut.WaitForAssertion(() => Assert.Contains("Saved on this device", cut.Markup));

        var picker = cut.FindComponent<MudBlazor.MudSelect<string>>();
        await cut.InvokeAsync(() => picker.Instance.ValueChanged.InvokeAsync("9990001"));
        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() =>
        {
            _mediator.Verify(m => m.Send(
                It.Is<StartOfficialImportCommand>(c => c.CardId == "9990001" && c.ExpectedGameTag == "SIDECARD"),
                It.IsAny<CancellationToken>()), Times.Once);
            _uiSettings.Verify(u => u.SetSetting("PhoenixScoreUpload__LastGameId", "9990001",
                It.IsAny<CancellationToken>()), Times.Once);
            _uiSettings.Verify(u => u.SetSetting("PhoenixScoreUpload__LastGameTag", "SIDECARD",
                It.IsAny<CancellationToken>()), Times.Once);
        });
    }

    private void GivenTheAccountHoldsCards(params GameCardRecord[] cards)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(cards);
        _mediator.Setup(m => m.Send(It.IsAny<GetUsersByGameTagQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<User>());
    }

    private async Task RememberAPassword(IRenderedComponent<UploadPhoenixScores> cut)
    {
        _uiSettings.Setup(u => u.GetSetting("RememberPasswordConsent", It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync("1");
        var keyId = Guid.NewGuid();
        _mediator.Setup(m => m.Send(It.IsAny<StoreImportCredentialCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new StoredImportCredential(keyId, "sealed"));
        _clientStore.Setup(s => s.Write(It.IsAny<StoredCredentialBlob>(), It.IsAny<CancellationToken>()))
            .Callback(() => _clientStore.Setup(s => s.Read(It.IsAny<CancellationToken>()))
                .ReturnsAsync(new StoredCredentialBlob(keyId, "sealed", 0)))
            .Returns(Task.CompletedTask);

        await cut.Find("input[type=text]").ChangeAsync(new ChangeEventArgs { Value = "player" });
        await cut.Find("input[type=password]").ChangeAsync(new ChangeEventArgs { Value = "hunter2" });
        await cut.FindAll("button").First(b => b.TextContent.Contains("Remember my password on this device"))
            .ClickAsync(new MouseEventArgs());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [Trait("Verifies", "IMPORT-006")]
    public async Task ChangeCardListsTheSelectedMixesCards(MixEnum mix)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        _uiSettings.Setup(u => u.GetSetting("PhoenixScoreUpload__LastGameId", It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync("9990001");
        _uiSettings.Setup(u => u.GetSetting("PhoenixScoreUpload__LastGameTag", It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync("OLDCARD");
        _mediator.Setup(m => m.Send(It.IsAny<GetGameCardsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new GameCardRecord("NEWCARD", "9990002", true) });

        var cut = RenderComponent<UploadPhoenixScores>();
        cut.WaitForAssertion(() => Assert.Contains("Change Card", cut.Markup));
        await cut.Find("input[type=text]").ChangeAsync(new ChangeEventArgs { Value = "player" });
        await cut.Find("input[type=password]").ChangeAsync(new ChangeEventArgs { Value = "hunter2" });

        await cut.FindAll("button").First(b => b.TextContent.Contains("Change Card"))
            .ClickAsync(new MouseEventArgs());

        _mediator.Verify(m => m.Send(It.Is<GetGameCardsQuery>(q => q.Mix == mix), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SHEET-009")]
    [Trait("Verifies", "IMPORT-013")]
    public async Task ACsvUploadWhileTheMixIsImportingSavesNothingAndSaysWhy()
    {
        var snackbar = new Mock<ISnackbar>();
        Services.AddSingleton(snackbar.Object);
        GivenTheFileParsesTo(new RecordedPhoenixScore(Guid.NewGuid(), 950000, PhoenixPlate.FairGame, false, Uploaded));
        _mediator.Setup(m => m.Send(It.Is<GetImportInProgressQuery>(q => q.UserId == _me && q.Mix == MixEnum.Phoenix),
            It.IsAny<CancellationToken>())).ReturnsAsync(true);

        await UploadAndSave();

        snackbar.Verify(s => s.Add("An import is running on this mix. Save again once it finishes.",
            Severity.Error, It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()), Times.Once);
        _mediator.Verify(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mediator.Verify(m => m.Send(It.IsAny<DrainScoreBatchCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-010")]
    public async Task AnImportInsideTheCooldownSaysHowLongIsLeftAndFreesTheButtons()
    {
        var snackbar = new Mock<ISnackbar>();
        Services.AddSingleton(snackbar.Object);
        StoreCredential();
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.CoolingDown, TimeSpan.FromMinutes(2)));

        var cut = RenderComponent<UploadPhoenixScores>();
        cut.WaitForAssertion(() => Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled"))));
        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());

        snackbar.Verify(s => s.Add("You can import again in 2 min.", Severity.Error,
            It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()), Times.Once);
        cut.WaitForAssertion(() => Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled"))));
    }

    [Fact]
    [Trait("Verifies", "IMPORT-010")]
    public async Task ATypedImportInsideTheCooldownSaysHowLongIsLeftAndFreesTheButtons()
    {
        var snackbar = new Mock<ISnackbar>();
        Services.AddSingleton(snackbar.Object);
        _uiSettings.Setup(u => u.GetSetting("PhoenixScoreUpload__LastGameId", It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync("9990001");
        _uiSettings.Setup(u => u.GetSetting("PhoenixScoreUpload__LastGameTag", It.IsAny<CancellationToken>(),
            It.IsAny<Guid?>())).ReturnsAsync("CARD");
        _mediator.Setup(m => m.Send(It.Is<StartOfficialImportCommand>(c => c.Source is TypedCredentialSource),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.CoolingDown, TimeSpan.FromMinutes(4.5)));
        var cut = RenderComponent<UploadPhoenixScores>();
        await cut.Find("input[type=text]").ChangeAsync(new ChangeEventArgs { Value = "player" });
        await cut.Find("input[type=password]").ChangeAsync(new ChangeEventArgs { Value = "hunter2" });

        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());

        snackbar.Verify(s => s.Add("You can import again in 5 min.", Severity.Error,
            It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()), Times.Once);
        cut.WaitForAssertion(() => Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled"))));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-005")]
    [Trait("Verifies", "IMPORT-010")]
    [Trait("Verifies", "IMPORT-011")]
    public async Task ARefusedImportLeavesTheRunThatJustFinishedOnScreen()
    {
        var listeners = new List<Func<ImportStatusUpdatedEvent, Task>>();
        _uiHub.Setup(h => h.Subscribe(It.IsAny<string>(), It.IsAny<Func<ImportStatusUpdatedEvent, Task>>()))
            .Callback<string, Func<ImportStatusUpdatedEvent, Task>>((_, handler) => listeners.Add(handler))
            .Returns(Mock.Of<IDisposable>());
        StoreCredential();
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.Started));
        var cut = RenderComponent<UploadPhoenixScores>();
        cut.WaitForAssertion(() => Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled"))));
        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());
        foreach (var listener in listeners)
            await cut.InvokeAsync(() => listener(new ImportStatusUpdatedEvent(_me, "Charts finished saving",
                Array.Empty<RecordedPhoenixScore>(), MixEnum.Phoenix)));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid=view-session-link]")));
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.CoolingDown, TimeSpan.FromMinutes(4)));

        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid=view-session-link]")));
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-005")]
    [Trait("Verifies", "IMPORT-010")]
    public async Task ARefusedRetryKeepsTheLineSayingWhyTheLastRunFailed()
    {
        var errorListeners = new List<Func<ImportStatusErrorEvent, Task>>();
        _uiHub.Setup(h => h.Subscribe(It.IsAny<string>(), It.IsAny<Func<ImportStatusErrorEvent, Task>>()))
            .Callback<string, Func<ImportStatusErrorEvent, Task>>((_, handler) => errorListeners.Add(handler))
            .Returns(Mock.Of<IDisposable>());
        StoreCredential();
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.Started));
        var cut = RenderComponent<UploadPhoenixScores>();
        cut.WaitForAssertion(() => Assert.All(ImportButtons(cut), b => Assert.False(b.HasAttribute("disabled"))));
        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());
        foreach (var listener in errorListeners)
            await cut.InvokeAsync(() => listener(new ImportStatusErrorEvent(_me,
                "PIUGame.com stopped responding, so this import couldn't finish.", MixEnum.Phoenix)));
        cut.WaitForAssertion(() => Assert.Contains("PIUGame.com stopped responding", cut.Markup));
        _mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportStartResult(ImportStartOutcome.CoolingDown, TimeSpan.FromMinutes(4)));

        await ImportButtons(cut).First().ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Contains("PIUGame.com stopped responding", cut.Markup));
    }
}
