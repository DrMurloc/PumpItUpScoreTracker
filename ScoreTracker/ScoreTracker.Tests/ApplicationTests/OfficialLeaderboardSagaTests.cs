using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.OfficialMirror.Application;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Handlers;
using ScoreTracker.Application.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class OfficialLeaderboardSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task GetGameCardsQueryReturnsCardsFromOfficialSiteClient()
    {
        var officialSite = new Mock<IOfficialSiteClient>();
        var expected = new[] { new GameCardRecord(Name.From("alice"), Id: "card1", IsActive: true) };
        officialSite.Setup(s => s.SignIn(MixEnum.Phoenix, "user", "pass", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");
        officialSite.Setup(s => s.GetGameCards(MixEnum.Phoenix, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var saga = BuildSaga(officialSite: officialSite);

        var result = await saga.Handle(new GetGameCardsQuery("user", "pass"), CancellationToken.None);

        Assert.Same(expected, result);
    }

    private static readonly Guid ImportUserId = Guid.Parse("99999999-9999-9999-9999-999999999999");
    private static readonly Uri NewAvatar = new("https://example.invalid/new-avatar.png");

    private static ImportOfficialPlayerScoresCommand ImportCommand(MixEnum mix = MixEnum.Phoenix)
    {
        return new ImportOfficialPlayerScoresCommand("user", "pass", "NEWTAG", false, mix);
    }

    private sealed record ImportFixture(
        Mock<IOfficialSiteClient> Site,
        Mock<IMediator> Mediator,
        Mock<ICurrentUserAccessor> CurrentUser,
        Mock<ISessionDeliveryClient> SessionDelivery,
        Mock<IBus> Bus,
        Dictionary<string, string> UiSettings,
        User ExistingUser);

    private static ImportFixture ArrangeImport(
        IEnumerable<OfficialRecordedScore>? officialScores = null,
        IEnumerable<RecordedPhoenixScore>? existingScores = null,
        string accountName = "NEWTAG",
        int maxPages = 5,
        Dictionary<string, string>? uiSettings = null,
        MixEnum mix = MixEnum.Phoenix,
        string cardId = "card1")
    {
        var existingUser = new User(ImportUserId, Name.From("OldName"), true, Name.From("OLDTAG"),
            new Uri("https://example.invalid/old-avatar.png"), Name.From("Canada"));
        var settings = uiSettings ?? new Dictionary<string, string>();

        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.Setup(c => c.User).Returns(existingUser);

        var site = new Mock<IOfficialSiteClient>();
        site.Setup(s => s.SignIn(mix, "user", "pass", It.IsAny<CancellationToken>()))
            .ReturnsAsync("sid123");
        site.Setup(s => s.GetAccountData(mix, It.IsAny<string>(), cardId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PiuGameAccountDataImport(NewAvatar, Name.From(accountName),
                new[] { Name.From("Title A"), Name.From("Title B") }, "sid123"));
        site.Setup(s => s.GetScorePageCount(mix, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(maxPages);
        site.Setup(s => s.GetRecordedScores(mix, ImportUserId, It.IsAny<string>(), cardId, It.IsAny<bool>(),
                It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScrapedScores((officialScores ?? Array.Empty<OfficialRecordedScore>()).ToArray(),
                Array.Empty<RecordObservedPlaysCommand.ObservedPlay>()));
        site.Setup(s => s.GetGameCards(mix, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new GameCardRecord(Name.From("NEWTAG"), Id: cardId, IsActive: true) });

        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingScores ?? Array.Empty<RecordedPhoenixScore>());
        mediator.Setup(m => m.Send(It.IsAny<ClaimScoreBatchCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreSaveResult>());
        mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(settings);

        return new ImportFixture(site, mediator, currentUser, new Mock<ISessionDeliveryClient>(),
            new Mock<IBus>(), settings, existingUser);
    }

    private static OfficialLeaderboardSaga BuildImportSaga(ImportFixture f)
    {
        return BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser,
            mediator: f.Mediator, sessionDelivery: f.SessionDelivery, bus: f.Bus);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-008")]
    public async Task ImportSavesOnlyNewOrImprovedScores()
    {
        var chartSame = new ChartBuilder().Build();
        var chartNew = new ChartBuilder().Build();
        var chartUnbroke = new ChartBuilder().Build();
        var chartWorse = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[]
            {
                new OfficialRecordedScore(chartSame, 900000, PhoenixPlate.TalentedGame),
                new OfficialRecordedScore(chartNew, 920000, PhoenixPlate.FairGame),
                new OfficialRecordedScore(chartUnbroke, 850000, PhoenixPlate.RoughGame),
                new OfficialRecordedScore(chartWorse, 900000, PhoenixPlate.RoughGame)
            },
            existingScores: new[]
            {
                new RecordedPhoenixScore(chartSame.Id, 900000, PhoenixPlate.TalentedGame, false, Now),
                new RecordedPhoenixScore(chartUnbroke.Id, null, null, true, Now),
                new RecordedPhoenixScore(chartWorse.Id, 950000, PhoenixPlate.SuperbGame, false, Now)
            });
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == chartNew.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == chartUnbroke.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ImportStampsOneRunIdAcrossEverySubmission()
    {
        var chartA = new ChartBuilder().Build();
        var chartB = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[]
            {
                new OfficialRecordedScore(chartA, 920000, PhoenixPlate.FairGame),
                new OfficialRecordedScore(chartB, 930000, PhoenixPlate.FairGame)
            },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        var sessionIds = new List<Guid?>();
        f.Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ScoreSaveResult>, CancellationToken>((cmd, _) =>
                sessionIds.Add(((UpdatePhoenixBestAttemptCommand)cmd).SessionId));

        await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.Equal(2, sessionIds.Count);
        Assert.NotNull(sessionIds[0]);
        Assert.Equal(sessionIds[0], sessionIds[1]);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task AnImportAnnouncesOnceWithTheTitlesItFound()
    {
        var f = ArrangeImport();
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<AnnounceScoreChangesCommand>(c =>
                c.UserId == ImportUserId && c.Mix == MixEnum.Phoenix &&
                c.TitlesFound!.Contains("Title A") && c.TitlesFound!.Contains("Title B")),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Bus.Verify(b => b.Publish(It.IsAny<TitlesDetectedEvent>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task TheAnnouncementCarriesWhatEverySaveChangedUnderTheRunsSession()
    {
        var chartA = new ChartBuilder().Build();
        var chartB = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[]
            {
                new OfficialRecordedScore(chartA, 920000, PhoenixPlate.FairGame),
                new OfficialRecordedScore(chartB, 930000, PhoenixPlate.FairGame)
            },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        var sentSessions = new List<Guid?>();
        f.Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ScoreSaveResult>, CancellationToken>((cmd, _) =>
                sentSessions.Add(((UpdatePhoenixBestAttemptCommand)cmd).SessionId))
            .ReturnsAsync((IRequest<ScoreSaveResult> cmd, CancellationToken _) =>
                new ScoreSaveResult(((UpdatePhoenixBestAttemptCommand)cmd).ChartId, ScoreSaveChange.NewPass));
        AnnounceScoreChangesCommand? announced = null;
        f.Mediator.Setup(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest, CancellationToken>((cmd, _) => announced = (AnnounceScoreChangesCommand)cmd);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.NotNull(announced);
        Assert.Equal(sentSessions[0], announced!.SessionId);
        Assert.Equal(new[] { chartA.Id, chartB.Id }.OrderBy(id => id),
            announced.Saves.Where(r => r.Change == ScoreSaveChange.NewPass).Select(r => r.ChartId).OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task AScoreTypedJustBeforeTheRunIsAnnouncedWithIt()
    {
        var typed = Guid.NewGuid();
        var chart = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame) },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        var order = new List<string>();
        f.Mediator.Setup(m => m.Send(It.Is<ClaimScoreBatchCommand>(c =>
                c.UserId == ImportUserId && c.Mix == MixEnum.Phoenix), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("claim"))
            .ReturnsAsync(new[] { new ScoreSaveResult(typed, ScoreSaveChange.NewPass) });
        f.Site.Setup(s => s.GetRecordedScores(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(), "card1",
                It.IsAny<bool>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("scrape"))
            .ReturnsAsync(new ScrapedScores(new[] { new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame) },
                Array.Empty<RecordObservedPlaysCommand.ObservedPlay>()));
        f.Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<ScoreSaveResult> cmd, CancellationToken _) =>
                new ScoreSaveResult(((UpdatePhoenixBestAttemptCommand)cmd).ChartId, ScoreSaveChange.NewPass));
        AnnounceScoreChangesCommand? announced = null;
        f.Mediator.Setup(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest, CancellationToken>((cmd, _) => announced = (AnnounceScoreChangesCommand)cmd);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.Equal(new[] { "claim", "scrape" }, order);
        Assert.Equal(new[] { typed, chart.Id }.OrderBy(id => id),
            announced!.Saves.Select(r => r.ChartId).OrderBy(id => id));
    }

    [Fact]
    [Trait("Verifies", "BATCH-001")]
    public async Task EverySaveAnImportMakesIsLeftForTheRunToAnnounce()
    {
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(new ChartBuilder().Build(), 920000, PhoenixPlate.FairGame) },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.DeferAnnouncement),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => !c.DeferAnnouncement),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    public async Task TheRunAnnouncesBeforeItReportsThatChartsFinishedSaving()
    {
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(new ChartBuilder().Build(), 920000, PhoenixPlate.FairGame) },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        var order = new List<string>();
        f.Mediator.Setup(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("announce"));
        f.Mediator.Setup(m => m.Publish(It.IsAny<ImportStatusUpdatedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<ImportStatusUpdatedEvent, CancellationToken>((e, _) =>
                order.Add(e.Status == "Charts finished saving" ? "finished" : "status"));

        await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.Equal(new[] { "announce", "finished" }, order.Where(o => o != "status"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-004")]
    public async Task EverySavedTenSaysHowManyAreInAndHowManyThereAre()
    {
        var f = ArrangeImport(
            officialScores: Enumerable.Range(0, 24).Select(_ => new OfficialRecordedScore(new ChartBuilder().Build(), 920000, PhoenixPlate.FairGame)).ToArray(),
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        var steps = new List<(string Status, ImportStep? Step, int Scores)>();
        f.Mediator.Setup(m => m.Publish(It.IsAny<ImportStatusUpdatedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<ImportStatusUpdatedEvent, CancellationToken>((e, _) => steps.Add((e.Status, e.Step, e.Scores.Count())));

        await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.Equal(new (string, ImportStep?, int)[]
        {
            ("Importing your scores…", null, 0),
            ("Saving chart result 10 of 24", ImportStep.Saving(10, 24), 10),
            ("Saving chart result 20 of 24", ImportStep.Saving(20, 24), 10),
            ("Saving chart result 24 of 24", ImportStep.Saving(24, 24), 4),
            ("Charts finished saving", null, 0)
        }, steps);
    }

    [Fact]
    [Trait("Verifies", "BATCH-009")]
    public async Task AnImportThatFailsAfterSavingAnnouncesWhatItSavedOnceAndStillFails()
    {
        var chartA = new ChartBuilder().Build();
        var chartB = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[]
            {
                new OfficialRecordedScore(chartA, 920000, PhoenixPlate.FairGame),
                new OfficialRecordedScore(chartB, 930000, PhoenixPlate.FairGame)
            },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        f.Mediator.SetupSequence(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreSaveResult(chartA.Id, ScoreSaveChange.NewPass))
            .ThrowsAsync(new TimeoutException("sql"));

        await Assert.ThrowsAsync<TimeoutException>(() => saga.Handle(ImportCommand(), CancellationToken.None));

        f.Mediator.Verify(m => m.Send(It.Is<AnnounceScoreChangesCommand>(c =>
                c.Saves.Count == 1 && c.Saves[0].ChartId == chartA.Id && c.TitlesFound!.Contains("Title A")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-009")]
    public async Task AFailureAfterTheAnnouncementNeverAnnouncesASecondTime()
    {
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(new ChartBuilder().Build(), 920000, PhoenixPlate.FairGame) },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        f.Mediator.Setup(m => m.Publish(It.Is<ImportStatusUpdatedEvent>(e => e.Status == "Charts finished saving"),
            It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("hub"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => saga.Handle(ImportCommand(), CancellationToken.None));

        f.Mediator.Verify(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-009")]
    public async Task AShutdownMidImportLeavesTheAnnouncementToStartupRecovery()
    {
        var chart = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[]
            {
                new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame),
                new OfficialRecordedScore(new ChartBuilder().Build(), 930000, PhoenixPlate.FairGame)
            },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        using var shutdown = new CancellationTokenSource();
        f.Mediator.SetupSequence(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreSaveResult(chart.Id, ScoreSaveChange.NewPass))
            .Returns(() =>
            {
                shutdown.Cancel();
                return Task.FromException<ScoreSaveResult>(new OperationCanceledException(shutdown.Token));
            });

        await Assert.ThrowsAsync<OperationCanceledException>(() => saga.Handle(ImportCommand(), shutdown.Token));

        f.Mediator.Verify(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BATCH-009")]
    public async Task APageBookmarkFailureStillAnnouncesWhatTheRunSaved()
    {
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(new ChartBuilder().Build(), 920000, PhoenixPlate.FairGame) },
            existingScores: Array.Empty<RecordedPhoenixScore>());
        var saga = BuildImportSaga(f);
        f.Mediator.Setup(m => m.Send(It.Is<SaveUserUiSettingCommand>(c => c.SettingName == "PreviousPageCount"),
            It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException("sql"));

        await Assert.ThrowsAsync<TimeoutException>(() => saga.Handle(ImportCommand(), CancellationToken.None));

        f.Mediator.Verify(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-005")]
    public async Task ImportLinksTheGameTagToTheImportingAccount()
    {
        var f = ArrangeImport(mix: MixEnum.Phoenix2);
        var identity = new Mock<IOfficialPlayerIdentityRepository>();
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, identity: identity);

        await saga.Handle(ImportCommand(mix: MixEnum.Phoenix2), CancellationToken.None);

        identity.Verify(i => i.LinkPlayer(MixEnum.Phoenix2, "NEWTAG", ImportUserId,
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnImportThatNamesNoCardOrTagStillSavesWhatTheAccountHolds()
    {
        var chart = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame) },
            existingScores: Array.Empty<RecordedPhoenixScore>(),
            cardId: "");
        var identity = new Mock<IOfficialPlayerIdentityRepository>();
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, identity: identity);

        await saga.Handle(new ExecuteImportCommand(ImportUserId, MixEnum.Phoenix, "sid123", "", "", false,
            Guid.NewGuid(), ImportKind.Standard), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c => c.ChartId == chart.Id),
            It.IsAny<CancellationToken>()), Times.Once);
        identity.Verify(i => i.LinkPlayer(MixEnum.Phoenix, "NEWTAG", ImportUserId,
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-005")]
    public async Task AFailedLoginNeverLinksATag()
    {
        var f = ArrangeImport(accountName: "INVALID");
        var identity = new Mock<IOfficialPlayerIdentityRepository>();
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, identity: identity);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        identity.Verify(i => i.LinkPlayer(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<Guid>(),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "AVATAR-003")]
    public async Task ImportUpdatesGameTagAndAvatarPreservingOtherProfileFields()
    {
        var f = ArrangeImport();
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<UpdateUserGameProfileCommand>(c =>
                c.GameTag.ToString() == "NEWTAG" &&
                c.AvatarUrl == NewAvatar),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-001")]
    [Trait("Verifies", "PGSESS-001")]
    public async Task ImportOffersTheSessionToTheToolsThePlayerGrantedIt()
    {
        var f = ArrangeImport();
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.SessionDelivery.Verify(d => d.DeliverSession(ImportUserId, MixEnum.Phoenix,
            It.IsAny<RedactedString>(), "NEWTAG", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-001")]
    [Trait("Verifies", "IMPMAP-017")]
    [Trait("Verifies", "PGSESS-010")]
    public async Task AFailedSessionDeliveryNeitherAbortsTheImportNorSurfacesToThePlayer()
    {
        var f = ArrangeImport();
        f.SessionDelivery.Setup(d => d.DeliverSession(It.IsAny<Guid>(), It.IsAny<MixEnum>(),
                It.IsAny<RedactedString>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("their server is down"));
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Publish(It.IsAny<ImportStatusErrorEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        f.Mediator.Verify(m => m.Send(It.IsAny<UpdateUserGameProfileCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task ImportRequestsOnlyPagesNewerThanLastImport()
    {
        var f = ArrangeImport(maxPages: 5,
            uiSettings: new Dictionary<string, string> { ["PreviousPageCount"] = "3" });
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Site.Verify(s => s.GetRecordedScores(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(), "card1", false, 3,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-001")]
    public async Task ImportStoresPageCountForNextImport()
    {
        var f = ArrangeImport(maxPages: 5);
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<SaveUserUiSettingCommand>(c =>
                c.SettingName == "PreviousPageCount" && c.NewValue == "5"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ImportReportsInvalidLoginAsAnErrorAndStops()
    {
        var f = ArrangeImport(accountName: "INVALID");
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Mediator.Verify(m => m.Publish(It.Is<ImportStatusErrorEvent>(e =>
                e.Error == "Invalid Login Information"),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Site.Verify(s => s.GetRecordedScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<int?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Phoenix2ImportReadsTheP2SiteAndStampsEverythingPhoenix2()
    {
        var chart = new ChartBuilder().Build();
        var f = ArrangeImport(mix: MixEnum.Phoenix2,
            officialScores: new[] { new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame) });
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(mix: MixEnum.Phoenix2), CancellationToken.None);

        f.Site.Verify(s => s.GetAccountData(MixEnum.Phoenix2, It.IsAny<string>(), "card1",
            It.IsAny<CancellationToken>()), Times.Once);
        f.Site.Verify(s => s.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, It.IsAny<string>(), "card1",
            It.IsAny<bool>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()),
            Times.Once);

        f.Mediator.Verify(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q =>
                q.UserId == ImportUserId && q.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);

        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c =>
                c.ChartId == chart.Id && c.Mix == MixEnum.Phoenix2 &&
                c.Source == ScoreJournalEntry.OfficialImportSource),
            It.IsAny<CancellationToken>()), Times.Once);

        f.Mediator.Verify(m => m.Publish(It.Is<ImportStatusUpdatedEvent>(e => e.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        f.Mediator.Verify(m => m.Publish(It.Is<ImportStatusUpdatedEvent>(e => e.Mix != MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Mediator.Verify(m => m.Send(It.Is<AnnounceScoreChangesCommand>(c =>
                c.UserId == ImportUserId && c.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-009")]
    public async Task Phoenix2ImportIgnoresPageCountsEntirely()
    {
        var chart = new ChartBuilder().Build();
        var f = ArrangeImport(mix: MixEnum.Phoenix2,
            uiSettings: new Dictionary<string, string>
            {
                ["PreviousPageCount"] = "2",
                ["PreviousPageCount__Phoenix2"] = "4"
            },
            officialScores: new[]
            {
                new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame, false,
                    new DateTimeOffset(2026, 7, 17, 23, 11, 30, TimeSpan.FromHours(9))),
                new OfficialRecordedScore(new ChartBuilder().Build(), 930000, PhoenixPlate.FairGame, false,
                    new DateTimeOffset(2026, 7, 17, 23, 16, 30, TimeSpan.FromHours(9)))
            });
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(mix: MixEnum.Phoenix2), CancellationToken.None);

        f.Site.Verify(s => s.GetRecordedScores(MixEnum.Phoenix2, ImportUserId, It.IsAny<string>(), "card1", false,
            null, It.IsAny<CancellationToken>()), Times.Once);
        f.Site.Verify(s => s.GetScorePageCount(MixEnum.Phoenix2, It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        f.Mediator.Verify(m => m.Send(It.Is<SaveUserUiSettingCommand>(c =>
                c.SettingName.StartsWith("PreviousPageCount")),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-013")]
    [Trait("Verifies", "IMPMAP-001")]
    public async Task Phoenix2ImportBackfillsUnclaimedCardAliasesAndNeverRepointsOwnedOnes()
    {
        var f = ArrangeImport(mix: MixEnum.Phoenix2, cardId: "7770001");
        f.Site.Setup(s => s.GetGameCards(MixEnum.Phoenix2, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new GameCardRecord(Name.From("NEWTAG"), Id: "7770001", IsActive: true),
                new GameCardRecord(Name.From("ALTTAG"), Id: "7770002", IsActive: false)
            });
        var otherUser = new UserBuilder().Build();
        f.Mediator.Setup(m => m.Send(It.Is<GetUserByExternalLoginQuery>(q =>
                q.ExternalId == "card:7770002" && q.LoginProviderName == "PiuGame"),
            It.IsAny<CancellationToken>())).ReturnsAsync(otherUser);
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(mix: MixEnum.Phoenix2), CancellationToken.None);

        f.Mediator.Verify(m => m.Send(It.Is<CreateExternalLoginCommand>(c =>
                c.UserId == ImportUserId && c.ExternalId == "card:7770001" && c.LoginProviderName == "PiuGame"),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.Is<CreateExternalLoginCommand>(c => c.ExternalId == "card:7770002"),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-013")]
    [Trait("Verifies", "IMPMAP-001")]
    public async Task PhoenixImportDoesNotTouchCardAliases()
    {
        var f = ArrangeImport();
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Site.Verify(s => s.GetGameCards(It.IsAny<MixEnum>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.IsAny<CreateExternalLoginCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static readonly Guid CensusChartId = Guid.NewGuid();
    private static readonly Guid MissingChartId = Guid.NewGuid();

    private static ExecuteImportCommand Execute(ImportKind kind, Guid? sessionId = null, bool includeBroken = false)
    {
        return new ExecuteImportCommand(ImportUserId, MixEnum.Phoenix, "sid123", "card1", "NEWTAG", includeBroken,
            sessionId ?? Guid.NewGuid(), kind);
    }

    private static Chart LevelEighteen(Guid id)
    {
        return new ChartBuilder().WithId(id).WithType(ChartType.Single).WithLevel(18).Build();
    }

    private static void ArrangeCensus(ImportFixture f, int passes,
        params OfficialRecordedScore[] reread)
    {
        f.Site.Setup(s => s.GetOfficialCensus(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountCensus(MixEnum.Phoenix,
                new Dictionary<string, CensusBucket>(StringComparer.Ordinal)
                {
                    ["18"] = new("18", passes, new Dictionary<string, int>(), new Dictionary<string, int>())
                }, 64466));
        f.Site.Setup(s => s.GetBestScoresIn(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reread);
    }

    private static ImportFixture ArrangeCheck()
    {
        return ArrangeImport(existingScores: new[]
        {
            new RecordedPhoenixScore(CensusChartId, PhoenixScore.From(990000), PhoenixPlate.MarvelousGame, false,
                DateTimeOffset.UnixEpoch)
        });
    }

    private static OfficialLeaderboardSaga BuildCheckSaga(ImportFixture f)
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { LevelEighteen(CensusChartId), LevelEighteen(MissingChartId) });
        return BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, charts: charts);
    }

    [Fact]
    [Trait("Verifies", "CHECK-003")]
    [Trait("Verifies", "IMPMAP-001")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task ACheckImportsBeforeItCounts()
    {
        var f = ArrangeCheck();
        ArrangeCensus(f, 1);
        var order = new List<string>();
        f.Site.Setup(s => s.GetRecordedScores(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(), "card1",
                It.IsAny<bool>(), It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("import"))
            .ReturnsAsync(new ScrapedScores(Array.Empty<OfficialRecordedScore>(),
                Array.Empty<RecordObservedPlaysCommand.ObservedPlay>()));
        f.Site.Setup(s => s.GetOfficialCensus(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("census"))
            .ReturnsAsync(new AccountCensus(MixEnum.Phoenix, new Dictionary<string, CensusBucket>(), 0));

        await BuildCheckSaga(f).Handle(Execute(ImportKind.Check), CancellationToken.None);

        Assert.Equal(new[] { "import", "census" }, order);
    }

    [Fact]
    [Trait("Verifies", "CHECK-003")]
    public async Task AStandardImportNeverCountsOrReReads()
    {
        var f = ArrangeCheck();
        ArrangeCensus(f, 2);

        await BuildCheckSaga(f).Handle(Execute(ImportKind.Standard), CancellationToken.None);

        f.Site.Verify(s => s.GetOfficialCensus(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Site.Verify(s => s.GetBestScoresIn(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
        f.Mediator.Verify(m => m.Publish(It.IsAny<ImportCheckCompletedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHECK-011")]
    [Trait("Verifies", "CHECK-015")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task ACleanAccountIsCountedAndNothingMoreIsRead()
    {
        var f = ArrangeCheck();
        ArrangeCensus(f, 1);

        await BuildCheckSaga(f).Handle(Execute(ImportKind.Check), CancellationToken.None);

        f.Mediator.Verify(m => m.Publish(
            It.Is<ImportCheckCompletedEvent>(e => e.UserId == ImportUserId && e.Added == 0 && e.Checked == 1),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Site.Verify(s => s.GetBestScoresIn(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHECK-003")]
    [Trait("Verifies", "CHECK-011")]
    [Trait("Verifies", "CHECK-015")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task AShortLevelIsReReadAndWhatItYieldsIsSavedIntoTheRunsSession()
    {
        var f = ArrangeCheck();
        ArrangeCensus(f, 2, new OfficialRecordedScore(LevelEighteen(MissingChartId), PhoenixScore.From(996408),
            PhoenixPlate.MarvelousGame));
        var sessionId = Guid.NewGuid();

        var written = await BuildCheckSaga(f).Handle(Execute(ImportKind.Check, sessionId), CancellationToken.None);

        f.Site.Verify(s => s.GetBestScoresIn(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(),
            It.Is<IReadOnlyCollection<string>>(b => b.SequenceEqual(new[] { "18" })), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Send(It.Is<UpdatePhoenixBestAttemptCommand>(c =>
                c.ChartId == MissingChartId && c.SessionId == sessionId && c.DeferAnnouncement),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Publish(It.Is<ImportCheckCompletedEvent>(e => e.Added == 1 && e.Checked == 2),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(1, written);
    }

    [Fact]
    [Trait("Verifies", "CHECK-012")]
    [Trait("Verifies", "CHECK-015")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task ADeepScanWalksEverythingWithoutCountingFirst()
    {
        var f = ArrangeCheck();
        ArrangeCensus(f, 1, new OfficialRecordedScore(LevelEighteen(CensusChartId), PhoenixScore.From(990000),
            PhoenixPlate.MarvelousGame));

        await BuildCheckSaga(f).Handle(Execute(ImportKind.DeepScan), CancellationToken.None);

        f.Site.Verify(s => s.GetOfficialCensus(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Site.Verify(s => s.GetBestScoresIn(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(),
            It.Is<IReadOnlyCollection<string>>(b => b.SequenceEqual(new[] { CensusBuckets.All })), It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Once);
        f.Mediator.Verify(m => m.Publish(It.Is<ImportCheckCompletedEvent>(e => e.Added == 0 && e.Checked == 1),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(ImportKind.Check, true)]
    [InlineData(ImportKind.Check, false)]
    [InlineData(ImportKind.DeepScan, true)]
    [InlineData(ImportKind.DeepScan, false)]
    [Trait("Verifies", "BEST-008")]
    [Trait("Verifies", "CHECK-003")]
    [Trait("Verifies", "CHECK-013")]
    [Trait("Verifies", "IMPMAP-016")]
    public async Task BothPassesReadBrokenBestsExactlyWhenThePlayerChose(ImportKind kind, bool includeBroken)
    {
        var f = ArrangeCheck();
        ArrangeCensus(f, 2);

        await BuildCheckSaga(f).Handle(Execute(kind, includeBroken: includeBroken), CancellationToken.None);

        f.Site.Verify(s => s.GetRecordedScores(MixEnum.Phoenix, ImportUserId, It.IsAny<string>(), "card1",
            includeBroken, It.IsAny<int?>(), It.IsAny<CancellationToken>()), Times.Once);
        f.Site.Verify(s => s.GetBestScoresIn(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<IReadOnlyCollection<string>>(), includeBroken, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "BATCH-007")]
    [Trait("Verifies", "CHECK-003")]
    public async Task ACheckAnnouncesBothPassesOnceAndFinishesOnce()
    {
        var chart = new ChartBuilder().Build();
        var f = ArrangeImport(
            officialScores: new[] { new OfficialRecordedScore(chart, 920000, PhoenixPlate.FairGame) },
            existingScores: new[]
            {
                new RecordedPhoenixScore(CensusChartId, PhoenixScore.From(990000), PhoenixPlate.MarvelousGame,
                    false, DateTimeOffset.UnixEpoch)
            });
        ArrangeCensus(f, 2, new OfficialRecordedScore(LevelEighteen(MissingChartId), PhoenixScore.From(996408),
            PhoenixPlate.MarvelousGame));
        f.Mediator.Setup(m => m.Send(It.IsAny<UpdatePhoenixBestAttemptCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<ScoreSaveResult> cmd, CancellationToken _) =>
                new ScoreSaveResult(((UpdatePhoenixBestAttemptCommand)cmd).ChartId, ScoreSaveChange.NewPass));
        var order = new List<string>();
        AnnounceScoreChangesCommand? announced = null;
        f.Mediator.Setup(m => m.Send(It.IsAny<AnnounceScoreChangesCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest, CancellationToken>((cmd, _) =>
            {
                announced = (AnnounceScoreChangesCommand)cmd;
                order.Add("announce");
            });
        f.Mediator.Setup(m => m.Publish(It.IsAny<ImportStatusUpdatedEvent>(), It.IsAny<CancellationToken>()))
            .Callback<ImportStatusUpdatedEvent, CancellationToken>((e, _) =>
            {
                if (e.Status == "Charts finished saving") order.Add("finished");
            });
        f.Mediator.Setup(m => m.Publish(It.IsAny<ImportCheckCompletedEvent>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("checked"));

        var written = await BuildCheckSaga(f).Handle(Execute(ImportKind.Check), CancellationToken.None);

        Assert.Equal(new[] { "announce", "finished", "checked" }, order);
        Assert.Equal(new[] { chart.Id, MissingChartId }.OrderBy(id => id),
            announced!.Saves.Select(r => r.ChartId).OrderBy(id => id));
        Assert.Equal(2, written);
    }

    [Fact]
    public async Task AnAccountPiugameCannotResolveIsNeverCounted()
    {
        var f = ArrangeImport(accountName: "INVALID");
        ArrangeCensus(f, 2);

        await BuildCheckSaga(f).Handle(Execute(ImportKind.Check), CancellationToken.None);

        f.Site.Verify(s => s.GetOfficialCensus(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        f.Mediator.Verify(m => m.Publish(It.IsAny<ImportCheckCompletedEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static Mock<IImportConcurrencyGuard> GuardAnswering(ImportSlot slot)
    {
        var guard = new Mock<IImportConcurrencyGuard>();
        guard.Setup(g => g.TryBegin(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(),
            It.IsAny<bool>())).Returns(slot);
        return guard;
    }

    [Theory]
    [InlineData(false, OfficialImportOutcome.AlreadyRunning)]
    [InlineData(true, OfficialImportOutcome.CoolingDown)]
    public async Task AV1ImportRefusedByTheSlotNeverSignsIn(bool coolingDown, OfficialImportOutcome outcome)
    {
        var f = ArrangeImport();
        var guard = GuardAnswering(coolingDown
            ? new ImportSlot(ImportSlotOutcome.CoolingDown, TimeSpan.FromMinutes(3))
            : ImportSlot.AlreadyRunning);
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, guard: guard);

        var result = await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.Equal(outcome, result.Outcome);
        Assert.Equal(coolingDown ? TimeSpan.FromMinutes(3) : null, result.RetryAfter);
        f.Site.Verify(s => s.SignIn(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        guard.Verify(g => g.TryBegin(ImportUserId, MixEnum.Phoenix, Now, true), Times.Once);
        guard.Verify(g => g.End(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task AV1ImportStartsTheClockAndHandsTheSlotBack()
    {
        var f = ArrangeImport();
        var guard = GuardAnswering(ImportSlot.Taken);
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, guard: guard);

        var result = await saga.Handle(ImportCommand(), CancellationToken.None);

        Assert.Equal(OfficialImportOutcome.Imported, result.Outcome);
        guard.Verify(g => g.Started(ImportUserId, MixEnum.Phoenix, Now), Times.Once);
        guard.Verify(g => g.End(ImportUserId), Times.Once);
    }

    [Fact]
    public async Task AV1ImportThatFailsStillHandsTheSlotBack()
    {
        var f = ArrangeImport();
        f.Site.Setup(s => s.SignIn(MixEnum.Phoenix, "user", "pass", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCredentialException("no"));
        var guard = GuardAnswering(ImportSlot.Taken);
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, guard: guard);

        await Assert.ThrowsAsync<InvalidCredentialException>(() => saga.Handle(ImportCommand(),
            CancellationToken.None));

        guard.Verify(g => g.End(ImportUserId), Times.Once);
        guard.Verify(g => g.Started(It.IsAny<Guid>(), It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-002")]
    public async Task AV1ImportPicksTheNamedCardOffItsOwnSignIn()
    {
        var f = ArrangeImport(cardId: "card2");
        f.Site.Setup(s => s.GetGameCards(MixEnum.Phoenix, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new GameCardRecord(Name.From("OTHER"), Id: "card1", IsActive: true),
                new GameCardRecord(Name.From("NEWTAG"), Id: "card2", IsActive: false)
            });
        var saga = BuildImportSaga(f);

        await saga.Handle(ImportCommand(), CancellationToken.None);

        f.Site.Verify(s => s.SignIn(MixEnum.Phoenix, "user", "pass", It.IsAny<CancellationToken>()), Times.Once);
        f.Site.Verify(s => s.GetAccountData(MixEnum.Phoenix, It.IsAny<string>(), "card2",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-002")]
    public async Task AV1ImportNamingNoCardTakesTheAccountsFirst()
    {
        var f = ArrangeImport(cardId: "card7");
        f.Site.Setup(s => s.GetGameCards(MixEnum.Phoenix, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new GameCardRecord(Name.From("FIRST"), Id: "card7", IsActive: false),
                new GameCardRecord(Name.From("SECOND"), Id: "card8", IsActive: true)
            });
        var saga = BuildImportSaga(f);

        var result = await saga.Handle(new ImportOfficialPlayerScoresCommand("user", "pass", "", false),
            CancellationToken.None);

        Assert.Equal(OfficialImportOutcome.Imported, result.Outcome);
        f.Site.Verify(s => s.GetAccountData(MixEnum.Phoenix, It.IsAny<string>(), "card7",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "IMPMAP-002")]
    public async Task AV1ImportNamingACardTheAccountLacksImportsNothing()
    {
        var f = ArrangeImport();
        var guard = GuardAnswering(ImportSlot.Taken);
        var saga = BuildSaga(officialSite: f.Site, currentUser: f.CurrentUser, mediator: f.Mediator,
            sessionDelivery: f.SessionDelivery, bus: f.Bus, guard: guard);

        var result = await saga.Handle(new ImportOfficialPlayerScoresCommand("user", "pass", "NOBODY", false),
            CancellationToken.None);

        Assert.Equal(OfficialImportOutcome.GameTagNotFound, result.Outcome);
        f.Site.Verify(s => s.GetAccountData(It.IsAny<MixEnum>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
        guard.Verify(g => g.End(ImportUserId), Times.Once);
    }

    private static OfficialLeaderboardSaga BuildSaga(
        Mock<IOfficialSiteClient>? officialSite = null,
        Mock<IOfficialPlayerIdentityRepository>? identity = null,
        Mock<ICurrentUserAccessor>? currentUser = null,
        Mock<IMediator>? mediator = null,
        Mock<ISessionDeliveryClient>? sessionDelivery = null,
        Mock<IBus>? bus = null,
        Mock<IFileUploadClient>? files = null,
        Mock<IChartRepository>? charts = null,
        Mock<IDateTimeOffsetAccessor>? dateTime = null,
        Mock<IImportConcurrencyGuard>? guard = null)
    {
        officialSite ??= new Mock<IOfficialSiteClient>();
        identity ??= new Mock<IOfficialPlayerIdentityRepository>();
        currentUser ??= new Mock<ICurrentUserAccessor>();
        mediator ??= new Mock<IMediator>();
        sessionDelivery ??= new Mock<ISessionDeliveryClient>();
        bus ??= new Mock<IBus>();
        files ??= new Mock<IFileUploadClient>();
        charts ??= new Mock<IChartRepository>();
        dateTime ??= FakeDateTime.At(Now);
        return new OfficialLeaderboardSaga(officialSite.Object,
            identity.Object, currentUser.Object, mediator.Object, sessionDelivery.Object,
            NullLogger<OfficialLeaderboardSaga>.Instance, bus.Object, files.Object, charts.Object,
            dateTime.Object, (guard ?? new Mock<IImportConcurrencyGuard>()).Object);
    }
}
