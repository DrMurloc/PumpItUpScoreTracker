using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Operations.Contracts;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class IssueRulesTests
{
    private const string AnUnknown = "The jacket of song 4711 is empty";
    private const string NoWayBack = "Value cannot be null. (Parameter 'localUrl')";

    private static readonly DateTimeOffset Now = new(2027, 1, 20, 15, 20, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ThisHour = new(2027, 1, 20, 15, 0, 0, TimeSpan.Zero);

    private static LoggedRecord Logged(IEnumerable<LoggedErrorRecord>? errors = null, IEnumerable<RefusedRequestsRecord>? refused = null, Func<DateTimeOffset, int>? asked = null) =>
        new(Enumerable.Range(0, 24 * 14).Select(ago => ThisHour.AddHours(-ago)).ToDictionary(hour => hour, hour => asked?.Invoke(hour) ?? 100), (errors ?? []).ToArray(), (refused ?? []).ToArray());

    private static HourCountRecord Hour(int hoursAgo, int count = 1) => new(ThisHour.AddHours(-hoursAgo), count);

    private static HourCountRecord Day(int daysAgo, int count = 1) => Hour(24 * daysAgo, count);

    private static HourCountRecord[] Days(params int[] daysAgo) => daysAgo.Select(ago => Day(ago)).ToArray();

    private static LoggedErrorRecord Error(string kind, string text, params HourCountRecord[] hours) => new(kind, "ScoreTracker.Example.ExampleSaga+<Handle>d__1.MoveNext", text, hours.Length == 0 ? [Hour(1)] : hours);

    private static LoggedErrorRecord AScript(params HourCountRecord[] hours) => Error("Microsoft.JSInterop.JSException", "Importing a module script failed.", hours);

    private static TransientIssuesRecord Gather(LoggedRecord? logged, IReadOnlyCollection<LastRunRecord>? runs = null, Trouble? trouble = null, params PutAwayRecord[] putAway) =>
        IssueRules.Gather(Now, logged, runs ?? [], trouble == null ? [] : [trouble], putAway);

    private static TransientIssue Only(params LoggedErrorRecord[] errors) => Assert.Single(Gather(Logged(errors)).Shown);

    private static LastRunRecord Crash(string name, int daysAgo, int inARow = 0, RunKind kind = RunKind.Job) => new(new RunRecord(Guid.NewGuid(), name, kind, Now.AddDays(-daysAgo), Now.AddDays(-daysAgo), RunOutcome.Crashed, 1, TimeSpan.Zero, [], 0, 0), inARow, null, false);

    [Theory]
    [Trait("Verifies", "ISSUES-002")]
    [InlineData(IssueCause.SomebodyLeft, "Microsoft.JSInterop.JSDisconnectedException", "JavaScript interop calls cannot be issued at this time.")]
    [InlineData(IssueCause.SomebodyLeft, "System.Threading.Tasks.TaskCanceledException", "A task was canceled.")]
    [InlineData(IssueCause.SomebodyLeft, "System.ObjectDisposedException", "Cannot access a disposed object.")]
    [InlineData(IssueCause.OutOfMemory, "System.OutOfMemoryException", "Exception of type 'System.OutOfMemoryException' was thrown.")]
    [InlineData(IssueCause.SlowDatabase, "System.ComponentModel.Win32Exception", "Execution Timeout Expired.  The timeout period elapsed prior to completion of the operation.")]
    [InlineData(IssueCause.SlowDatabase, "Microsoft.Data.SqlClient.SqlException", "A transport-level error has occurred when receiving results from the server.")]
    [InlineData(IssueCause.SilentPiuGame, "System.Net.Sockets.SocketException", "The SSL connection could not be established, see inner exception.")]
    [InlineData(IssueCause.SilentPiuGame, "System.TimeoutException", "The operation was canceled.", "ScoreTracker.OfficialMirror.Infrastructure.Apis.PiuGameApi+<WithRetries>d__21`1.MoveNext")]
    [InlineData(IssueCause.BareMixLink, "System.ArgumentNullException", NoWayBack)]
    [InlineData(IssueCause.LatePress, "System.InvalidOperationException", "Error: No element is currently associated with component 12")]
    [InlineData(IssueCause.LatePress, "Microsoft.JSInterop.JSException", "Unable to focus an invalid element.")]
    [InlineData(IssueCause.BrokenScript, "Microsoft.JSInterop.JSException", "Cannot set properties of null (setting 'innerHTML')")]
    [InlineData(IssueCause.NobodySignedIn, "ScoreTracker.Domain.Exceptions.UserNotLoggedInException", "User is not logged in.")]
    [InlineData(IssueCause.DiscordReconnect, "Discord.WebSocket.GatewayReconnectException", "Server requested a reconnect")]
    [InlineData(IssueCause.DiscordReconnect, "System.Net.WebSockets.WebSocketException", "WebSocket connection was closed")]
    [InlineData(IssueCause.DiscordRefusal, "Discord.Net.HttpException", "The server responded with error 50013: Missing Permissions")]
    [InlineData(null, "Discord.Net.HttpException", "The server responded with error 10062: Unknown interaction")]
    [InlineData(null, "System.InvalidOperationException", AnUnknown)]
    [InlineData(null, "System.InvalidOperationException", "The song Execution Timeout Expired has no jacket")]
    [InlineData(null, "System.FormatException", "The songs PiuGameApi, SqlException and OutOfMemoryException have no jacket")]
    [InlineData(null, "System.ArgumentException", "The song localUrl has no jacket")]
    [InlineData(IssueCause.BrokenScript, "Microsoft.JSInterop.JSException", "Execution Timeout Expired")]
    public void AnErrorGoesToTheFirstCauseThatFitsItAndElseStandsByItself(IssueCause? cause, string kind, string text, string place = "ScoreTracker.Example.ExampleSaga+<Handle>d__1.MoveNext")
    {
        var issue = Only(Error(kind, text) with { Place = place });

        Assert.Equal(cause, issue.Cause);
        Assert.Equal((kind.Split('.')[^1], text), (issue.Errors.Single().Kind, issue.Errors.Single().Text));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public void AnErrorNobodyKnowsStandsByTheFirstOnesWordsWithThoseThatDifferInNumbersAndIds()
    {
        var issues = Gather(Logged(
        [
            Error("System.InvalidOperationException", "The jacket of song 4712 is empty", Hour(1)),
            Error("System.InvalidOperationException", AnUnknown, Hour(5)) with { Place = "Example.Jackets.Draw" },
            Error("System.InvalidOperationException", "The jacket of song 4711 is torn", Hour(9)),
            Error("System.Exception", $"{Guid.NewGuid()} has no jacket\nat Example()", Hour(2)),
            Error("System.Exception", $"{Guid.NewGuid()} has no jacket\nat Another()", Hour(3))
        ])).Shown;

        Assert.Equal(3, issues.Count);
        var empty = issues.Single(issue => issue.Errors[0].Text == AnUnknown);
        Assert.Equal((ThisHour.AddHours(-5), ThisHour.AddHours(-1)), (empty.First, empty.Last));
        Assert.Equal(["ExampleSaga.Handle", "Jackets.Draw"], Assert.Single(empty.Errors).Places.Order());
        Assert.All(issues, issue => Assert.DoesNotContain("jacket", issue.Key));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    public void ACauseHoldsItsErrorsTheMostFrequentFirstAndOnlyThoseOfTheLastTwoWeeks()
    {
        var issue = Only(AScript(Day(2, 3)), Error("Microsoft.JSInterop.JSException", "Could not find 'a' ('b' was undefined).", Day(1, 9)), Error("Microsoft.JSInterop.JSException", "An old one", Day(20, 50)));

        Assert.Equal(["Could not find 'a' ('b' was undefined).", "Importing a module script failed."], issue.Errors.Select(error => error.Text));
        Assert.Equal((2, 0), (issue.DaysSeen, issue.Days.Take(11).Count(day => day > 0)));
    }

    [Theory]
    [Trait("Verifies", "ISSUES-003")]
    [InlineData(71, IssueState.New)]
    [InlineData(72, IssueState.NowAndThen)]
    public void WhatCameForTheFirstTimeInTheLastThreeDaysIsNew(int hoursAgo, IssueState state)
    {
        Assert.Equal(state, Only(AScript(Hour(hoursAgo), Hour(1))).State);
        Assert.Equal(IssueState.NowAndThen, Only(AScript(Day(29), Hour(hoursAgo), Hour(1))).State);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-003")]
    [InlineData(4, 2, 8, IssueState.MoreThanUsual)]
    [InlineData(4, 2, 7, IssueState.NowAndThen)]
    [InlineData(4, 3, 8, IssueState.NowAndThen)]
    [InlineData(4, 3, 9, IssueState.MoreThanUsual)]
    [InlineData(3, 2, 8, IssueState.NowAndThen)]
    public void MoreThanUsualIsEightTodayAndThreeTimesItsMiddleDayOverFourEarlierOnes(int earlierDays, int aDay, int today, IssueState state)
    {
        var earlier = Enumerable.Range(1, earlierDays).Select(ago => Hour(24 * ago - 8, aDay)).Append(Day(25));

        Assert.Equal(state, Gather(Logged([AScript([.. earlier, Hour(0, today)])], asked: hour => hour.Date == ThisHour.Date ? 150 : 100)).Shown.Single().State);
    }

    private static string Different(int at) => $"The jacket of {(char)('a' + at / 26)}{(char)('a' + at % 26)} is empty";

    [Fact]
    [Trait("Verifies", "ISSUES-002")]
    [Trait("Verifies", "ISSUES-003")]
    public void WhatWasLeftOutOfACauseStillCountsAndItsLineSaysThereIsMore()
    {
        var logged = Logged([AScript(Hour(0))]) with { LeftOut = [new LeftOutRecord(IssueCause.BrokenScript, [.. Enumerable.Range(1, 6).Select(ago => Day(ago, 2)), Hour(0, 20)])] };

        var issues = Gather(logged);

        var issue = Assert.Single(issues.Shown);
        Assert.Equal((IssueState.MoreThanUsual, 7, true), (issue.State, issue.DaysSeen, issue.HasMoreErrors));
        Assert.Single(issue.Errors);
        Assert.False(issues.HasMore);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-002")]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(1, true)]
    [InlineData(20, false)]
    public void WhenErrorsNobodyKnowsWereLeftOutOnePutAwayThatIsNotAmongTheRestStaysPutAway(int leftOutDaysAgo, bool hasMore)
    {
        var (here, gone) = (Gather(Logged([Error("System.Exception", Different(1))])).Shown.Single().Key, Gather(Logged([Error("System.Exception", Different(2))])).Shown.Single().Key);
        var logged = Logged([Error("System.Exception", Different(1))]) with { LeftOut = [new LeftOutRecord(null, [Day(leftOutDaysAgo)])] };

        var issues = Gather(logged, null, null, new PutAwayRecord(here, Now.AddDays(-1), 0), new PutAwayRecord(gone, Now.AddDays(-1), 0), Away(1));

        Assert.Equal(hasMore, issues.HasMore);
        Assert.Empty(issues.Shown);
        Assert.Equal(hasMore ? [here, gone] : [here], issues.PutAway.Select(issue => issue.Key));
        Assert.Equal(hasMore ? ["issue:BrokenScript"] : new[] { gone, "issue:BrokenScript" }.Order(), issues.NoLongerPutAway.Order());
    }

    [Fact]
    [Trait("Verifies", "ISSUES-003")]
    public void HowMuchCameIsAShareOfWhatWasAskedThatDay()
    {
        var errors = new[] { AScript([.. Enumerable.Range(1, 6).Select(ago => Day(ago, 4)), Hour(0, 40)]) };

        Assert.Equal(IssueState.MoreThanUsual, Gather(Logged(errors)).Shown.Single().State);
        Assert.Equal(IssueState.NowAndThen, Gather(Logged(errors, asked: hour => hour.Date == ThisHour.Date ? 1000 : 100)).Shown.Single().State);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-003")]
    public void ASteadyOneIsNotMoreThanUsualInTheFirstHoursOfADay()
    {
        var steady = Enumerable.Range(0, 24 * 14).Select(ago => new HourCountRecord(ThisHour.AddHours(-15 - ago), 10)).ToArray();

        Assert.Equal(IssueState.Everyday, IssueRules.Gather(ThisHour.AddHours(-13), Logged([AScript([.. steady, Hour(14, 10), Hour(13, 10)])]), [], [], []).Shown.Single().State);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-003")]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(16, IssueState.MoreThanUsual, false)]
    [InlineData(20, IssueState.MoreThanUsual, false)]
    [InlineData(21, IssueState.NowAndThen, false)]
    [InlineData(40, IssueState.NowAndThen, false)]
    public void ABusyDayStaysMoreThanUsualForHalfOfTheNextAndOnePutAwayOnItStaysAway(int hoursLater, IssueState state, bool isBack)
    {
        var logged = Logged([AScript([.. Enumerable.Range(1, 6).Select(ago => Day(ago, 2)), Hour(0, 20)])]);
        var away = Away(0, 10);

        var (left, later) = (IssueRules.Gather(Now.AddHours(hoursLater), logged, [], [], []), IssueRules.Gather(Now.AddHours(hoursLater), logged, [], [], [away]));

        Assert.Equal(state, left.Shown.Single().State);
        Assert.Equal(isBack, later.NoLongerPutAway.Count > 0);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-003")]
    [InlineData(10, true, IssueState.Everyday)]
    [InlineData(9, true, IssueState.NowAndThen)]
    [InlineData(10, false, IssueState.Everyday)]
    [InlineData(4, false, IssueState.NowAndThen)]
    [InlineData(3, false, IssueState.Rare)]
    [InlineData(3, true, IssueState.NowAndThen)]
    public void TenDaysOfFourteenIsEverydayAndAnUnknownOneOnThreeIsRare(int days, bool isKnown, IssueState state)
    {
        var hours = Days([.. Enumerable.Range(4, days)]);

        Assert.Equal(state, Only(isKnown ? AScript(hours) : Error("System.Exception", AnUnknown, hours)).State);
    }

    private static LoggedRecord AnUnknownOneWithAFlood(int today, int before = 9) => Logged([Error("System.Exception", AnUnknown, Day(before), Day(before + 1), Hour(0, today))]);

    [Theory]
    [Trait("Verifies", "ISSUES-003")]
    [InlineData(8, 0, 9, IssueState.MoreThanUsual)]
    [InlineData(7, 0, 9, IssueState.Rare)]
    [InlineData(500, 20, 9, IssueState.MoreThanUsual)]
    [InlineData(500, 21, 9, IssueState.Rare)]
    [InlineData(500, 0, 1, IssueState.New)]
    public void AnUnknownOneOnThreeDaysIsMoreThanUsualFromEightOnADayThatCounts(int today, int hoursLater, int before, IssueState state)
    {
        Assert.Equal(state, IssueRules.Gather(Now.AddHours(hoursLater), AnUnknownOneWithAFlood(today, before), [], [], []).Shown.Single().State);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(0, 8, false)]
    [InlineData(0, 20, false)]
    [InlineData(17, 20, false)]
    [InlineData(-1, 0, true)]
    public void AFloodOfAnUnknownOneThatWasPutAwayStaysAwayAsLongAsItsDayCounts(int putAwayAfterHours, int hoursLater, bool isBack)
    {
        Assert.Equal(isBack, IsBack(AnUnknownOneWithAFlood(500), Now.AddHours(putAwayAfterHours), Now.AddHours(hoursLater)));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-003")]
    public void TheyStandInTheOrderOfTheirNumbersAndThenTheLatestFirst()
    {
        var issues = Gather(Logged(
        [
            Error("System.Exception", AnUnknown, Days(5)),
            Error("System.ObjectDisposedException", "Everyday", Days([.. Enumerable.Range(1, 12)])),
            Error("Microsoft.Data.SqlClient.SqlException", "Now and then", Days(4, 6)),
            Error("System.OutOfMemoryException", "Now and then too", Days(3, 6)),
            Error("System.ArgumentNullException", NoWayBack, Day(8), Day(7), Day(6), Day(5), Hour(0, 20)),
            AScript(Hour(3)),
            Error("Discord.WebSocket.GatewayReconnectException", "More often", Days([.. Enumerable.Range(0, 14)]))
        ])).Shown;

        Assert.Equal([IssueCause.BrokenScript, IssueCause.BareMixLink, IssueCause.OutOfMemory, IssueCause.SlowDatabase, IssueCause.DiscordReconnect, IssueCause.SomebodyLeft, null], issues.Select(issue => issue.Cause));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    public void WhatIsTroubleRightNowIsNotAmongThem()
    {
        var logged = Logged([Error("System.OutOfMemoryException", "A"), Error("Microsoft.Data.SqlClient.SqlException", "B"), Error("System.TimeoutException", "C") with { Place = "ScoreTracker.OfficialMirror.Infrastructure.Apis.PiuGameApi+<WithRetries>d__21`1.MoveNext" }]);

        Assert.Equal(3, Gather(logged).Shown.Count);
        Assert.DoesNotContain(Gather(logged, trouble: new OutOfMemory(Now, null, 0)).Shown, issue => issue.Cause == IssueCause.OutOfMemory);
        Assert.DoesNotContain(Gather(logged, trouble: new SlowDatabase(true, null, 0, [])).Shown, issue => issue.Cause == IssueCause.SlowDatabase);
        Assert.DoesNotContain(Gather(logged, trouble: new SilentPiuGame(Now, 1, TimeSpan.Zero)).Shown, issue => issue.Cause == IssueCause.SilentPiuGame);
        Assert.Equal(3, Gather(logged, trouble: new SlowPages(TimeSpan.Zero)).Shown.Count);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-001")]
    public void CrashedWorkIsWhatHasFinishedSinceAndWhatIsARunOfItsOwn()
    {
        LastRunRecord[] runs =
        [
            Crash("mended", 6), Crash("mended", 5), Crash("broken again", 1, 2), Crash("broken again", 2, 2), Crash("broken again", 9, 2), Crash("CommunityFeed", 3, 1, RunKind.OnItsOwn), Crash("mended", 20),
            new(Crash("fine", 1).Run with { Outcome = RunOutcome.Finished }, 0, null, false)
        ];

        var issue = Assert.Single(Gather(null, runs).Shown);

        Assert.Equal((IssueCause.CrashedWork, 4, IssueState.NowAndThen), (issue.Cause, issue.DaysSeen, issue.State));
        Assert.Equal(["CommunityFeed", "mended", "mended", "broken again"], issue.Crashes.Select(run => run.Name));
        Assert.Empty(Gather(null, [Crash("broken", 1, 1)]).Shown);
        Assert.False(issue.HasMoreErrors);
        Assert.True(Assert.Single(Gather(null, [.. Enumerable.Repeat(Crash("mended", 5), 500)]).Shown).HasMoreErrors);
    }

    [Theory]
    [Trait("Verifies", "ISSUES-005")]
    [InlineData(70, 30, 1, "Chile", .7)]
    [InlineData(69, 31, 1, null, 0)]
    [InlineData(5, 0, 1, "Chile", 1)]
    [InlineData(0, 0, 0, null, 0)]
    public void ACountryIsNamedFromSevenInTen(int chile, int norway, int countries, string? named, double share)
    {
        var from = countries == 0 ? new Dictionary<string, int>() : new Dictionary<string, int> { ["Chile"] = chile, ["Norway"] = norway };

        var origin = Gather(Logged(refused: [new RefusedRequestsRecord(IssueCause.MissingSteps, null, [Hour(1)], from, [])])).Shown.Single().Origin;

        Assert.Equal((named, share), (origin?.Country, origin?.Share ?? 0));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-005")]
    public void OneThatIsRefusedEveryTimeIsNeverFoldedAwayAndTwoCallsAreTwoLines()
    {
        var hours = Days([.. Enumerable.Range(0, 14)]);

        var issues = Gather(Logged(refused: [new(IssueCause.RefusedCall, "POST Example/Record", hours, new Dictionary<string, int>(), ["personal"]), new(IssueCause.RefusedCall, "GET Example/All", hours, new Dictionary<string, int>(), []), new(IssueCause.WrongDoor, null, hours, new Dictionary<string, int>(), [])])).Shown;

        Assert.Equal([("POST Example/Record", IssueState.NowAndThen), ("GET Example/All", IssueState.NowAndThen), (null, IssueState.Everyday)], issues.Select(issue => (issue.Call, issue.State)));
        Assert.Equal(["personal"], issues[0].AskedBy);
        Assert.Equal(3, issues.Select(issue => issue.Key).Distinct().Count());
    }

    [Fact]
    [Trait("Verifies", "ISSUES-005")]
    public void TheMixLinksCountryComesFromItsRequestsAndTheyAreNoLineOfTheirOwn()
    {
        var issue = Assert.Single(Gather(Logged([Error("System.ArgumentNullException", NoWayBack)], [new RefusedRequestsRecord(IssueCause.BareMixLink, null, [Hour(1)], new Dictionary<string, int> { ["Iceland"] = 9 }, [])])).Shown);

        Assert.Equal((IssueCause.BareMixLink, "Iceland"), (issue.Cause, issue.Origin?.Country));
    }

    private static PutAwayRecord Away(int daysAgo, double times = 0) => new("issue:BrokenScript", Now.AddDays(-daysAgo), times);

    private static void AssertIsBack(bool isBack, LoggedRecord? logged, PutAwayRecord away)
    {
        var issues = Gather(logged, null, null, away, new PutAwayRecord("tool:1", Now, 1));
        Assert.Equal(isBack ? [away.Key] : [], issues.NoLongerPutAway);
        if (logged?.Errors.Count > 0) Assert.Equal((isBack ? 1 : 0, isBack ? 0 : 1), (issues.Shown.Count, issues.PutAway.Count));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public void OnePutAwayComesBackOnADayItIsMoreThanUsual()
    {
        HourCountRecord[] before = [.. Enumerable.Range(1, 6).Select(ago => Day(ago, 2))];
        var (calm, busy) = (Logged([AScript([.. before, Hour(0, 3)])]), Logged([AScript([.. before, Hour(0, 20)])]));

        AssertIsBack(false, calm, Away(1));
        AssertIsBack(true, busy, Away(1, 10));
        AssertIsBack(true, busy, Away(0, 1.5));
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(4.9, true)]
    [InlineData(5.1, false)]
    public void ARowThatSaysHowManyTimesItsUsualDayItWasStillMeansThat(double times, bool isBack)
    {
        AssertIsBack(isBack, Logged([AScript([.. Enumerable.Range(1, 6).Select(ago => Day(ago, 2)), Hour(0, 20)])]), Away(0, times));
    }

    private static bool IsBack(LoggedRecord logged, DateTimeOffset putAwayAt, DateTimeOffset later)
    {
        var line = IssueRules.Gather(putAwayAt, logged, [], [], []).Shown.Single();
        return IssueRules.Gather(later, logged, [], [], [new PutAwayRecord(line.Key, putAwayAt, line.Amount)]).NoLongerPutAway.Count > 0;
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(true, 39, 0, false)]
    [InlineData(true, 40, 0, true)]
    [InlineData(false, 39, 0, false)]
    [InlineData(false, 40, 0, true)]
    [InlineData(false, 39, 16, false)]
    [InlineData(false, 40, 16, true)]
    public void OnePutAwayForBeingMoreThanUsualIsBackOnceThatDayHasThreeTimesAsMany(bool isKnown, int more, int hoursLater, bool isBack)
    {
        HourCountRecord[] today = [Hour(6, 20), Hour(1, more)];
        var logged = Logged([isKnown ? AScript([.. Enumerable.Range(1, 6).Select(ago => Day(ago, 2)), .. today]) : Error("System.Exception", AnUnknown, [Day(9), .. today])]);

        Assert.Equal(isBack, IsBack(logged, Now.AddHours(-6), Now.AddHours(hoursLater)));
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(1489, false)]
    [InlineData(1490, true)]
    public void OnePutAwayAfterMidnightIsMeasuredAgainstTheBusierOfTheTwoDaysThatCount(int more, bool isBack)
    {
        var (beforeMidnight, afterIt, later) = (Hour(0, 500), Hour(-9, 10), Hour(-11, more));

        Assert.Equal(isBack, IsBack(Logged([Error("System.Exception", AnUnknown, Day(9), beforeMidnight, afterIt, later)]), Now.AddHours(9), Now.AddHours(11)));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public void ANewOneThatExplodedAfterItWasPutAwayIsBackTheNextDayToo()
    {
        Assert.True(IsBack(Logged([Error("System.Exception", AnUnknown, Hour(0, 10), Hour(-8, 300))]), Now, Now.AddHours(23)));
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(6, false)]
    [InlineData(997, false)]
    [InlineData(1497, true)]
    public void ANewOneIsMeasuredAgainstItsBusiestDayWhicheverThatWas(int more, bool isBack)
    {
        var (lastEvening, thisMorning, later) = (Hour(-5, 500), Hour(-15, 3), Hour(-24, more));

        Assert.Equal(isBack, IsBack(Logged([Error("System.Exception", AnUnknown, lastEvening, thisMorning, later)]), Now.AddHours(22), Now.AddHours(25)));
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(2, 7, false)]
    [InlineData(2, 8, true)]
    [InlineData(10, 29, false)]
    [InlineData(10, 30, true)]
    public void ANewOneWithAKnownCauseIsBackAtThreeTimesAndAtLeastEight(int then, int inAll, bool isBack)
    {
        Assert.Equal(isBack, IsBack(Logged([AScript(Hour(6, then), Hour(1, inAll - then))]), Now.AddHours(-6), Now));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public void ANewOneWhoseRowDoesNotSayHowOftenItCameStaysAway() => AssertIsBack(false, Logged([AScript(Hour(0, 500))]), Away(0));

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public void OnePutAwayWhileItWasNewStaysAwayWhenItStopsBeingNewThatDay()
    {
        Assert.False(IsBack(Logged([Error("System.Exception", AnUnknown, Hour(71), Hour(0, 500))]), Now, Now.AddHours(1)));
    }

    [Theory]
    [Trait("Verifies", "ISSUES-004")]
    [InlineData(15, 0, true)]
    [InlineData(14, 0, false)]
    [InlineData(26, 13, false)]
    [InlineData(26, 11, true)]
    [InlineData(40, 16, true)]
    public void OnePutAwayComesBackAfterFourteenDaysWithoutIt(int putAwayDaysAgo, int cameDaysAgo, bool isBack)
    {
        AssertIsBack(isBack, Logged([AScript([.. cameDaysAgo == 0 ? Array.Empty<HourCountRecord>() : [Day(cameDaysAgo)], new HourCountRecord(ThisHour, 1), Day(29)])]), Away(putAwayDaysAgo));
    }

    [Fact]
    [Trait("Verifies", "ISSUES-004")]
    public void OneThatIsGoneIsPutAwayNoLongerButNotWhileAzureIsSilent()
    {
        AssertIsBack(true, Logged(), Away(1));
        AssertIsBack(false, null, Away(1));
    }
}
