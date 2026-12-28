using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public abstract class SessionsImportTestBase : LiveSessionsTestBase
{
    protected const string Leave = "You can leave this page, it runs on by itself. Import options";

    protected static readonly DateTimeOffset Now = new(2026, 7, 13, 0, 0, 0, TimeSpan.Zero);

    protected SessionsImportTestBase()
    {
        UiSettings.Setup(u => u.GetSetting(It.IsAny<string>(), It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync((string key, CancellationToken _, Guid? _) => Settings.GetValueOrDefault(key));
        UiSettings.Setup(u => u.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Callback((string key, string value, CancellationToken _) => Settings[key] = value).Returns(Task.CompletedTask);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(() => InView);
        Device.Setup(d => d.Read(It.IsAny<CancellationToken>())).ReturnsAsync(() => OnDevice);
        Device.Setup(d => d.Write(It.IsAny<StoredCredentialBlob>(), It.IsAny<CancellationToken>())).Callback((StoredCredentialBlob blob, CancellationToken _) => OnDevice = blob).Returns(Task.CompletedTask);
        Answer<GetSessionHistoryQuery, SessionHistory>(asked => asked.Mix == Nights.Mix ? Nights.History : (OtherNights?.Mix == asked.Mix ? OtherNights.History : SessionHistory.Empty));
        Answer<GetChartsQuery, IEnumerable<Chart>>(asked => (asked.Mix == Nights.Mix ? Nights : OtherNights ?? Nights).ChartsFor(asked));
        Answer<GetRecentSessionsQuery, RecentSessionsPage>(_ => new RecentSessionsPage(0, []));
        Answer<GetLastImportQuery, ImportAttemptRecord?>(asked => asked.Mix == InView ? LastRun : null);
        Answer<GetImportInProgressQuery, bool>(asked => IsRunning && asked.Mix == InView);
        Answer<GetImportRefusalQuery, ImportStartResult?>(_ => Refusal);
        Answer<GetGameCardsQuery, IEnumerable<GameCardRecord>>(_ => Cards);
        Answer<StoreImportCredentialCommand, StoredImportCredential>(_ => new StoredImportCredential(Guid.NewGuid(), "sealed"));
        TheSiteAnswers(ImportStartOutcome.Started);
    }

    protected MixEnum InView { get; set; } = MixEnum.Phoenix2;

    private protected SkylineNights? OtherNights { get; set; }

    protected ImportAttemptRecord? LastRun { get; set; }

    protected bool IsRunning { get; set; }

    protected ImportStartResult? Refusal { get; set; }

    protected GameCardRecord[] Cards { get; set; } = [new("NIGHTJAR", "1", true)];

    protected StoredCredentialBlob? OnDevice { get; set; }

    protected void ThisDeviceRemembers() => OnDevice = new StoredCredentialBlob(Guid.NewGuid(), "sealed", 0);

    protected void TheSiteAnswers(ImportStartOutcome outcome, TimeSpan? wait = null) =>
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ImportStartResult(outcome, wait));

    protected TaskCompletionSource<ImportStartResult> TheSiteTakesItsTime()
    {
        var answer = new TaskCompletionSource<ImportStartResult>();
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>())).Returns(answer.Task);
        return answer;
    }

    protected static ImportAttemptRecord Ran(ImportOutcome? outcome, int? scores = null, Guid? session = null, DateTimeOffset? started = null) =>
        new(Guid.NewGuid(), MixEnum.Phoenix2, ImportKind.Standard, started ?? At(6, 25, 23, 55), outcome == null ? null : At(6, 25, 23, 57), outcome, session, scores);

    protected static RecordedPhoenixScore Scored(Chart chart, int score = 970_000, bool isBroken = false) => new(chart.Id, PhoenixScore.From(score), isBroken ? null : PhoenixPlate.SuperbGame, isBroken, At(7, 12));

    protected Task HearAsync(string status, ImportStep? step = null, MixEnum mix = MixEnum.Phoenix2, params RecordedPhoenixScore[] scores) =>
        Hub.PublishAsync(UiTopics.User(Reno), new ImportStatusUpdatedEvent(Reno, status, scores, mix, step));

    protected Task HearItReadAsync(int page) => HearAsync($"Reading page {page} (Best Scores)", ImportStep.Reading(page));

    protected Task HearItSaveAsync(int saved, int total, params RecordedPhoenixScore[] scores) => HearAsync($"Saving chart result {saved} of {total}", ImportStep.Saving(saved, total), scores: scores);

    protected Task HearItEndAsync() => HearAsync("Charts finished saving");

    protected Task HearItFailAsync(ImportFailure? why) => Hub.PublishAsync(UiTopics.User(Reno), new ImportStatusErrorEvent(Reno, "It failed.", MixEnum.Phoenix2, why));

    protected Task HearWhatItMovedAsync(Guid? session = null) => Hub.PublishAsync(UiTopics.User(Reno), ScoreHighlightsCapturedEvent.Create(Now, Reno, MixEnum.Phoenix2, session, []));

    protected void AMomentPasses()
    {
        ThePageWaits();
        Clock.Turn(TimeSpan.FromSeconds(5));
        ThePageWaits();
    }

    private void ThePageWaits() => Assert.True(SpinWait.SpinUntil(() => Clock.IsWaitedOn, TimeSpan.FromSeconds(10)));

    private protected Guid ItIsStored(DateTimeOffset at, params Play[] plays)
    {
        var session = Nights.Night(at, plays);
        LastRun = Ran(null, session: session);
        Stored.Add(new ScoreSessionRecord(session, Reno, MixEnum.Phoenix2, "officialImport", "NIGHTJAR", "1", Now.AddMinutes(-2), Now.AddMinutes(-1), plays.Length, plays.Length, 0));
        return session;
    }

    protected static (string Title, string Note, string Button) Bar(IRenderedFragment page) => (page.Find(".piu-importbar .words > b").TextContent, NoteOf(page), page.Find(".piu-importbar .piu-btn").TextContent.Trim());

    private static string NoteOf(IRenderedFragment page) => page.Find(".piu-importbar .words > small > span:not([data-sn-offline])").TextContent.Trim();

    protected static string Headline(IRenderedFragment page) => page.Find(".sn-head > .piu-num").TextContent;

    protected static string Title(IRenderedFragment page) => page.Find("h1").TextContent;

    protected static string Total(IRenderedFragment page) => page.Find("[data-sn-total]").TextContent;

    protected static string Spoken(IRenderedFragment page) => page.FindAll("[data-sn-live] > [role=status]").Single().TextContent;

    protected static string[] Lights(IRenderedFragment page) => page.FindAll(".piu-skyline .tower").Select(tower => $"{tower.GetAttribute("data-name")} {tower.GetAttribute("data-lights")} {tower.GetAttribute("data-better")}").ToArray();

    protected static string ShownAt(IRenderedFragment page) => page.Find(".piu-skyline").GetAttribute("data-at")!;

    protected static Task PressAsync(IRenderedFragment page, string where = ".piu-importbar .piu-btn") => page.Find(where).ClickAsync(new MouseEventArgs());

    protected static Task EnterAsync(IRenderedFragment page) => PressAsync(page, ".sn-login > .go .piu-btn");

    protected static async Task TypeAsync(IRenderedFragment page, string name = "player", string password = "hunter2")
    {
        await page.Find(".piu-login [name=username]").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = name });
        await page.Find(".piu-login [name=password]").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = password });
    }

    protected static bool IsAskingForTheLogin(IRenderedFragment page) => page.FindAll("dialog .sn-login").Count == 1;

    protected void NothingWasStarted() => Mediator.Verify(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>()), Times.Never);

    private protected Play[] Passed(IEnumerable<Chart> charts) => charts.Select(New).ToArray();

    protected Chart[] Charts(int many, ChartType type = ChartType.Single, int level = 15) => Enumerable.Range(0, many).Select(at => Nights.Chart(type, level, $"{type} {level} {at}")).ToArray();
}
