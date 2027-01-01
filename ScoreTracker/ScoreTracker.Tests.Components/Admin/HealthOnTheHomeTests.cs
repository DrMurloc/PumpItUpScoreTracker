using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class HealthOnTheHomeTests : AdminTestBase
{
    private static readonly string[] WhatWaits = ["2 one-time presses left"];

    private IRenderedFragment Open(string address = "/Admin") => Open<AdminHome>(address);

    private static (string Heading, string Note) Says(IRenderedFragment page) => (Words(page.Find("h1")), Words(page.Find(".ad-hero .note")));

    private static string[] NewsOf(IRenderedFragment page, string part) => page.FindAll($".part[data-node={part}] .news").Select(Words).ToArray();

    private static string[] Lines(IRenderedFragment page) => page.FindAll(".ad-news > li").Select(Words).ToArray();

    private static string ServerSays(IRenderedFragment page, string server) => Words(page.Find($".server[data-node={server}] small"));

    private static string[] Figures(IRenderedFragment page) => page.FindAll(".figure").Select(Words).ToArray();

    private static string?[] Taken(IRenderedFragment page) => page.FindAll(".part[data-taken]").Select(part => part.GetAttribute("data-node")).ToArray();

    private static AngleSharp.Dom.IElement Button(IRenderedFragment page, string words) => page.FindAll(".ad-room button").Single(button => Words(button) == words);

    private void AnUnluckyMorning()
    {
        Telemetry = Measured((ago, hour) => ago switch { 1 => hour with { Timeouts = 16, Slowest = TimeSpan.FromMilliseconds(691) }, 5 => hour with { Timeouts = 21 - 16 }, _ => hour });
        GivenRun(Run("rollup-season-stats", new DateTimeOffset(2026, 12, 24, 10, 45, 35, TimeSpan.Zero), RunOutcome.Crashed, error: ATimeout));
        GivenRun(Run("Backfill max combos", new DateTimeOffset(2026, 12, 24, 14, 57, 7, TimeSpan.Zero), RunOutcome.Crashed, RunKind.Press, ATimeout));
        Starts = [new SiteStartRecord(new DateTimeOffset(2026, 12, 24, 14, 47, 56, TimeSpan.Zero), "a", false)];
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    [Trait("Verifies", "HEALTH-004")]
    [Trait("Verifies", "HEALTH-005")]
    public void ASlowDatabaseIsTheFirstSentenceAndMarksWhatCrashedOnIt()
    {
        AnUnluckyMorning();
        ToolsInUse.Add(Tool("Slow Ledger", day: _ => Sent(10, 9, 9)));

        var page = Open();

        Assert.Equal(("The database is too slow", "16 timeouts between 9 AM and 10 AM, 21 since yesterday. 2 things crashed on it, in 2 parts. The last one at 9:57 AM."), Says(page));
        Assert.Equal(("See how it went", "/Admin/Site/database"), (Words(page.Find(".ad-hero .piu-actions > a")), page.Find(".ad-hero .piu-actions > a").GetAttribute("href")));
        Assert.Equal("Start nothing long now. Run what crashed again once an hour has gone by without a timeout.", Words(page.Find(".ad-hero .do")));
        Assert.Equal(["Slow Ledger loses over half of what it’s sent See it I know"], Lines(page));
        Assert.Equal("The database takes this with it", Words(page.Find(".takes")));
        Assert.Equal(["Imports", "Ratings"], Taken(page));
        Assert.Equal(["Season ratings crashed 5:45 AM"], NewsOf(page, "Ratings"));
        Assert.Equal(["Your press Backfill max combos crashed 9:57 AM", .. WhatWaits], NewsOf(page, "Imports"));
        Assert.Contains("[\"Site\",\"Ratings\",\"broken\"]", page.Find("[data-ties]").GetAttribute("data-ties"));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-007")]
    public void TheSiteSaysItsSpeedItsTimeoutsAndItsRestarts()
    {
        AnUnluckyMorning();

        var page = Open();

        Assert.Equal(["691 ms slowest 1 in 20 pages", "21 database timeouts, 24 hours", "1 restart in 24 hours, last 9:47 AM"], Figures(page));
        Assert.Equal("broken", page.Find(".ground").GetAttribute("data-condition"));
        Assert.Equal((24, "danger"), (page.FindAll(".ground .bars i").Count, page.FindAll(".ground .bars i")[22].GetAttribute("data-tone")));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void OutOfMemoryComesBeforeTheDatabase()
    {
        AnUnluckyMorning();
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Slowest = TimeSpan.FromSeconds(5.4), FailedShare = 1 / 89d } : hour) with { OutOfMemory = [Now.AddMinutes(-68)] };

        var page = Open();

        Assert.Equal(("The site is out of memory", "Since 8:52 AM. 1 page in 20 takes over 5.4 s, and 1 in 89 fails."), Says(page));
        Assert.Equal(("See the last 24 hours", "/Admin/Site"), (Words(page.Find(".ad-hero .piu-actions > a")), page.Find(".ad-hero .piu-actions > a").GetAttribute("href")));
        Assert.Equal(["The database is too slow See it"], Lines(page));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-005")]
    [Trait("Verifies", "HEALTH-006")]
    public void WhenPiuGameIsSilentWhatHangsOnItSaysWhatThatMeans()
    {
        Telemetry = Measured(server: (server, ago, hour) => server == RemoteServer.PiuGame && ago < 5 ? hour with { Failed = 10, Slowest = TimeSpan.FromSeconds(30.3) } : hour);

        var page = Open();

        Assert.Equal(("PIUGAME isn’t answering", "Since 6 AM, 1 in 4 calls to it fails, and slow ones wait 30 s. It’s their site: nothing to fix here."), Says(page));
        Assert.Equal("Players can import again when it’s back. If it’s still down Sunday at 11:30 AM, run the official boards by hand afterwards.", Words(page.Find(".ad-hero .do")));
        Assert.Equal("1 in 4 fails", ServerSays(page, "piugame"));
        Assert.Equal(["Imports and PIUGAME sign-ins fail", .. WhatWaits], NewsOf(page, "Imports"));
        Assert.Equal(["Reads the boards Sunday at 11:30 AM"], NewsOf(page, "Boards"));
        Assert.Equal(["Only typed scores move a rating"], NewsOf(page, "Ratings"));
        Assert.Equal(["Imports", "Boards", "Ratings", "TierLists", "Events", "Tools", "Discord"], Taken(page));

        var asked = Open("/Admin?see=piugame");
        Assert.Equal("PIUGAME isn’t answering", Says(asked).Heading);
        Assert.Contains("Players can import again", Says(asked).Note);
        Assert.Equal("real", asked.Find(".server[data-node=piugame]").GetAttribute("data-cause"));
        Assert.Equal("PIUGAME, the last 24 hours", Words(asked.Find(".ad-room .piu-panel h2")));
        Assert.Equal(5, asked.FindAll(".piu-hourtracks .track")[0].QuerySelectorAll("i[data-tone=danger]").Length);
        Assert.Contains("25% failed", asked.Find(".piu-hourtracks").GetAttribute("data-says"));
    }

    [Theory]
    [Trait("Verifies", "HEALTH-006")]
    [InlineData(40, "Nearly all fail", "nearly all calls to it fail")]
    [InlineData(20, "1 in 2 fails", "1 in 2 calls to it fails")]
    public void AServerThatIsGoneSaysSoInWords(int failed, string card, string note)
    {
        Telemetry = Measured(server: (server, _, hour) => server == RemoteServer.PiuGame ? hour with { Failed = failed, Slowest = TimeSpan.FromSeconds(30) } : hour);

        Assert.Equal(card, ServerSays(Open(), "piugame"));
        Assert.Contains(note, Says(Open()).Note);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-006")]
    public void NobodyElsesServerMakesTroubleAndPhoenixIsNeverYellow()
    {
        Telemetry = Measured(server: (server, _, hour) => server == RemoteServer.PiuGame ? hour : hour with { Failed = 8, Slowest = TimeSpan.FromSeconds(12) });

        var page = Open();

        Assert.Equal("Everything is fine", Says(page).Heading);
        Assert.Equal(("Answers", "1 in 5 fails, as ever", "1 in 5 fails", "1 in 5 fails"), (ServerSays(page, "piugame"), ServerSays(page, "piugame-phoenix"), ServerSays(page, "am-pass"), ServerSays(page, "discord")));
        Assert.Equal(("Not measured", "Not measured", "All take it"), (ServerSays(page, "piu-center"), ServerSays(page, "translator"), ServerSays(page, "tool-servers")));
        Assert.Equal(["am-pass", "discord"], page.FindAll(".server[data-condition]").Select(server => server.GetAttribute("data-node")));
        Assert.Empty(Open("/Admin?see=piugame-phoenix").FindAll(".piu-hourtracks i[data-tone=danger]"));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-006")]
    public void AServerNobodyCalledInADayCannotBeTold()
    {
        Telemetry = Measured() with { Servers = [] };

        Assert.Equal("Can’t tell", ServerSays(Open(), "am-pass"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    [Trait("Verifies", "HEALTH-002")]
    public async Task WhenAzureIsSilentItSaysSoAndShowsWhatTheSiteKnowsItself()
    {
        Telemetry = null;
        Boards = Boards with { Today = new ImportsTodayRecord(38, 6) };
        Starts = [new SiteStartRecord(Now.AddHours(-2), "a", false)];

        var page = Open();

        Assert.Equal(("Azure isn’t answering", "Speed, timeouts and other people’s servers are unknown for now. What the site writes down itself is still here: nothing has crashed, and 2 things wait for you, each at its part."), Says(page));
        Assert.Equal(["Answers the database, just now", "1 restart in 24 hours, last 8:00 AM", "Can’t tell speed and timeouts"], Figures(page));
        Assert.Equal(("6 of 38 imports failed on it", "Can’t tell", "Can’t tell", "Can’t tell", "Not measured"),
            (ServerSays(page, "piugame"), ServerSays(page, "piugame-phoenix"), ServerSays(page, "am-pass"), ServerSays(page, "discord"), ServerSays(page, "translator")));
        Assert.DoesNotContain("fine", page.Find(".ad-hero").TextContent, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(page.FindAll("[data-condition=broken], [data-condition=fine]"));

        Telemetry = Measured();
        await Button(page, "Ask Azure again").ClickAsync(new MouseEventArgs());

        Assert.Equal("Everything is fine", Says(page).Heading);
        Assert.Equal([false, true], Asked.Select(query => query.Again));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public async Task APageLeftOpenForHoursDoesNotTurnFineByItselfAndOffersToAskAgain()
    {
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Timeouts = 16 } : hour);
        var page = Open();
        Assert.Equal("The database is too slow", Says(page).Heading);

        Clock = Now.AddHours(3);
        await HearAsync(Run("Clear Cache", Clock, kind: RunKind.Press));
        Assert.Equal("Azure isn’t answering", Says(page).Heading);
        Assert.Equal("Can’t tell", ServerSays(page, "am-pass"));

        Telemetry = Measured(at: Clock);
        await Button(page, "Ask Azure again").ClickAsync(new MouseEventArgs());
        Assert.Equal("Everything is fine", Says(page).Heading);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public void WithACrashOnHandTheCrashStaysTheFirstLineAndAzureIsALineUnderIt()
    {
        AnUnluckyMorning();
        Telemetry = null;

        var page = Open();

        Assert.Equal(("The database is too slow", "2 things crashed on it, in 2 parts. The last one at 9:57 AM."), Says(page));
        Assert.Equal(["Azure isn’t answering Speed, timeouts and other people’s servers are unknown for now. Ask Azure again"], Lines(page));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-002")]
    public void AnErrorOnTheWayToAzureIsNoAnswerAndBreaksNothing()
    {
        Azure = () => Task.FromException<TelemetryRecord?>(new InvalidOperationException("a token nobody may see"));

        var page = Open();

        Assert.Equal("Azure isn’t answering", Says(page).Heading);
        Assert.DoesNotContain("token", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-001")]
    public async Task ThePageIsThereBeforeAzureAnswersAndNeverSaysFineBefore()
    {
        var answer = new TaskCompletionSource<TelemetryRecord?>();
        Azure = () => answer.Task;
        Comments = 1;

        var page = Open();

        Assert.Equal("true", page.Find("h1").GetAttribute("aria-busy"));
        Assert.Equal("Nothing has crashed, and 3 things wait for you, each at its part. Azure is being asked for the rest.", Says(page).Note);
        Assert.Equal(["1 reported comment"], NewsOf(page, "Players"));
        Assert.Equal(("Asking Azure", "0 restarts in 24 hours"), (ServerSays(page, "piugame"), Assert.Single(Figures(page))));
        Assert.DoesNotContain("fine", page.Find(".ad-hero").TextContent, StringComparison.OrdinalIgnoreCase);

        await page.InvokeAsync(() => answer.SetResult(Measured()));
        page.WaitForAssertion(() => Assert.Equal("Everything is fine", Says(page).Heading));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-001")]
    public async Task AzureMayAnswerWhileTheReasonOfACrashIsStillLookedUp()
    {
        var (answer, charts) = (new TaskCompletionSource<TelemetryRecord?>(), new TaskCompletionSource<IReadOnlySet<Guid>>());
        Azure = () => answer.Task;
        Mediator.Setup(m => m.Send(It.IsAny<GetKnownChartIdsQuery>(), It.IsAny<CancellationToken>())).Returns(charts.Task);
        GivenRun(Run("roll-season", Now.AddHours(-1), RunOutcome.Crashed, error: $"The given key '{Guid.NewGuid()}' was not present in the dictionary."));
        var page = Open();

        await page.InvokeAsync(() => answer.SetResult(Measured()));
        Assert.Equal("true", page.Find("h1").GetAttribute("aria-busy"));

        await page.InvokeAsync(() => charts.SetResult(new HashSet<Guid>()));
        page.WaitForAssertion(() => Assert.Equal("Season change crashed", Says(page).Heading));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-001")]
    public void ACrashIsTheFirstLineBeforeAzureAnswers()
    {
        Azure = () => new TaskCompletionSource<TelemetryRecord?>().Task;
        GivenRun(Run("roll-season", Now.AddHours(-1), RunOutcome.Crashed, error: "boom"));

        Assert.Equal("Season change crashed", Says(Open()).Heading);
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    [Trait("Verifies", "HEALTH-005")]
    [Trait("Verifies", "HEALTH-006")]
    public void AToolThatLosesDataBreaksNothingAndSaysWhy()
    {
        ToolsInUse.AddRange([Tool("Slow Ledger", mode: WebhookMode.PiuGameSession, day: _ => Sent(10, 6, 5)), Tool("Quick Notes", mode: WebhookMode.ScorePush, day: _ => Sent(10)), Tool("Chart Digger")]);

        var page = Open();

        Assert.Equal(("Nothing is broken", "One thing loses data, and it isn’t yours. 2 things wait for you, each at its part."), Says(page));
        Assert.Equal(["Slow Ledger loses over half of what it’s sent Its server takes longer than 10 seconds to answer. A session is handed over once, so what’s lost is gone. See it I know"], Lines(page));
        Assert.Equal(["Slow Ledger loses over half"], NewsOf(page, "Tools"));
        Assert.Equal("1 of 2 too slow", ServerSays(page, "tool-servers"));
        Assert.Contains("[\"tool-servers\",\"Tools\",\"needs-a-look\"]", page.Find("[data-ties]").GetAttribute("data-ties"));
        Assert.Contains("Right now: 1 of 2 too slow.", Says(Open("/Admin?see=tool-servers")).Note);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-004")]
    public void SlowPagesAreAYellowLineThatSaysHowSlow()
    {
        Telemetry = Measured((ago, hour) => ago == 1 ? hour with { Slowest = TimeSpan.FromSeconds(9.68) } : hour);

        var page = Open();

        Assert.Equal(("Nothing is broken", "2 things wait for you, each at its part."), Says(page));
        Assert.Equal(["Pages are slow 1 in 20 takes over 9.7 s. See it"], Lines(page));
        Assert.Equal("needs-a-look", page.Find(".ground").GetAttribute("data-condition"));
    }

    [Fact]
    [Trait("Verifies", "ADMIN-001")]
    [Trait("Verifies", "HEALTH-011")]
    public async Task IKnowPutsAToolAwayAndShowItAgainBringsItBack()
    {
        ToolsInUse.Add(Tool("Slow Ledger", day: _ => Sent(10, 4)));
        var page = Open();

        await Button(page, "I know").ClickAsync(new MouseEventArgs());

        Assert.Equal(new PutAwayRecord($"tool:{ToolsInUse[0].Id}", Now, .4), Assert.Single(PutAway));
        Assert.Equal(("Nothing is broken", "2 things wait for you, each at its part."), Says(page));
        Assert.Empty(Lines(page));
        Assert.Empty(NewsOf(page, "Tools"));
        Assert.Equal("You know about Slow Ledger. It comes back here if it gets worse. Show it again", Words(page.Find(".ad-known")));
        Assert.Equal("Nothing is broken", Says(Open()).Heading);

        await Button(page, "Show it again").ClickAsync(new MouseEventArgs());

        Assert.Empty(PutAway);
        Assert.Single(Lines(page));
        Assert.Empty(page.FindAll(".ad-known"));
    }

    [Fact]
    [Trait("Verifies", "HEALTH-011")]
    public async Task ASecondPressOnIKnowWhileTheFirstIsSavedDoesNothing()
    {
        ToolsInUse.Add(Tool("Slow Ledger", day: _ => Sent(10, 4)));
        var (page, saved) = (Open(), new TaskCompletionSource());
        Mediator.Setup(m => m.Send(It.IsAny<PutAwayCommand>(), It.IsAny<CancellationToken>())).Returns(saved.Task);

        var first = Button(page, "I know").ClickAsync(new MouseEventArgs());
        var second = Button(page, "I know").ClickAsync(new MouseEventArgs());
        saved.SetResult();
        await Task.WhenAll(first, second);

        Mediator.Verify(m => m.Send(It.IsAny<PutAwayCommand>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HEALTH-011")]
    public void OneThatGotWorseIsBackAndIsNoLongerPutAway()
    {
        ToolsInUse.Add(Tool("Slow Ledger", day: _ => Sent(100, 52)));
        PutAway.Add(new PutAwayRecord($"tool:{ToolsInUse[0].Id}", Now.AddDays(-2), .4));

        Assert.Single(Lines(Open()));
        Assert.Empty(PutAway);
    }
}
