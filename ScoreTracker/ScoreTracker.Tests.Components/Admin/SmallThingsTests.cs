using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Web.Pages.Admin.Parts;
using Xunit;

namespace ScoreTracker.Tests.Components.Admin;

public sealed class SmallThingsTests : AdminTestBase
{
    private const string AScript = "Microsoft.JSInterop.JSException";
    private const string ALeaver = "Microsoft.JSInterop.JSDisconnectedException";
    private const string Discord = "Discord.WebSocket.GatewayReconnectException";

    private static readonly int[] EveryDay = [.. Enumerable.Range(0, 14)];

    private static LoggedErrorRecord Error(string kind, string text, params int[] daysAgo) => new(kind, "ScoreTracker.Example.ExampleSaga+<Handle>d__1.MoveNext", text, daysAgo.Select(ago => new HourCountRecord(Now.AddDays(-ago), 1)).ToArray());

    private void Logged(params LoggedErrorRecord[] errors) => Telemetry = Measured() with { Logged = new LoggedRecord(Enumerable.Range(0, 24 * 14).ToDictionary(ago => Now.AddHours(-ago), _ => 100), errors, []) };

    private IRenderedFragment Home(string address = "/Admin") => Open<AdminHome>(address);

    private IRenderedFragment OpenPart(string part) => Open<PartPage>($"/Admin/{part}", ("Part", part));

    private static AngleSharp.Dom.IElement? Section(IRenderedFragment page) => page.FindAll("#small").SingleOrDefault();

    private static string[] Lines(IRenderedFragment page) => page.FindAll("#small > .part > .piu-daylines > .piu-dayline").Select(line => Words(line.QuerySelector("summary .words")!)).ToArray();

    private static AngleSharp.Dom.IElement Line(IRenderedFragment page, string title) => page.FindAll("#small .piu-dayline").Single(line => Words(line.QuerySelector("summary .words > b")!).StartsWith(title, StringComparison.Ordinal));

    private static AngleSharp.Dom.IElement Button(AngleSharp.Dom.IElement where, string words) => where.QuerySelectorAll("button").Single(button => Words(button) == words);

    private static TransientIssue Issue(IssueCause? cause, params AlikeErrorsRecord[] errors) => new("issue:1", cause, IssueState.NowAndThen, [], 1, Now, Now, 0) { Errors = errors };

    public static TheoryData<IssueCause, string, string> EachCause => new()
    {
        { IssueCause.SomebodyLeft, "Somebody left while a page was still working", "Site" }, { IssueCause.OutOfMemory, "The site ran out of memory", "Site" }, { IssueCause.SlowDatabase, "A question to the database took over 30 s", "Site" },
        { IssueCause.SilentPiuGame, "PIUGAME didn’t answer", "Imports" }, { IssueCause.BareMixLink, "The mix link was opened without a page to go back to", "Site" }, { IssueCause.LatePress, "A press arrived for something no longer on the page", "Site" },
        { IssueCause.BrokenScript, "A script didn’t load in somebody’s browser", "Site" }, { IssueCause.NobodySignedIn, "A page asked for a player’s own things, and nobody was signed in", "Site" }, { IssueCause.DiscordReconnect, "Discord asked the bot to reconnect", "Discord" },
        { IssueCause.DiscordRefusal, "Discord refused the bot", "Discord" }, { IssueCause.RefusedCall, "POST Example/Record is refused every time", "Tools" }, { IssueCause.OldFile, "Files from before a deploy were asked for", "Site" },
        { IssueCause.MissingSteps, "Step charts were asked for that aren’t there", "Charts" }, { IssueCause.WrongDoor, "Strangers tried doors that don’t exist", "Site" }, { IssueCause.CrashedWork, "Work crashed, and hasn’t since", "Site" }
    };

    [Theory]
    [MemberData(nameof(EachCause))]
    [Trait("Verifies", "ISSUES-002")]
    [Trait("Verifies", "ISSUES-005")]
    public void EachCauseHasItsLineItsPartAndWhatItMeans(IssueCause cause, string title, string part)
    {
        var issue = Issue(cause) with { Call = cause == IssueCause.RefusedCall ? "POST Example/Record" : null };

        Assert.Equal((title, part), (issue.Title(), issue.Part().Id));
        Assert.EndsWith(".", issue.What([]));
        Assert.True(issue.Part().CanHaveIssues());
        Assert.Equal(Enum.GetValues<IssueCause>().Length, EachCause.Count());
    }

    [Theory]
    [InlineData(0, 0, 1, "Once, today around 10 AM")]
    [InlineData(25, 25, 1, "Once, yesterday around 9 AM")]
    [InlineData(4, 2, 1, "Only today, 6 AM to 9 AM")]
    [InlineData(76, 73, 1, "Only 21 December, 6 AM to 10 AM")]
    [InlineData(30, 14, 2, "Only 23 December, 4 AM, to 23 December, 9 PM")]
    [InlineData(36, 20, 2, "Only 22 December, 10 PM, to 23 December, 3 PM")]
    [InlineData(200, 72, 8, "On 8 of 14 days, last on Monday")]
    [InlineData(330, 190, 4, "On 4 of 14 days, last on 16 Dec")]
    [Trait("Verifies", "ISSUES-002")]
    public void ALineSaysOnHowManyDaysItCameOrTheHoursOfItsOneDay(int firstHoursAgo, int lastHoursAgo, int days, string words)
    {
        var said = (Issue(IssueCause.BrokenScript) with { First = Now.AddHours(-firstHoursAgo), Last = Now.AddHours(-lastHoursAgo), DaysSeen = days }).Seen(Now);

        Assert.Equal(words.Replace("Only 23 December, 4 AM, to 23 December, 9 PM", "Only yesterday, 4 AM to 9 PM"), said);
    }

    [Theory]
    [InlineData("Chile", 1, ", all from Chile")]
    [InlineData("Philippines", .95, ", nearly all from the Philippines")]
    [InlineData("United Kingdom", .7, ", mostly from the United Kingdom")]
    [Trait("Verifies", "ISSUES-005")]
    public void ALineSaysWhereMostCameFrom(string country, double share, string words) => Assert.EndsWith(words, (Issue(IssueCause.MissingSteps) with { Origin = new IssueOrigin(country, share) }).Note(Now));

    [Fact]
    [Trait("Verifies", "ISSUES-005")]
    public void ARefusedCallSaysWhichToolOrWhichKindOfKeyAsked()
    {
        var tool = Tool("Slow Ledger");

        Assert.Contains("refused, asked by the tool Slow Ledger or with a player’s own token. Most", (Issue(IssueCause.RefusedCall) with { AskedBy = [$"tool {tool.Id}", "personal"] }).What([tool]));
        Assert.Contains("was refused. Most", Issue(IssueCause.RefusedCall).What([]));
        Assert.Contains("the tool 4 or by the tool 5 or 2 others. Most", (Issue(IssueCause.RefusedCall) with { AskedBy = [.. Enumerable.Range(1, 7).Select(i => $"tool {i}")] }).What([]));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    [Trait("Verifies", "ISSUES-003")]
    public void TheNewStandsFirstAndWhatComesNearlyEveryDayAndWhatCameOnceAreALineEach()
    {
        Logged(Error(ALeaver, "Left", EveryDay), Error(Discord, "Reconnect", EveryDay), Error("System.Exception", "The jacket of song 4711 is empty.", 6), Error(AScript, "Undefined", 0), Error("System.OutOfMemoryException", "Memory", 4, 8));
        GivenRun(Run("process-pass-tier-list", Now.AddDays(-1)));
        Runs.Add(new LastRunRecord(Run("process-pass-tier-list", Now.AddDays(-5), RunOutcome.Crashed, error: ATimeout), 0, null, false));

        var page = Home();

        Assert.Equal(
        [
            "A script didn’t load in somebody’s browser New Once, today around 10 AM", "The site ran out of memory On 2 of 14 days, last on Sunday", "Work crashed, and hasn’t since Once, on Saturday",
            "2 things that happen nearly every day Somebody left while a page was still working · Discord asked the bot to reconnect", "1 error that came once or twice The jacket of song 4711 is empty"
        ], Lines(page));
        Assert.Equal(["On 14 of the last 14 days", "On 14 of the last 14 days"], Line(page, "2 things").QuerySelectorAll("li [role=img]").Select(bars => bars.GetAttribute("aria-label")));
        Assert.Contains("Once, on Friday · ExampleSaga.Handle", Words(Line(page, "1 error")));
    }

    [Theory]
    [InlineData(1, "Everything is fine", "1 small thing is new or more than usual, below")]
    [InlineData(2, "Everything is fine", "2 small things are new or more than usual, below")]
    [Trait("Verifies", "ADMIN-001")]
    [Trait("Verifies", "ISSUES-003")]
    public void TheFirstLineSaysHowManyAreNewLeadsThereAndNothingTurnsYellowOrRed(int count, string heading, string words)
    {
        Logged([.. new[] { Error(AScript, "Undefined", 0), Error("System.OutOfMemoryException", "Memory", 1) }.Take(count), Error(ALeaver, "Left", EveryDay)]);

        var page = Home();

        Assert.Equal(heading, Words(page.Find("h1")));
        Assert.Equal(("/Admin#small", words), (page.Find(".ad-hero .note a").GetAttribute("href"), Words(page.Find(".ad-hero .note a"))));
        Assert.Equal("fine", page.Find(".ad-hero").GetAttribute("data-condition"));
        Assert.Empty(page.FindAll("#small [data-tone=danger], #small [data-tone=caution], #small [data-condition], .part[data-condition=broken], .part[data-condition=needs-a-look]"));
        Assert.Equal((Condition.Plain, true), (News.AtAGlance().Condition, News.AtAGlance().Parts.All(part => part.Condition == Condition.Plain)));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-003")]
    public void WithNothingNewTheFirstLineSaysNothingOfThem()
    {
        Logged(Error(ALeaver, "Left", EveryDay));

        Assert.Empty(Home().FindAll(".ad-hero .note a"));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public void AnOpenLineHoldsSixRawErrorsWhereEachCameFromAndHowManyMoreThereAre()
    {
        Logged([.. Enumerable.Range(0, 8).Select(i => Error(AScript, $"Undefined {(char)('a' + i)}\nat line 1", 5, 6)), Error("System.OutOfMemoryException", "Memory", 5, 6) with { Place = "Example.Jackets.Draw" }, Error("System.OutOfMemoryException", "Memory", 5)]);

        var page = Home();
        var (many, one) = (Line(page, "A script"), Line(page, "The site ran"));

        Assert.Equal(6, many.QuerySelectorAll("details.piu-fold").Length);
        Assert.Equal("Undefined a JSException · ExampleSaga.Handle", Words(many.QuerySelector("details.piu-fold > summary .words")!));
        Assert.Contains("And 2 more like these.", Words(many));
        Assert.Empty(one.QuerySelectorAll("details.piu-fold"));
        Assert.Equal("OutOfMemoryException\nat Jackets.Draw\nat ExampleSaga.Handle\n\nMemory", one.QuerySelector("pre")!.TextContent);
    }

    private static LoggedErrorRecord[] Different(int count, params int[] daysAgo) => [.. Enumerable.Range(0, count).Select(i => Error("System.Exception", $"The jacket of {(char)('a' + i / 26)}{(char)('a' + i % 26)} is empty", daysAgo))];

    [Theory]
    [InlineData("/Admin")]
    [InlineData("/Admin/Site")]
    [Trait("Verifies", "ISSUES-002")]
    public void FiftyErrorsNobodyKnowsAreDrawnWithHowManyMoreThereAreAndEveryKnownOne(string address)
    {
        Logged([.. Different(60, 0), Error(AScript, "Undefined", 6), Error(ALeaver, "Left", 7)]);
        Telemetry = Telemetry! with { Logged = Telemetry.Logged! with { Refused = [new RefusedRequestsRecord(IssueCause.RefusedCall, "POST Example/Record", [new HourCountRecord(Now.AddDays(-8), 1)], new Dictionary<string, int>(), [])] } };

        var page = address == "/Admin" ? Home() : OpenPart("Site");

        Assert.Equal(address == "/Admin" ? 53 : 52, Lines(page).Length);
        Assert.Equal("And 10 more.", Words(page.Find("#small > .part > .piu-daylines > .ad-quiet")));
        Assert.Single(Lines(page), line => line.StartsWith("A script didn’t load", StringComparison.Ordinal));
        Assert.Single(Lines(page), line => line.StartsWith("Somebody left", StringComparison.Ordinal));
        Assert.DoesNotContain("the most frequent ones", Words(Section(page)!));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public void AnAddressOfOneThatIsNotDrawnDrawsIt()
    {
        Logged(Different(60, 5));
        var all = IssueRules.Gather(Now, Telemetry!.Logged, [], [], []).Shown;

        Assert.Equal(50, Home().FindAll("#small .piu-daylines .piu-daylines > .piu-dayline").Count);
        Assert.Equal(all[^1].Title(), Words(Home(all[^1].Address()).Find("#small .piu-daylines .piu-daylines details[open] > summary .words > b")));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    [Trait("Verifies", "ISSUES-003")]
    public void WhereErrorsWereLeftOutNoNumberIsSaidToBeAllOfThem()
    {
        Logged([.. Different(3, 5), Error("System.Exception", "Another one", 0), .. Enumerable.Range(0, 8).Select(i => Error(AScript, $"Undefined {(char)('a' + i)}", 5))]);
        var hours = new[] { new HourCountRecord(Now.AddDays(-5), 1) };
        Telemetry = Telemetry! with { Logged = Telemetry.Logged! with { LeftOut = [new LeftOutRecord(null, hours), new LeftOutRecord(IssueCause.BrokenScript, hours)] } };

        var page = Home();

        Assert.Equal("At least 1 small thing is new or more than usual, below", Words(page.Find(".ad-hero .note a")));
        Assert.Contains(Lines(page), line => line.StartsWith("At least 3 errors that came once or twice", StringComparison.Ordinal));
        Assert.Contains("And more like these.", Words(Line(page, "A script")));
        Assert.Contains("only the most frequent ones are listed", Words(Section(page)!));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    public void CrashedWorkSaysWhatCrashedWhenAndWhy()
    {
        Runs.Add(new LastRunRecord(Run("process-pass-tier-list", Now.AddDays(-5), RunOutcome.Crashed, error: ATimeout), 0, null, false));
        Runs.Add(new LastRunRecord(Run("ScoreTracker.Example.CommunityFeed", Now.AddDays(-2), RunOutcome.Crashed, RunKind.OnItsOwn, "Something else"), 1, null, false));

        var crashes = Line(Home(), "Work crashed").QuerySelectorAll("details.piu-fold");

        Assert.Equal(["CommunityFeed, Tuesday, 10:00 AM Something else", "Pass tier lists, Saturday, 10:00 AM The database took longer than 30 s"], crashes.Select(crash => Words(crash.QuerySelector(".words")!)));
        Assert.Contains(ATimeout, crashes[1].QuerySelector("pre")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public async Task IKnowPutsOneAwayOnEveryDeviceAndShowAgainBringsItBack()
    {
        Logged(Error(Discord, "Reconnect", 4, 6), Error(ALeaver, "Left", EveryDay));
        var page = Home();

        await Button(Line(page, "Discord"), "I know").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new PutAwayCommand("issue:DiscordReconnect", 0), It.IsAny<CancellationToken>()), Times.Once);
        Assert.DoesNotContain("Discord asked", Words(Section(page)!));
        var onAPhone = Home();
        Assert.Contains("1 put away. It comes back when there’s more of it.", Words(Section(onAPhone)!));
        Assert.DoesNotContain("Discord asked", Words(Section(onAPhone)!));
        Assert.Equal(["1 put away. It comes back when there’s more of it. Show again"], Section(OpenPart("Discord"))!.QuerySelectorAll(".ad-known").Select(Words));

        await Button(Section(onAPhone)!, "Show again").ClickAsync(new MouseEventArgs());
        Assert.Empty(PutAway);
        Assert.Contains("Discord asked", Words(Section(onAPhone)!));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public void OneThatIsMoreThanUsualTodayIsTakenOut()
    {
        Logged(Error(Discord, "Reconnect", [1, 2, 3, 4, 5, .. Enumerable.Repeat(0, 9)]));
        PutAway.Add(new PutAwayRecord("issue:DiscordReconnect", Now.AddDays(-1), 0));

        Assert.Contains("Discord asked the bot to reconnect More than usual", Words(Section(Home())!));
        Assert.Empty(PutAway);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-003")]
    [Trait("Verifies", "ISSUES-004")]
    public async Task AFloodThatIsPutAwayIsGoneUntilItIsThreeTimesAsLarge()
    {
        void Came(int today) => Logged(Error("System.Exception", "The jacket of song 4711 is empty", [10, .. Enumerable.Repeat(0, today)]));
        Came(20);
        var page = Home();
        Assert.Equal("1 small thing is new or more than usual, below", Words(page.Find(".ad-hero .note a")));

        await Button(Line(page, "The jacket"), "I know").ClickAsync(new MouseEventArgs());
        Came(59);
        Assert.Empty(Lines(Home()));

        Came(60);
        Assert.StartsWith("The jacket of song 4711 is empty More than usual", Assert.Single(Lines(Home())));
        Assert.Empty(PutAway);
    }

    [Theory]
    [InlineData("Discord", "Discord asked the bot to reconnect Once, on Sunday")]
    [InlineData("Site", "Somebody left while a page was still working On 14 of 14 days, last today around 10 AM")]
    [InlineData("Imports", null)]
    [InlineData("Ratings", null)]
    [Trait("Verifies", "ISSUES-001")]
    [Trait("Verifies", "ADMIN-007")]
    public void APartShowsItsOwnUnfoldedAndNoSectionWithoutOne(string part, string? line)
    {
        Logged(Error(Discord, "Reconnect", 4), Error(ALeaver, "Left", EveryDay));

        var page = OpenPart(part);

        Assert.Equal(line == null ? [] : [line], Lines(page));
        Assert.Equal(line == null, Section(page) == null);
    }

    [Theory]
    [InlineData(true, "Crashed work is written down here, so that much is known:")]
    [InlineData(false, "Crashed work is written down here, and there was none.")]
    [Trait("Verifies", "ISSUES-001")]
    public void WithoutAzureWhatTheSiteWroteDownItselfIsStillThere(bool hasCrashed, string words)
    {
        Telemetry = null;
        if (hasCrashed) Runs.Add(new LastRunRecord(Run("process-pass-tier-list", Now.AddDays(-5), RunOutcome.Crashed, error: ATimeout), 0, null, false));

        var page = Home();

        Assert.Equal($"The list of errors comes from Azure, which isn’t answering. {words}", Words(Section(page)!.QuerySelector(".ad-quiet")!));
        Assert.Equal(hasCrashed ? 1 : 0, Lines(page).Length);
        Assert.Contains(words, Words(Section(OpenPart("Site"))!));
        Assert.Equal("The list of errors comes from Azure, which isn’t answering.", Words(Section(OpenPart("Discord"))!.QuerySelector(".ad-quiet")!));
        Assert.Null(Section(OpenPart("Ratings")));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    [Trait("Verifies", "ISSUES-004")]
    public async Task AnAnswerThatGrewOldIsNotReadAnyMoreAndTakesNothingOut()
    {
        Logged(Error(ALeaver, "Left", EveryDay));
        PutAway.Add(new PutAwayRecord("issue:DiscordReconnect", Now.AddDays(-1), 0));
        Azure = () => Task.FromResult(Telemetry);
        Clock = Now.AddHours(3);

        var page = Home();
        await HearAsync(Run("process-pass-tier-list", Clock, RunOutcome.Crashed, error: ATimeout));

        Assert.Empty(Lines(page));
        Assert.Contains("which isn’t answering", Words(Section(page)!));
        Assert.Single(PutAway);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    [Trait("Verifies", "ISSUES-004")]
    [Trait("Verifies", "HEALTH-002")]
    public void WithoutWhatWasLoggedTheHealthIsKnownAndOfTheSmallThingsOnlyTheCrashes()
    {
        Telemetry = Measured() with { Logged = null };
        GivenRun(Run("process-pass-tier-list", Now.AddDays(-1)));
        Runs.Add(new LastRunRecord(Run("process-pass-tier-list", Now.AddDays(-20), RunOutcome.Crashed, error: ATimeout), 0, null, false));
        PutAway.Add(new PutAwayRecord("issue:DiscordReconnect", Now.AddDays(-20), 0));

        var page = Home();

        Assert.Equal("Everything is fine", Words(page.Find("h1")));
        Assert.Empty(page.FindAll(".ad-hero .note a"));
        Assert.Equal("The list of errors comes from Azure, which isn’t answering. Crashed work is written down here, and there was none.", Words(Section(page)!.QuerySelector(".ad-quiet")!));
        Assert.Equal("The list of errors comes from Azure, which isn’t answering.", Words(Section(OpenPart("Charts"))!.QuerySelector(".ad-quiet")!));
        Assert.Single(PutAway);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    public void WhileAzureIsAskedNothingIsSaidOfThem()
    {
        Azure = () => new TaskCompletionSource<TelemetryRecord?>().Task;

        Assert.Empty(Lines(Home()));
        Assert.DoesNotContain("Nothing in two weeks", Words(Section(Home())!));
    }

    [Theory]
    [InlineData("nobody saw it", "Somebody left while a page was still working", "/Admin?issue=SomebodyLeft", "On 14 of 14 days, last today around 10 AM", "The site")]
    [InlineData("gatewayreconnect", "Discord asked the bot to reconnect", "/Admin?issue=DiscordReconnect", "Once, on Sunday", "Discord")]
    [Trait("Verifies", "ADMIN-020")]
    public async Task OneIsFoundByWhatItMeansOrByItsRawErrorAndOpensWhereItStands(string typed, string title, string href, string note, string part)
    {
        Logged(Error(Discord, "Reconnect", 4), Error(ALeaver, "Left", EveryDay));
        var page = Home();

        await page.Find("input").ChangeAsync(new ChangeEventArgs { Value = typed });

        var found = Assert.Single(page.FindAll(".ad-found .piu-listrow"));
        Assert.Equal($"{title} {note} {part}", Words(found));
        Assert.Equal(href, found.QuerySelector("a")!.GetAttribute("href"));
        Assert.Null(Section(page));

        var there = Home(href);
        Assert.All(there.FindAll("#small details[open] > summary b").Select(Words), open => Assert.True(open == title || open == "1 thing that happens nearly every day", open));
        Assert.True(Line(there, title).QuerySelector("details")!.HasAttribute("open"));
    }
}
