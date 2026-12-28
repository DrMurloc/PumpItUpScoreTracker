using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;
using Xunit;
using static ScoreTracker.Tests.Components.ToolPages.MadeUpTool;

namespace ScoreTracker.Tests.Components.ToolPages;

public sealed class ToolStandingTests : ComponentTestBase
{
    private static readonly TimeSpan AMinute = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan AnHour = TimeSpan.FromHours(1);
    private static readonly TimeSpan ADay = TimeSpan.FromDays(1);

    private ToolStanding Mine(MadeUpTool tool) => new(tool.Page(), true, Now, Services.GetRequiredService<IStringLocalizer>());

    private ToolStanding Theirs(MadeUpTool tool) => new(tool.Page(), false, Now, Services.GetRequiredService<IStringLocalizer>());

    private static string Look(ToolLine line) => line.Tone == Tone.Plain ? line.Kind.ToString() : $"{line.Kind} {line.Tone}";

    private static void Says(ToolLine line, string look, string? state, string note)
    {
        Assert.Equal(look, Look(line));
        Assert.Equal(state, line.State?.Words);
        Assert.Equal(note, line.Note.Words);
    }

    private static ToolLine Named(IEnumerable<ToolLine> lines, string id) => lines.Single(line => line.Id == id);

    private ToolLine Directory(MadeUpTool tool) => Named(Mine(tool).In, "directory");

    private ToolLine Everybody(MadeUpTool tool) => Named(Mine(tool).In, "all");

    private ToolLine Links(MadeUpTool tool) => Named(Mine(tool).In, "links");

    private ToolLine Key(MadeUpTool tool) => Mine(tool).Out[0];

    private ToolLine Deliveries(MadeUpTool tool) => Named(Mine(tool).Out, "hooks");

    private static int[] Tall(ToolLine line) => line.Bars.Select(bar => bar.Worked + bar.Failed).ToArray();

    private static int[] FourteenDays(params (int DaysAgo, int Count)[] days) =>
        Enumerable.Range(0, 14).Select(at => days.Where(day => day.DaysAgo == 13 - at).Sum(day => day.Count)).ToArray();

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    [Trait("Verifies", "INSIGHT-011")]
    public void AListedToolsDirectoryLineSaysSinceWhenAndEveryClickThereWas()
    {
        var line = Directory(new MadeUpTool().Listed(clicks: 1214).Ran(ToolActivityKind.DirectoryClicked, AnHour, 3).Ran(ToolActivityKind.DirectoryClicked, ADay, 2));

        Says(line, "Picked", "Listed", "Since {0} · 1,214 clicks in all");
        Assert.Equal((new DateTimeOffset(2026, 9, 3, 12, 0, 0, TimeSpan.Zero), TimeStyle.Date), (line.Note.At, line.Note.As));
        Assert.Equal(FourteenDays((0, 3), (1, 2)), Tall(line));
        Assert.Equal("Since {0} · 1 click in all", Directory(new MadeUpTool().Listed(clicks: 1)).Note.Words);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    [Trait("Verifies", "CONSOLE-016")]
    public void TheDirectoryLineSaysWhereTheListingStands()
    {
        var waits = new MadeUpTool().With(t => t with { Visibility = ToolVisibility.PendingApproval });
        Says(Directory(waits), "Waiting Caution", "Awaiting review", "Give them a nudge on Discord");
        Says(Theirs(waits).In[0], "Waiting Caution", "Awaiting review", "It’s in your queue");
        Says(Directory(new MadeUpTool().TurnedDown("The repository is empty.")), "Broken Danger", "Turned down", "The repository is empty.");
        Says(Directory(new MadeUpTool()), "CouldBe", "Not listed", "Ready: message DrMurloc");
        Says(Theirs(new MadeUpTool()).In[0], "CouldBe", "Not listed", "Ready to be listed");
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void ALineToTheDirectorySaysWhatAListingStillNeeds()
    {
        var bare = new MadeUpTool().WithoutDiscord().With(t => t with { Description = null, RepositoryUrl = null, Url = null });

        Assert.Equal("Needs a description, a source link and your Discord", Directory(bare).Note.Words);
        Assert.Equal("Needs a description, a source link and its maker’s Discord", Theirs(bare).In[0].Note.Words);
        Assert.Equal("Needs a source link", Directory(new MadeUpTool().With(t => t with { RepositoryUrl = null })).Note.Words);
        Assert.Equal("Needs a description and a link", Directory(new MadeUpTool().OnlyASite().With(t => t with { Url = null, Description = " " })).Note.Words);
    }

    [Theory]
    [Trait("Verifies", "LANG-010")]
    [InlineData("fr-FR", 0, "Since {0} · 0 click in all")]
    [InlineData("fr-FR", 1, "Since {0} · 1 click in all")]
    [InlineData("fr-FR", 2, "Since {0} · 2 clicks in all")]
    [InlineData("es-ES", 0, "Since {0} · 0 clicks in all")]
    [InlineData("en-US", 1, "Since {0} · 1 click in all")]
    public void InFrenchNoneIsCountedLikeOne(string language, int clicks, string says) => In(language, () =>
        Assert.Equal(says, Directory(new MadeUpTool().Listed(clicks: clicks)).Note.Words));

    [Fact]
    public void AListIsJoinedByTheCommaOfItsLanguage()
    {
        var japanese = new Mock<IStringLocalizer>();
        japanese.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        japanese.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] args) => new LocalizedString(key, string.Format(key == "{0}, {1}" ? "{0}、{1}" : key, args)));
        var tool = new MadeUpTool().With(t => t with { Description = null, RepositoryUrl = null }).WithoutDiscord().Sending(WebhookMode.ScorePush).TimedOut(AMinute).Answered(500, AnHour).Answered(404, ADay);

        var standing = new ToolStanding(tool.Page(), true, Now, japanese.Object);

        Assert.Contains("a description、a source link", Named(standing.In, "directory").Note.Words);
        Assert.Contains("timed out、answered 500", Named(standing.Out, "hooks").Note.Words);
        Assert.Contains("1 timed out、1 got a 500、1 got a 404", standing.Needs.Single(need => need.Since != null).Since!.Words);
    }

    private static void In(string language, Action look)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            look();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void SharingWithAllToolsIsOnOffOrNever()
    {
        Says(Everybody(new MadeUpTool()), "Picked", "On", "They come in by themselves");
        Says(Everybody(new MadeUpTool().With(t => t with { AcceptsAllToolsShare = false })), "CouldBe", "Off", "Only who connects directly");
        Says(Everybody(new MadeUpTool().Sending(WebhookMode.PiuGameSession)), "CouldBe", "Never", "Not for a PIUGame session tool");
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void InviteLinksAreDrawnOnceThereIsOne()
    {
        Says(Links(new MadeUpTool()), "CouldBe", "None yet", "For players asked one by one");
        Says(Links(new MadeUpTool().WithLinks(2)), "Picked", "2 open", "Whoever has one can connect");
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void AWayInThatNobodyCanTakeIsCutAndSaysWhatItWaitsFor()
    {
        var alone = new MadeUpTool().Listed().WithoutDiscord().WithLinks(1);
        Says(Directory(alone), "Broken", "Listed", "Waits for your Discord");
        Says(Everybody(alone), "Broken", "On", "Waits for your Discord");
        Says(Links(alone), "Broken", "1 open", "Waits for your Discord");
        Assert.All(Theirs(alone).In, line => Assert.Equal("Waits for its maker’s Discord", line.Note.Words));

        var banned = new MadeUpTool().Listed(clicks: 5).WhoseMakerIsBanned().WithLinks(1);
        Says(Everybody(banned), "Broken", "On", "Its maker is banned");
        Says(Links(banned), "Broken", "1 open", "Its maker is banned");
        Says(Directory(banned), "Picked", "Listed", "Since {0} · 5 clicks in all");
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    [Trait("Verifies", "INSIGHT-011")]
    public void AKeySaysWhenItAskedAndHowOften()
    {
        var asked = Now - AMinute;
        var line = Key(new MadeUpTool().WithKey(lastUsed: asked).Calls(40, AMinute).Calls(1200, 2 * ADay).Calls(7, AnHour, "staging"));

        Says(line, "Picked", "Asked {0}", "1,240 times in 14 days");
        Assert.Equal((asked, TimeStyle.Ago), (line.State!.At, line.State.As));
        Assert.Equal(FourteenDays((0, 40), (2, 1200)), Tall(line));
        Assert.Equal(("production", "9f3e"), (line.Name, line.Last4));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    public void EachKeyCountsItsOwnCalls()
    {
        var lines = Mine(new MadeUpTool().WithKey("production", Now).WithKey("staging", Now).Calls(40, ADay).Calls(2, ADay, "staging")).Out;

        Assert.Equal(new[] { "40 times in 14 days", "2 times in 14 days" }, lines.Take(2).Select(line => line.Note.Words));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    [Trait("Verifies", "INSIGHT-011")]
    public void AKeyThatDidNothingSaysSo()
    {
        Says(Key(new MadeUpTool().WithKey(lastUsed: Now.AddDays(-19)).Calls(5, 19 * ADay)), "Picked", "Asked {0}", "Nothing in 14 days");
        Says(Key(new MadeUpTool().WithKey()), "CouldBe", "Never used", "Waits for its first call");
        Says(Key(new MadeUpTool()), "CouldBe", "None yet", "Your tool needs one to ask");
        Assert.Equal("1 time in 14 days", Key(new MadeUpTool().WithKey(lastUsed: Now).Calls(1, AnHour)).Note.Words);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    public void AKeyDoesNotCountWhatAnOlderOneOfItsNameCarried()
    {
        var line = Key(new MadeUpTool().WithKey(made: Now - AnHour).Calls(900, ADay));

        Says(line, "CouldBe", "Never used", "Waits for its first call");
        Assert.Equal(FourteenDays(), Tall(line));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void AKeyIsRedWhenItHasExpiredAndYellowFourteenDaysBefore()
    {
        Says(Key(new MadeUpTool().WithKey(lastUsed: Now, expires: Now)), "Broken Danger", "Expired", "Whatever still uses it is turned away");
        Says(Key(new MadeUpTool().WithKey(lastUsed: Now, expires: Now.AddDays(9.5)).Calls(8, AnHour)), "Picked Caution", "Expires in 9 days", "8 times in 14 days");
        Assert.Equal("Expires in 1 day", Key(new MadeUpTool().WithKey(expires: Now.AddDays(1.2))).State!.Words);
        Assert.Equal("Picked Caution", Look(Key(new MadeUpTool().WithKey(lastUsed: Now, expires: Now.AddDays(14)))));
        Assert.Equal("Picked", Look(Key(new MadeUpTool().WithKey(lastUsed: Now, expires: Now.AddDays(14).AddMinutes(1)))));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void AKeyTurnedAwayForAskingTooFastIsYellowForADay()
    {
        MadeUpTool TurnedAway(TimeSpan ago, int times = 41) => new MadeUpTool().WithKey(lastUsed: Now).Calls(8, AnHour).Ran(ToolActivityKind.RateLimited, ago, times, "production");

        Says(Key(TurnedAway(23 * AnHour)), "Picked Caution", "Asked {0}", "Turned away 41 times in 24 hours");
        Says(Key(TurnedAway(AnHour, 1)), "Picked Caution", "Asked {0}", "Turned away 1 time in 24 hours");
        Says(Key(TurnedAway(ADay)), "Picked", "Asked {0}", "8 times in 14 days");
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-020")]
    public void ANewKeyWaitsUntilItIsSaved()
    {
        var page = new MadeUpTool().WithKey("nightly-sync", expires: Now.AddDays(182)).WithKey(lastUsed: Now).Page();

        var lines = new ToolStanding(page, true, Now, Services.GetRequiredService<IStringLocalizer>(), page.Keys[0].Id).Out;

        Says(lines[0], "Waiting Caution", "Not saved yet", "It’s shown until you say you have it");
        Says(lines[1], "Picked", "Asked {0}", "Nothing in 14 days");
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    [Trait("Verifies", "INSIGHT-011")]
    public void DeliveriesSayWhenTheNewestWasSentAndWhatBecameOfThem()
    {
        var line = Deliveries(new MadeUpTool().Sending(WebhookMode.ScorePush).Delivered(AnHour).Delivered(ADay).Answered(500, ADay + AnHour).TimedOut(ADay + 2 * AnHour));

        Says(line, "Picked", "Sent {0}", "2 delivered, 2 failed in 14 days");
        Assert.Equal(("Score Push", Now - AnHour), (line.Name, line.State!.At));
        Assert.Equal(FourteenDays((0, 1), (1, 3)), Tall(line));
        Assert.Equal((1, 2), (line.Bars[12].Worked, line.Bars[12].Failed));
        Assert.Equal("1 delivered in 14 days", Deliveries(new MadeUpTool().Sending(WebhookMode.PlayerPing).Delivered(AnHour)).Note.Words);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void DeliveriesAreRedWhileNothingGetsThrough()
    {
        var failing = new MadeUpTool().Sending(WebhookMode.ScorePush).TimedOut(AMinute).Answered(500, 2 * AMinute).Answered(500, 3 * AMinute).Delivered(AnHour);
        Says(Deliveries(failing), "Broken Danger", "Failing", "Your server timed out and answered 500");
        Says(Deliveries(failing.Delivered(TimeSpan.Zero)), "Picked", "Sent {0}", "2 delivered, 3 failed in 14 days");

        Says(Deliveries(new MadeUpTool().Sending(WebhookMode.ScorePush).Ran(ToolActivityKind.DeliveryUnreachable, AMinute)), "Broken Danger", "Failing", "Your server couldn’t be reached");
        Says(Deliveries(new MadeUpTool().Sending(WebhookMode.PiuGameSession).Ran(ToolActivityKind.DeliveryRejected, AMinute)), "Broken Danger", "Failing", "Your server didn’t take it");
        Says(Deliveries(new MadeUpTool().Sending(WebhookMode.PlayerPing, isVerified: false).Delivered(ADay)), "Broken Danger", "Not verified", "Nothing is sent until you verify it");
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void DeliveriesAreALineThatCouldBeDrawnUntilSomethingIsSent()
    {
        var nothing = Deliveries(new MadeUpTool().Delivered(ADay));
        Says(nothing, "CouldBe", "Nothing is sent", "PIU Scores can call it instead");
        Assert.Equal("Deliveries", nothing.Name);
        Says(Deliveries(new MadeUpTool().Sending(WebhookMode.PlayerPing)), "CouldBe", "Nothing sent yet", "Waits for the next import");
        Assert.Equal("Player ping", Deliveries(new MadeUpTool().Sending(WebhookMode.PlayerPing)).Name);
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-007")]
    [Trait("Verifies", "INSIGHT-011")]
    public void ADeliveryWithoutAnAnswerYetIsOnItsWayAndTurnsNothingRed()
    {
        var page = Mine(new MadeUpTool().Sending(WebhookMode.ScorePush).Waits(TimeSpan.Zero).Delivered(AnHour));

        Assert.Equal("On its way", page.Newest[0].Words);
        Assert.False(page.Newest[0].IsBad);
        Says(Named(page.Out, "hooks"), "Picked", "Sent {0}", "1 delivered in 14 days");
        Assert.Equal(Now, Named(page.Out, "hooks").State!.At);
        Assert.Empty(page.Needs);

        Assert.Equal("Broken Danger", Look(Deliveries(new MadeUpTool().Sending(WebhookMode.ScorePush).Waits(TimeSpan.Zero).Answered(500, AnHour))));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-011")]
    public void SessionsRunOnALineOfTheirOwnKind()
    {
        var line = Deliveries(new MadeUpTool().Sending(WebhookMode.PiuGameSession).Delivered(AnHour));

        Assert.Equal(("PIUGame session", "Careful"), (line.Name, Look(line)));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    public void AToolWhoseNewestLinesReachThreeWholeDaysCountsThreeDays()
    {
        var tool = new MadeUpTool().Sending(WebhookMode.ScorePush).WithKey(lastUsed: Now).Calls(30, AnHour).Calls(4, 2 * ADay).Calls(1000, 3 * ADay);
        for (var i = 0; i < 497; i++) tool.Delivered(TimeSpan.FromMinutes(9 * i));
        tool.Calls(5000, 10 * ADay);

        var page = Mine(tool);

        Assert.Equal(new[] { 3, 14 }, new[] { page.Ran.WholeDays.Count, page.Ran.Days.Count });
        Assert.Equal("34 times in 3 days", page.Out[0].Note.Words);
        Assert.Equal(FourteenDays((0, 30), (2, 4)), Tall(page.Out[0]));
        Assert.Equal(Enumerable.Repeat(true, 11).Concat(Enumerable.Repeat(false, 3)), page.Out[0].Bars.Select(bar => bar.Unknown));
        Assert.Equal($"{page.Out[1].Bars.Sum(bar => bar.Worked)} delivered in 3 days", page.Out[1].Note.Words);
        Assert.All(page.Out[1].Bars.Take(11), bar => Assert.Equal(0, bar.Worked));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    public void AToolWithAllItsLinesInOneDayCountsToday()
    {
        MadeUpTool Busy(int failed)
        {
            var tool = new MadeUpTool().Sending(WebhookMode.ScorePush).WithKey(lastUsed: Now).WithKey("spare", Now.AddDays(-2)).Calls(35, AMinute);
            for (var i = 1; i <= failed; i++) tool.Answered(500, AnHour + i * AMinute);
            for (var i = 0; i < 600; i++) tool.Delivered(TimeSpan.FromSeconds(30 * i));
            return tool;
        }

        var page = Mine(Busy(failed: 1));

        Assert.Equal(new[] { "35 times today", "Nothing today", "498 delivered, 1 failed today" }, page.Out.Select(line => line.Note.Words));
        Assert.Equal("499 delivered today", Deliveries(Busy(failed: 0)).Note.Words);
        Assert.Equal(new[] { false }, page.Out[0].Bars.Skip(13).Select(bar => bar.Unknown));
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-006")]
    public void ADayRunsFromMidnightToMidnightUtc()
    {
        var sinceMidnight = Now.TimeOfDay;

        var line = Key(new MadeUpTool().WithKey(lastUsed: Now).Calls(1, sinceMidnight).Calls(20, sinceMidnight + TimeSpan.FromTicks(1)).Calls(300, sinceMidnight + 13 * ADay).Calls(4000, sinceMidnight + 13 * ADay + TimeSpan.FromTicks(1)));

        Assert.Equal(FourteenDays((0, 1), (1, 20), (13, 300)), Tall(line));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void AListingOnlyToolHasTheDirectoryAndVisitAndItsSite()
    {
        var page = Mine(new MadeUpTool().OnlyASite().Listed(clicks: 88));

        Assert.Equal(new[] { "Directory", "Visit" }, page.In.Concat(page.Out).Select(line => line.Name));
        Says(page.Out[0], "Picked", null, "Players leave for your site");
        Assert.Equal(("Your site", "padfinder.example"), (page.WhoseTool, page.WhereItRuns));
        Says(Mine(new MadeUpTool().OnlyASite()).Out[0], "CouldBe", null, "Opens once it’s listed");

        var bare = Theirs(new MadeUpTool().OnlyASite().With(t => t with { Url = null }));
        Says(bare.Out[0], "CouldBe", "No link yet", "Opens once it’s listed");
        Assert.Equal(("NIGHTJAR’s site", "No link yet"), (bare.WhoseTool, bare.WhereItRuns));
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-023")]
    [InlineData(0, "only you", "nobody shares with it")]
    [InlineData(1, "shares with it, besides you", "shares with it")]
    [InlineData(2, "share with it, besides you", "share with it")]
    public void ThePlayersAreCountedWithoutTheMaker(int players, string mine, string theirs)
    {
        var tool = new MadeUpTool().With(t => t with { ConnectedPlayers = players });

        Assert.Equal((mine, theirs), (Mine(tool).WhoShares, Theirs(tool).WhoShares));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-011")]
    public void TheLastStopSaysWhoseToolItIsAndWhereItRuns()
    {
        Assert.Equal(("Your tool", "almanac.example"), (Mine(new MadeUpTool()).WhoseTool, Mine(new MadeUpTool()).WhereItRuns));
        Assert.Equal(("NIGHTJAR’s tool", "hooks.almanac.example"), (Theirs(new MadeUpTool().Sending(WebhookMode.ScorePush)).WhoseTool, Theirs(new MadeUpTool().Sending(WebhookMode.ScorePush)).WhereItRuns));
        Assert.Null(Mine(new MadeUpTool().With(t => t with { Url = null })).WhereItRuns);
    }

    private static string[] Rows(IEnumerable<ToolNeed> needs) => needs.Select(need => $"{need.Tone}: {need.Title} | {(need.Since == null ? "" : $"{need.Since.Words} ")}{need.Note} | {need.Way} | {need.Address?.ToString()[$"/Developers/{Id}".Length..]}").ToArray();

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void NothingNeedsTheMakerOfAToolThatWorks()
    {
        var works = new MadeUpTool().Listed().Sending(WebhookMode.ScorePush).WithKey(lastUsed: Now, expires: Now.AddYears(1)).Calls(4, AnHour).Delivered(AnHour).Answered(500, 3 * ADay);

        Assert.Empty(Mine(works).Needs);
        Assert.Empty(Mine(new MadeUpTool()).Needs);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void AToolInTroubleSaysEverythingThatNeedsItsMakerWithTheWayThere()
    {
        var tool = new MadeUpTool().TurnedDown().Sending(WebhookMode.ScorePush).WithKey(lastUsed: Now, expires: Now.AddDays(9.5)).Ran(ToolActivityKind.RateLimited, 2 * AnHour, 41, "production").Delivered(9.5 * AMinute);
        foreach (var at in new[] { 1, 4, 6, 9 }) tool.TimedOut(at * AMinute);
        foreach (var at in new[] { 2, 3, 5, 7, 8 }) tool.Answered(500, at * AMinute);
        tool.TimedOut(5 * ADay);

        var needs = Mine(tool).Needs;

        Assert.Equal(new[]
        {
            "Danger: 9 of the last 10 deliveries failed | Since {0}: 4 timed out, 5 got a 500. After five tries one isn’t sent again, but its scores are still in the API. | See them | /webhooks#failed",
            "Danger: The listing was turned down | The repository is empty. | Change it | #directory",
            "Caution: production expires in 9 days | No email goes out when one expires — this page is the whole warning. Create a replacement now and run both until you’ve swapped it over. | Create one | /api",
            "Caution: Turned away 41 times in 24 hours for asking too fast | A key can ask 600 times a minute. Wait for what Retry-After says, then ask again. | The key | /api"
        }, Rows(needs));
        Assert.Equal((Now - 9 * AMinute, TimeStyle.Date), (needs[0].Since!.At, needs[0].Since!.As));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void WhenEveryAnsweredDeliveryFailedItSaysHowMany()
    {
        MadeUpTool Session() => new MadeUpTool().Sending(WebhookMode.PiuGameSession);

        Assert.Equal("Danger: The last delivery failed | Since {0}: 1 didn’t arrive. A session is handed over once, never again. | See them | /webhooks#failed",
            Rows(Mine(Session().Waits(TimeSpan.Zero).Ran(ToolActivityKind.DeliveryRejected, AMinute)).Needs).Single());
        Assert.Equal("Danger: The last 2 deliveries failed | Since {0}: 2 couldn’t reach it. A session is handed over once, never again. | See them | /webhooks#failed",
            Rows(Mine(Session().Ran(ToolActivityKind.DeliveryUnreachable, AMinute).Ran(ToolActivityKind.DeliveryUnreachable, AnHour)).Needs).Single());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void AServerThatAnswersAgainStillSaysWhatWasLostInTwoDays()
    {
        MadeUpTool Again(params TimeSpan[] failed) => failed.Aggregate(new MadeUpTool().Sending(WebhookMode.ScorePush).Delivered(AMinute), (tool, ago) => tool.Answered(500, ago));

        Assert.Equal("Caution: 3 deliveries failed in the last 2 days | Your server answers again. After five tries one isn’t sent again, but its scores are still in the API. | See them | /webhooks#failed",
            Rows(Mine(Again(ADay, ADay, 47 * AnHour, 48 * AnHour)).Needs).Single());
        Assert.StartsWith("Caution: 1 delivery failed in the last 2 days", Rows(Mine(Again(ADay)).Needs).Single());
        Assert.Empty(Mine(Again(ADay).With(t => t with { WebhookMode = WebhookMode.None })).Needs);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void AServerThatIsNotVerifiedNeedsItsMaker()
    {
        Assert.Equal("Danger: Your server isn’t verified | Nothing is being sent to it until it is. | Verify it | /webhooks",
            Rows(Mine(new MadeUpTool().Sending(WebhookMode.ScorePush, isVerified: false)).Needs).Single());
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void AKeyThatEndsSaysWhatToDo()
    {
        Assert.Equal("Danger: production has expired | Whatever still uses it is turned away. | See it | /api", Rows(Mine(new MadeUpTool().WithKey(expires: Now.AddDays(-89))).Needs).Single());
        Assert.Equal("Caution: production expires in 1 day | You have another key already. Once nothing uses this one any more, revoke it. | See it | /api",
            Rows(Mine(new MadeUpTool().WithKey(expires: Now.AddDays(1.5)).WithKey("spare")).Needs).Single());
        Assert.Equal(new[] { "Create one", "Create one" }, Mine(new MadeUpTool().WithKey(expires: Now.AddDays(3)).WithKey("spare", expires: Now.AddDays(4))).Needs.Select(need => need.Way));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void AMakerWithoutDiscordHearsOfThatFirst()
    {
        var alone = new MadeUpTool().WithoutDiscord().TurnedDown();

        Assert.Equal("Caution: Only you can use this tool right now. | Link your Discord to let other players share their scores with this tool. It guarantees DrMurloc can contact you if anything goes wrong, for your players or for you. Everybody who shares with all tools comes in at once, unless you turn that line off first. Discord asks you to confirm, then brings you back here. | Link Discord | ",
            Rows(Mine(alone).Needs)[0]);
        Assert.Equal(new[] { "The listing was turned down" }, Theirs(alone).Needs.Select(need => need.Title));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-025")]
    public void EverybodyIsOnlyPromisedToAToolThatTakesThem()
    {
        bool Promises(MadeUpTool tool) => Mine(tool.WithoutDiscord()).Needs.Any(need => need.Note.Contains("Everybody who shares with all tools comes in at once"));

        Assert.Equal(new[] { true, false, false, false }, new[]
        {
            Promises(new MadeUpTool()), Promises(new MadeUpTool().With(t => t with { AcceptsAllToolsShare = false })), Promises(new MadeUpTool().OnlyASite()), Promises(new MadeUpTool().Sending(WebhookMode.PiuGameSession))
        });
    }

    [Fact]
    [Trait("Verifies", "INSIGHT-003")]
    [Trait("Verifies", "INSIGHT-007")]
    [Trait("Verifies", "INSIGHT-008")]
    public void WhatRanIsTheNewestTenLinesOfEveryKind()
    {
        var tool = new MadeUpTool().Calls(1240, AMinute).Calls(1, 2 * AMinute).Ran(ToolActivityKind.RateLimited, 3 * AMinute, 41, "production").Ran(ToolActivityKind.KeyExpired, 4 * AMinute, 1, "old laptop")
            .Ran(ToolActivityKind.DirectoryClicked, 5 * AMinute, 3).Ran(ToolActivityKind.DirectoryClicked, 6 * AMinute).Delivered(7 * AMinute).TimedOut(8 * AMinute).Answered(500, 9 * AMinute)
            .Ran(ToolActivityKind.DeliveryUnreachable, 10 * AMinute).Calls(77, 11 * AMinute);

        Assert.Equal(new[]
        {
            "Key production: 1,240 API calls", "Key production: 1 API call", "Key production: turned away 41 times !", "Key old laptop has expired: turned away 1 time !", "CommunityTools 3 clicks in the directory",
            "CommunityTools 1 click in the directory", "Sent Delivered 200", "Sent Delivery timed out !", "Sent Delivery rejected 500 !", "Sent Couldn’t reach your server !"
        }, Mine(tool).Newest.Select(line => $"{line.Icon} {line.Words}{(line.StatusCode is { } code ? $" {code}" : "")}{(line.IsBad ? " !" : "")}"));
        Assert.Equal(new[] { "production: turned away 1 time", "production has expired: turned away 2 times" },
            Mine(new MadeUpTool().Ran(ToolActivityKind.RateLimited, AMinute, 1, "production").Ran(ToolActivityKind.KeyExpired, AnHour, 2, "production")).Newest.Select(line => line.Words));
        Assert.Empty(Mine(new MadeUpTool()).Newest);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-004")]
    public void OfSeveralLinesTheOneThatNeedsTheMakerMostStandsForAll()
    {
        ToolLine Line(LineKind kind, Tone tone = Tone.Plain) => new("", new ToolAddress(Id), "", kind, null, new Said("")) { Tone = tone };
        var fromBadToFine = new[]
        {
            Line(LineKind.Broken, Tone.Danger), Line(LineKind.Picked, Tone.Caution), Line(LineKind.Broken), Line(LineKind.Waiting, Tone.Caution), Line(LineKind.Careful), Line(LineKind.Picked), Line(LineKind.CouldBe)
        };

        for (var worst = 0; worst < fromBadToFine.Length; worst++) Assert.Same(fromBadToFine[worst], ToolLine.MostUrgent(fromBadToFine.Skip(worst).Reverse()));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-004")]
    public void WhatIsRedOrYellowOnAKeyOrADeliveryIsSaidInShort()
    {
        string?[] InShort(MadeUpTool tool) => Mine(tool).Out.Select(line => line.InShort).ToArray();

        Assert.Equal(new[] { "nightly-sync: expires in 10 days", null }, InShort(new MadeUpTool().WithKey("nightly-sync", Now, Now.AddDays(10.5))));
        Assert.Equal(new[] { "production: expires in 1 day", "Score Push: not verified" }, InShort(new MadeUpTool().WithKey(expires: Now.AddDays(1)).Sending(WebhookMode.ScorePush, isVerified: false)));
        Assert.Equal(new[] { "production: expired", "Player ping: failing" }, InShort(new MadeUpTool().WithKey(expires: Now).Sending(WebhookMode.PlayerPing).TimedOut(AMinute)));
        Assert.Equal(new[] { "production: turned away 41 times", null }, InShort(new MadeUpTool().WithKey(lastUsed: Now).Ran(ToolActivityKind.RateLimited, AnHour, 41, "production")));
    }
}
