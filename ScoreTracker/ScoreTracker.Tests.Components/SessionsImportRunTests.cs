using System.Globalization;
using Bunit;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsImportRunTests : SessionsImportTestBase
{
    [Fact]
    [Trait("Verifies", "SESSIMP-004")]
    public async Task WhileItReadsThePageSaysWhereItIsAndTheNightBeforeStepsBack()
    {
        var night = Nights.Night(At(6, 25), Passes(4));
        Pumbility(night, 17_000, 17_717);
        ThisDeviceRemembers();
        var page = Live();
        Assert.Equal(["Single 15 [[0,4]] []"], Lights(page));

        await PressAsync(page);
        Assert.Equal(("Signing in", "Each new score switches on here."), (Headline(page), page.Find(".sn-head > .piu-lede").TextContent));
        await HearAsync("Logging In");
        Assert.Equal("Signing in to piugame.com", Bar(page).Title);
        await HearItReadAsync(3);

        Assert.Equal(("Reading page 3", "Nothing is saved before all of it is read. Then each new score switches on here."), (Headline(page), page.Find(".sn-head > .piu-lede").TextContent));
        Assert.Equal(("Reading page 3", Leave, "Importing"), Bar(page));
        Assert.True(page.Find(".piu-importbar .track").HasAttribute("data-open"));
        Assert.Equal(("read", "1", "4"), (page.Find("[data-sn-run]").GetAttribute("data-sn-run"), ShownAt(page), Total(page)));
        Assert.True(page.Find(".piu-skyline").HasAttribute("data-busy"));
        Assert.Equal(("17,717", "Before this import"), (page.Find("[data-number=Pumbility] b").TextContent, page.Find("[data-number=Pumbility] small").TextContent));
        Assert.All([".sn-numbers", ".piu-skyline", ".sn-total", ".piu-strip", ".sn-below"], part => Assert.True(page.Find(part).HasAttribute("inert"), part));
        Assert.Empty(page.FindAll(".ways, .sn-facts, .sn-just"));
        Assert.False(page.Find("[data-sn-import]").HasAttribute("inert"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-004")]
    [Trait("Verifies", "SESSIMP-005")]
    public async Task TenMoreSwitchOnNineLightsAndOneOldOneShines()
    {
        var (old, first, more) = (Charts(4), Charts(20), Charts(10, ChartType.Double, 21));
        Nights.Night(At(6, 25), Passed(old));
        var page = Live();
        await HearItSaveAsync(10, 41, [.. first[..9].Select(chart => Scored(chart)), Scored(old[0], 960_500)]);
        await HearItSaveAsync(20, 41, [.. first[9..14].Select(chart => Scored(chart)), Scored(first[14], isBroken: true), Scored(old[1], 960_000), .. first[15..18].Select(chart => Scored(chart))]);
        Assert.Equal(("17 new passes", "20 of 41 saved"), (Headline(page), Bar(page).Title));

        await HearItSaveAsync(30, 41, [.. more[..9].Select((chart, at) => Scored(chart, 970_000 + at)), Scored(old[2], 972_345)]);

        Assert.Equal(("26 new passes", "Hardest so far: Double 21 8 D21, 970,008."), (Headline(page), page.Find(".sn-head > .piu-lede").TextContent));
        Assert.Equal(["Single 15 [[0,4],[1,17]] [[1,0],[1,1],[1,2]]", "Double 21 [[1,9]] []"], Lights(page));
        Assert.Equal(("3 better scores", "30", "save"), (page.Find(".sn-facts").TextContent, Total(page), page.Find("[data-sn-run]").GetAttribute("data-sn-run")));
        Assert.Equal(("30 of 41 saved", "--part:0.732"), (Bar(page).Title, page.Find(".piu-importbar .track > i").GetAttribute("style")));
        Assert.Equal((2, "--v:1;--w:0.897"), (page.FindAll(".piu-strip .bars > i").Count, page.FindAll(".piu-strip .bars > i").Last().GetAttribute("style")));
        Assert.False(page.Find(".piu-skyline").HasAttribute("data-busy"));
        Assert.Empty(page.FindAll(".piu-strip [data-next]"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-005")]
    public async Task TheLastThirtyStandUnderTheTowersTheNewestFirstAndABetterOneWithItsGain()
    {
        var (old, fresh, broken) = (Charts(1), Charts(34), Nights.Chart(ChartType.Double, 22, "Broken One"));
        Nights.Night(At(6, 25), Passed(old));
        var page = Live();

        await HearItSaveAsync(34, 41, fresh.Select((chart, at) => Scored(chart, 970_000 + at)).ToArray());
        await HearItSaveAsync(36, 41, Scored(old[0], 961_500), Scored(broken, 812_345, isBroken: true));

        var jackets = page.FindAll(".sn-wall > span");
        Assert.Equal(("Just in", "36", 30), (page.Find(".sn-just h2").TextContent, page.Find(".sn-just .n").TextContent, jackets.Count));
        Assert.Equal([("Broken One D22", "812,345", null), ("Single 15 0 S15", "961,500", "+1,500"), ("Single 15 33 S15", "970,033", null)],
            jackets.Take(3).Select(one => (one.QuerySelector(".piu-hide")!.TextContent, one.Children.Single(part => part.LocalName == "b").TextContent, one.QuerySelector("small")?.TextContent)));
        Assert.Equal([true, false, false], jackets.Take(3).Select(one => one.QuerySelector(".piu-jacket")!.HasAttribute("data-off")));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-004")]
    [InlineData(1, "1 better score")]
    [InlineData(3, "3 better scores")]
    public async Task WithOnlyBetterScoresTheHeadlineCountsThose(int many, string headline)
    {
        var old = Charts(3);
        Nights.Night(At(6, 25), Passed(old));
        var page = Live();

        await HearItSaveAsync(many, many, old[..many].Select(chart => Scored(chart, 999_000)).ToArray());

        Assert.Equal((headline, "Each on a chart passed before.", "3"), (Headline(page), page.Find(".sn-head > .piu-lede").TextContent, Total(page)));
        Assert.Empty(page.FindAll(".sn-facts"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-004")]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task TheNewsIsWrittenInTheLanguageOfThePageWhoeverSendsIt()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            var charts = Charts(1_234);
            Nights.Night(At(6, 25), Passed(charts[..2]));
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            var page = Live();
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            await HearItSaveAsync(1_232, 1_232, charts[2..].Select(chart => Scored(chart)).ToArray());

            Assert.Equal((1_232).ToString("N0", new CultureInfo("fr-FR")) + " new passes", Headline(page));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task WhenItIsDoneItsSessionStandsThereAndWhatItMovedComesByItself()
    {
        var before = Nights.Night(At(6, 25), Passes(4));
        Pumbility(before, 17_000, 17_717);
        Settings["PhoenixScoreUpload__LastGameTag"] = "NIGHTJAR";
        ThisDeviceRemembers();
        var (charts, page) = (Charts(3), Live());
        await PressAsync(page);
        await HearItSaveAsync(3, 3, charts.Select(chart => Scored(chart)).ToArray());
        var session = ItIsStored(At(7, 12), Passed(charts));

        await HearItEndAsync();

        Assert.Equal(("3 new passes", "Session 2, Sun 12 Jul", "7"), (Headline(page), Title(page), Total(page)));
        Assert.Equal(("3 scores saved", "Working out what they moved. Import options", "Import"), Bar(page));
        Assert.Equal(("What they moved is still being worked out.", "Before this session"), (page.Find(".sn-head > .piu-lede").TextContent, page.Find("[data-number=Pumbility] small").TextContent));
        Assert.Equal("3 scores saved. Working out what they moved.", Spoken(page));
        Assert.Empty(page.FindAll("[data-sn-run], .sn-just, .sn-top [inert], .sn-below[inert]"));

        Pumbility(session, 17_717, 17_740);
        await HearWhatItMovedAsync();

        Assert.Equal("17,740", page.Find("[data-number=Pumbility] b").TextContent);
        Assert.Equal(("Last import just now", "3 scores from the card NIGHTJAR. Import options", "Import"), Bar(page));
        Assert.Equal("Last import just now. 3 scores from the card NIGHTJAR.", Spoken(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task TheSecondImportOfAnEveningMakesItsSessionLargerAndAddsNone()
    {
        var (first, second) = (Charts(30), Charts(12, ChartType.Double, 18));
        Nights.Night(At(7, 11), Passes(2));
        Nights.Night(At(7, 12, 21), Passed(first));
        var page = Live();
        await HearItSaveAsync(12, 12, second.Select(chart => Scored(chart)).ToArray());
        Assert.Equal(("12 new passes", 3), (Headline(page), page.FindAll(".piu-strip .bars > i").Count));

        var evening = Nights.Skyline.Sessions[0].Told;
        Nights = new SkylineNights();
        Nights.Night(At(7, 11), Passes(evening.Group.Rows.Count));
        ItIsStored(At(7, 12, 21), [.. Passes(30), .. Nights.New(ChartType.Double, 18, 12)]);
        await HearItEndAsync();

        Assert.Equal(("42 new passes", "Session 2, Sun 12 Jul", 2 + 1), (Headline(page), Title(page), page.FindAll(".piu-strip .bars > i").Count));
        Assert.Equal(["Single 15 [[0,2],[1,30]] []", "Double 18 [[1,12]] []"], Lights(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task ASessionThatIsNotTheNewestIsShownAllTheSame()
    {
        var typed = Charts(2, ChartType.Double, 20);
        var charts = Charts(3);
        var page = Live();
        await HearItSaveAsync(3, 3, charts.Select(chart => Scored(chart)).ToArray());
        ItIsStored(At(7, 1), Passed(charts));
        Nights.Night(At(7, 12), Passed(typed));

        await HearItEndAsync();
        Assert.Equal("Session 1, Wed 1 Jul", Title(page));

        await HearWhatItMovedAsync();
        Assert.Equal("Session 1, Wed 1 Jul", Title(page));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-002")]
    [Trait("Verifies", "SESSIMP-006")]
    [InlineData(false, "Session 2, Tue 2 Jun")]
    [InlineData(true, "Session 1, Mon 1 Jun")]
    public async Task AnImportWithNothingNewLeavesThePageAsItWas(bool isLookingBack, string title)
    {
        var night = Nights.Night(At(6, 1), Passes(2));
        Nights.Night(At(6, 2), Passes(3));
        var page = Live(session: isLookingBack ? night : null);
        await HearItReadAsync(1);
        Assert.Equal("Import from piugame.com", Title(page));

        await HearItEndAsync();

        Assert.Equal((title, "Nothing new. No new scores on piugame.com."), (Title(page), Spoken(page)));
        Assert.Equal(("Nothing new", "No new scores on piugame.com. Import options", "Import"), Bar(page));
        Assert.Equal("info", page.Find(".piu-importbar").GetAttribute("data-tone") ?? "info");
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "history.replaceState");
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-006")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ANightWithoutABetterScoreIsShownOnceItsImportIsDone(bool isLookingBack)
    {
        var (earlier, chart) = (Nights.Night(At(6, 1), Passes(2)), Nights.Chart(ChartType.Double, 21, "Not yet"));
        Nights.Night(At(6, 2), Passes(3));
        Settings["PhoenixScoreUpload__LastGameTag"] = "NIGHTJAR";
        var page = Live(session: isLookingBack ? earlier : null);
        await HearItReadAsync(1);
        var night = ItIsStored(At(7, 12), Fail(chart), new Play(Nights.Charts[0].Id, ScoreEventClassification.Played));
        Stored[^1] = Stored[^1] with { NewCount = 0, ProcessedAt = Now };

        await HearItEndAsync();

        Assert.Equal(("Session 3, Sun 12 Jul", "2 plays"), (Title(page), Headline(page)));
        Assert.Equal(("Last import just now", "0 scores from the card NIGHTJAR. Import options", "Import"), Bar(page));
        Assert.Equal("Last import just now. 0 scores from the card NIGHTJAR.", Spoken(page));
        Assert.DoesNotContain("still being worked out", page.Find(".sn-head").TextContent, StringComparison.Ordinal);
        Assert.Equal($"/Player/{Reno}/Sessions", JSInterop.Invocations["history.replaceState"][^1].Arguments[2]);
        Assert.Equal(night, Nights.Skyline.Latest!.Id);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task AnImportThatKeepsNoRunShowsTheNewestSessionAndNotTheLastRuns()
    {
        var charts = Charts(3);
        var older = Nights.Night(At(6, 1), Passes(2));
        Nights.Night(At(6, 2), Passes(3));
        LastRun = Ran(ImportOutcome.Completed, 2, older);
        var page = Live();
        await HearItSaveAsync(3, 3, charts.Select(chart => Scored(chart)).ToArray());
        Nights.Night(At(7, 12), Passed(charts));

        await HearItEndAsync();

        Assert.Equal(("Session 3, Sun 12 Jul", "3 new passes"), (Title(page), Headline(page)));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-006")]
    [Trait("Verifies", "SESSION-009")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ScoresThatMovedNothingAreWorkedOutOnceTheirNewsIsHere(bool isMarkedAlready)
    {
        Nights.Night(At(6, 25), Passes(4));
        var (charts, page) = (Charts(3), Live());
        await HearItSaveAsync(3, 3, charts.Select(chart => Scored(chart)).ToArray());
        var session = ItIsStored(At(7, 12), Passed(charts));
        await HearItEndAsync();
        Assert.Equal("Working out what they moved. Import options", Bar(page).Note);

        if (isMarkedAlready) Stored[^1] = Stored[^1] with { ProcessedAt = Now };
        await HearWhatItMovedAsync(isMarkedAlready ? null : session);

        Assert.Equal("Last import just now", Bar(page).Title);
        Assert.DoesNotContain("still being worked out", page.Find(".sn-head").TextContent, StringComparison.Ordinal);

        await page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = "0" });
        await page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 2, To = "1" });
        Assert.DoesNotContain("still being worked out", page.Find(".sn-head").TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-008")]
    [InlineData(null, "Import your scores", "Import")]
    [InlineData(ImportOutcome.PiuGameError, "piugame.com stopped answering", "Import again")]
    public async Task AnImportWhoseEndNobodyAnnouncesIsLetGoOnceItIsOver(ImportOutcome? how, string says, string button)
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        IsRunning = true;
        var page = Live();
        Assert.Equal(("Importing", "Importing"), (Headline(page), Bar(page).Button));
        AMomentPasses();
        Assert.Equal("Importing", Headline(page));

        IsRunning = false;
        LastRun = how is { } outcome ? Ran(outcome) : null;
        AMomentPasses();

        Assert.Equal(("The first 2 passes", says, button), (Headline(page), Bar(page).Title, Bar(page).Button));
        Assert.Empty(page.FindAll("[data-sn-run], .sn-top [inert], .sn-below[inert]"));
        Assert.StartsWith(says, Spoken(page), StringComparison.Ordinal);
        await PressAsync(page);
        Assert.Equal("Signing in", Headline(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public async Task OneThatFailsHalfwayWithoutAWordIsLetGoAndWhatItSavedIsThere()
    {
        var charts = Charts(3);
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        IsRunning = true;
        await HearItSaveAsync(2, 41, charts[..2].Select(chart => Scored(chart)).ToArray());
        Assert.Equal("2 new passes", Headline(page));
        Nights.Night(At(7, 12), Passed(charts[..2]));

        IsRunning = false;
        AMomentPasses();

        Assert.Equal(("Session 2, Sun 12 Jul", "2 new passes", "Import"), (Title(page), Headline(page), Bar(page).Button));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public async Task ARunThatFailsWhileThePageReadsItsFirstAnswersIsLetGo()
    {
        Nights.Night(At(6, 25), Passes(2));
        IsRunning = true;
        var slow = new TaskCompletionSource<TitleRarityRecord>();
        Mediator.Setup(m => m.Send(It.IsAny<GetTitleRarityQuery>(), It.IsAny<CancellationToken>())).Returns(slow.Task);
        var page = Live();
        var news = HearItFailAsync(ImportFailure.OfficialSite);
        slow.SetResult(new TitleRarityRecord(Nights.TitleHolders, 0));
        await news;
        page.WaitForAssertion(() => Assert.Equal("The first 2 passes", Headline(page)));

        IsRunning = false;
        LastRun = Ran(ImportOutcome.PiuGameError);
        AMomentPasses();

        Assert.Equal(("piugame.com stopped answering", "Import again"), (Bar(page).Title, Bar(page).Button));
    }

    [Theory]
    [Trait("Verifies", "SESSIMP-007")]
    [InlineData(ImportFailure.OfficialSite, "piugame.com stopped answering", "Nothing was lost. Try again in a few minutes.")]
    [InlineData(ImportFailure.PiuScores, "PIU Scores hit an error finishing your last import.", "The error is logged and your existing scores are untouched. Try again shortly.")]
    [InlineData(ImportFailure.SignInRefused, "Invalid username or password.", "piugame.com didn’t take the saved password.")]
    [InlineData(ImportFailure.NoGameProfile, "Your account is not associated with a game profile yet. Play a game on your account first, then try again.", "")]
    public async Task AFailurePutsTheNightBeforeBackAndSaysWhatHappened(ImportFailure why, string title, string note)
    {
        Nights.Night(At(6, 1), Passes(2));
        var page = Live();
        await HearItReadAsync(2);

        await HearItFailAsync(why);

        Assert.Equal(("The first 2 passes", $"{title.TrimEnd('.')}. {note}".Trim()), (Headline(page), Spoken(page)));
        Assert.Equal((title, $"{note} Import options".Trim(), "Import again"), Bar(page));
        Assert.Empty(page.FindAll("[data-sn-run], .sn-top [inert], .sn-below[inert]"));
        await page.Find(".sn-facts > button").ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-007")]
    public async Task WhatAFailedImportSavedIsOnThePage()
    {
        var charts = Charts(4);
        Nights.Night(At(7, 12), Passed(charts[..2]));
        var page = Live();
        await HearItSaveAsync(2, 41, charts[2..].Select(chart => Scored(chart)).ToArray());
        Nights = new SkylineNights();
        ItIsStored(At(7, 12), Passes(4));

        await HearItFailAsync(ImportFailure.OfficialSite);

        Assert.Equal(("The first 4 passes", "Import again"), (Headline(page), Bar(page).Button));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-007")]
    public async Task SomebodyNewGetsTheLoginBackWithWhatHappenedOverIt()
    {
        var page = Live();
        await HearItReadAsync(1);
        Assert.Equal(("Reading page 1", 1), (Headline(page), page.FindAll(".piu-skyline[data-load=first][data-busy]").Count));
        Assert.Empty(page.FindAll(".sn-login, .piu-strip, .sn-total"));

        await HearItFailAsync(ImportFailure.OfficialSite);

        Assert.Equal(("Import your scores", "piugame.com stopped answering"), (Headline(page), page.Find(".sn-notice b").TextContent));
        Assert.Single(page.FindAll(".sn-login .piu-login"));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-005")]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task TheFirstImportBuildsTheTowersFromNothing()
    {
        var charts = Charts(12);
        var page = Live();

        await HearItSaveAsync(10, 12, charts[..10].Select(chart => Scored(chart)).ToArray());
        Assert.Equal(("10 new passes", "10"), (Headline(page), Total(page)));
        Assert.Equal(["Single 15 [[0,10]] []"], Lights(page));
        await HearItSaveAsync(12, 12, charts[10..].Select(chart => Scored(chart)).ToArray());
        ItIsStored(At(7, 12), Passed(charts));
        await HearItEndAsync();

        Assert.Equal(("The first 12 passes", "Session 1, Sun 12 Jul"), (Headline(page), Title(page)));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public async Task APageOpenedInTheMiddleShowsWhatIsSavedAndGoesOnCounting()
    {
        var (old, charts) = (Charts(5), Charts(3));
        Nights.Night(At(6, 25), Passed(old));
        ItIsStored(At(7, 12), [New(charts[0]), Better(old[0]), Fail(charts[2]) with { What = ScoreEventClassification.Played }, New(charts[1]) with { What = ScoreEventClassification.Played }]);
        IsRunning = true;

        var page = Live();
        Assert.Equal(("Import from piugame.com", "1 new pass", "6"), (Title(page), Headline(page), Total(page)));
        Assert.Equal(("Import from piugame.com", Leave, "Importing"), Bar(page));
        Assert.Equal(["Single 15 [[0,5],[1,1]] [[1,0]]"], Lights(page));

        await HearItSaveAsync(3, 4, Scored(charts[1]));

        Assert.Equal(("2 new passes", "3 of 4 saved", "7"), (Headline(page), Bar(page).Title, Total(page)));
        Assert.Equal("3", page.Find(".sn-just .n").TextContent);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public void OneThatEndsWhileThePageIsReadIsNotWaitedFor()
    {
        Nights.Night(At(6, 25), Passes(5));
        ItIsStored(At(7, 12), Passes(3));
        var asked = 0;
        Answer<GetImportInProgressQuery, bool>(_ => ++asked == 1);

        var page = Live();

        Assert.Equal(("3 new passes", "Session 2, Sun 12 Jul", "Import again"), (Headline(page), Title(page), Bar(page).Button));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public async Task OneThatWasFoundRunningIsNotTakenForTheNextOnes()
    {
        var charts = Charts(3);
        Nights.Night(At(6, 25), Passes(5));
        ItIsStored(At(7, 12), New(charts[0]));
        IsRunning = true;
        var page = Live();
        await HearItSaveAsync(1, 1);
        await HearItEndAsync();
        Assert.Equal(("1 new pass", "Session 2, Sun 12 Jul", "6"), (Headline(page), Title(page), Total(page)));

        await HearItSaveAsync(2, 2, Scored(charts[1]), Scored(charts[2]));

        Assert.Equal(("2 new passes", "8"), (Headline(page), Total(page)));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    [Trait("Verifies", "MENUIMP-003")]
    public async Task OneStartedInTheMenuShowsHereAndOneOfAnotherMixDoesNot()
    {
        Nights.Night(At(6, 25), Passes(2));
        var page = Live();

        await HearAsync("Reading page 1", ImportStep.Reading(1), MixEnum.Phoenix);
        await Hub.PublishAsync(UiTopics.User(Reno), new ImportStarted(Reno, MixEnum.Phoenix));
        Assert.Equal("The first 2 passes", Headline(page));

        await Hub.PublishAsync(UiTopics.User(Reno), new ImportStarted(Reno, MixEnum.Phoenix2));
        Assert.Equal(("Importing", "Importing"), (Headline(page), Bar(page).Button));
        await HearItReadAsync(1);
        Assert.Equal("Reading page 1", Headline(page));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    [Trait("Verifies", "MENUIMP-003")]
    public async Task OneStartedHereIsToldToTheOthers()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var told = new List<ImportStarted>();
        Hub.Subscribe<ImportStarted>(UiTopics.User(Reno), news =>
        {
            told.Add(news);
            return Task.CompletedTask;
        });

        await PressAsync(Live());

        Assert.Equal([new ImportStarted(Reno, MixEnum.Phoenix2)], told);
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-008")]
    public async Task LeavingThePageStopsNothing()
    {
        Nights.Night(At(6, 25), Passes(2));
        ThisDeviceRemembers();
        var page = Live();
        CancellationToken? of = null;
        Mediator.Setup(m => m.Send(It.IsAny<StartOfficialImportCommand>(), It.IsAny<CancellationToken>())).Callback((MediatR.IRequest<ImportStartResult> _, CancellationToken token) => of = token).ReturnsAsync(new ImportStartResult(ImportStartOutcome.Started));
        await PressAsync(page);

        DisposeComponents();
        await HearItReadAsync(1);

        Assert.False(of!.Value.CanBeCanceled);
    }

    [Fact]
    [Trait("Verifies", "SESSION-009")]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task WhatAnEarlierSessionMovedWaitsUntilTheImportIsOver()
    {
        var night = Nights.Night(At(6, 25), Passes(2));
        var page = Live();
        await HearItReadAsync(1);
        Pumbility(night, 17_000, 17_717);

        await HearWhatItMovedAsync();
        Assert.Equal("Reading page 1", Headline(page));
        await HearItEndAsync();

        Assert.Equal(("The first 2 passes", "17,717", "Nothing new"), (Headline(page), page.Find("[data-number=Pumbility] b").TextContent, Bar(page).Title));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task OnceTheAnswersCannotBeReadTheNightBeforeIsBackAndTheImportIsOver()
    {
        var charts = Charts(3);
        Nights.Night(At(6, 25), Passed(charts[..2]));
        var page = Live();
        await HearItSaveAsync(1, 1, Scored(charts[2]));
        Mediator.Setup(m => m.Send(It.IsAny<GetSessionHistoryQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());

        await HearItEndAsync();
        page.Render();

        Assert.Equal(("The first 2 passes", "Import"), (Headline(page), Bar(page).Button));
    }

    [Fact]
    [Trait("Verifies", "SESSIMP-006")]
    public async Task TheNightBeforesCalloutAndColorsAreGoneBeforeTheNewOnesCome()
    {
        Nights.Night(At(6, 25), Passes(2));
        March = new MoMOnRamp(null, null, new MoMSessionCandidate(Guid.NewGuid(), ChartType.Single, 40, TimeSpan.FromMinutes(80), TimeSpan.FromMinutes(25), At(6, 25), At(6, 25, 22), 0));
        var page = Live();
        Assert.Contains("This looks like a March of Murlocs session.", page.Markup);
        Nights.Night(At(7, 12), Passes(3));
        var slow = new TaskCompletionSource<MoMOnRamp?>();
        Mediator.Setup(m => m.Send(It.IsAny<DetectMoMSessionQuery>(), It.IsAny<CancellationToken>())).Returns(slow.Task);

        var news = HearWhatItMovedAsync();

        page.WaitForAssertion(() => Assert.Equal("3 new passes", Headline(page)));
        Assert.DoesNotContain("This looks like a March of Murlocs session.", page.Markup);
        slow.SetResult(null);
        await news;
    }
}
