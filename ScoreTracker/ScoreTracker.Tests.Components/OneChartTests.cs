using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartDetails;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using HardestPart = ScoreTracker.Catalog.Contracts.HardestPart;
using LeaderboardScope = ScoreTracker.Web.Components.ChartLeaderboardScopes.LeaderboardScope;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public sealed class OneChartTests : OneChartTestBase
{
    [Theory]
    [Trait("Verifies", "TOGGLE-005")]
    [InlineData(FeatureState.Dark, false)]
    [InlineData(FeatureState.Live, true)]
    public void TheToggleSaysWhichDialogAPageOpensAndEitherIsHandedEverything(FeatureState state, bool isNew)
    {
        Toggles.Set(FeatureToggle.ChartDetails, state);
        ComponentFactories.AddStub<OneChart>();
        ComponentFactories.AddStub<ChartDetailsOfToday>();
        var all = typeof(ChartDetailsSettings).GetProperties().Where(p => p.IsDefined(typeof(ParameterAttribute), false)).Select(p => p.Name).Order().ToArray();

        var dialog = Open(more: p => p.Add(d => d.VisibleChanged, _ => { }).Add(d => d.BoardScope, LeaderboardScope.Community).Add(d => d.BoardCommunity, Name.From("Club")).Add(d => d.BoardSupplemented, true)
            .Add(d => d.BoardSubject, Guid.NewGuid()).Add(d => d.AutoPlay, true).Add(d => d.Score, Best(984_156)).Add(d => d.Standing, Among()).Add(d => d.IsToDo, true).Add(d => d.OnToDo, _ => { }).Add(d => d.OnScoreRecorded, () => { }).Add(d => d.List, () => []).Add(d => d.OnScored, _ => { }).Add(d => d.OnListed, _ => { })
            .Add(d => d.OpenedOn, "/Songs/1950").Add(d => d.OfficialPlace, 1).Add(d => d.OfficialFolderPlace, 2).Add(d => d.InitialTab, ChartDetailsDialog.DetailsTab.Stats).Add(d => d.FocusCommentId, Guid.NewGuid()).Add(d => d.InitialCommentAudience, ScoreTracker.ChartComments.Contracts.CommentAudience.Public));

        var handed = isNew ? dialog.FindComponent<Bunit.TestDoubles.Stub<OneChart>>().Instance.Parameters.Keys : dialog.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsOfToday>>().Instance.Parameters.Keys;
        Assert.Equal(all, handed.Order());
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    public async Task ThePageHearsThatItWasClosedAndOpensItAfresh()
    {
        var heard = new List<bool>();
        var dialog = Open(more: p => p.Add(d => d.VisibleChanged, heard.Add));
        var first = dialog.FindComponent<Dialog>().Instance;

        await dialog.InvokeAsync(() => first.OpenChanged.InvokeAsync(false));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, true));

        Assert.Equal([false], heard);
        Assert.NotSame(first, dialog.FindComponent<Dialog>().Instance);
        Mediator.Verify(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public void AClosedOneIsNotThereAndAsksForNothing()
    {
        var dialog = Open(more: p => { });
        Mediator.Invocations.Clear();

        var closed = RenderComponent<ChartDetailsDialog>(p => p.Add(d => d.Chart, NineteenFifty));

        Assert.Empty(closed.FindAll("dialog"));
        Assert.Empty(Mediator.Invocations);
        Assert.Single(dialog.FindAll("dialog"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-002")]
    public void OnAnotherMixTheSameChartIsAskedForAgain()
    {
        var dialog = Open(mix: MixEnum.Phoenix);

        dialog.SetParametersAndRender(p => p.Add(d => d.Mix, MixEnum.Rise));

        foreach (var mix in new[] { MixEnum.Phoenix, MixEnum.Rise })
            Mediator.Verify(m => m.Send(new GetPhoenixScoresForChartQuery(NineteenFifty.Id, mix), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-019")]
    public void AChartWithoutASongLineLeavesNoGapUnderItsVideo()
    {
        SignIn();
        var line = Waits<GetSongLineQuery, SongLineRecord?>();
        var dialog = Open(more: p => p.Add(d => d.Score, Best(984_156)));
        Assert.Single(dialog.FindAll(".cd-song"));

        dialog.InvokeAsync(() => line.SetResult(null));

        dialog.WaitForAssertion(() => Assert.Empty(dialog.FindAll(".cd-song")));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-003")]
    [Trait("Verifies", "DETAILS-018")]
    public void WhatThePageKnowsIsThereAtOnceAndTheRestComesToItsOwnPlace()
    {
        SignIn();
        var (video, line, best, tiers) = (Waits<GetChartVideosQuery, IEnumerable<ChartVideoInformation>>(), Waits<GetSongLineQuery, SongLineRecord?>(), Waits<GetPhoenixRecordQuery, RecordedPhoenixScore?>(), Waits<GetTierListWithFallbackQuery, TierListResult>());
        var dialog = Open(more: p => p.Add(d => d.Score, Best(984_156)));

        Assert.Equal(NineteenFifty.CanonicalPath(), dialog.Find(".titles h2 > a").GetAttribute("href"));
        Assert.StartsWith("1950", Plain(dialog, ".titles h2 > a"));
        Assert.Contains("984,156", Plain(dialog, ".cd-yours"));
        Assert.Single(dialog.FindAll(".cd-song > .piu-skel"));

        dialog.InvokeAsync(() =>
        {
            video.SetResult([]);
            line.SetResult(AFewBars);
            best.SetResult(Best(990_000));
            tiers.SetResult(new TierListResult([], false));
        });

        dialog.WaitForAssertion(() => Assert.Contains("990,000", Plain(dialog, ".cd-yours")));
        Assert.Empty(dialog.FindAll(".cd-lead .piu-skel"));
        Assert.Equal(["cd-film", "cd-yours", "cd-known"], dialog.Find(".cd-lead").Children.Select(piece => piece.ClassName));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-003")]
    public async Task AChartOpenedWhileTheLastOneLoadsShowsOnlyItsOwn()
    {
        SignIn();
        var other = Named("Kugutsu", 21);
        var late = new TaskCompletionSource<RecordedPhoenixScore?>();
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == NineteenFifty.Id), It.IsAny<CancellationToken>())).Returns(late.Task);
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordQuery>(q => q.ChartId == other.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Best(912_345, on: other));
        var dialog = Open();

        dialog.SetParametersAndRender(p => p.Add(d => d.Chart, other));
        await dialog.InvokeAsync(() => late.SetResult(Best(984_156)));

        Assert.Contains("912,345", Plain(dialog, ".cd-yours"));
        Assert.DoesNotContain("984,156", dialog.Markup);
        Assert.StartsWith("Kugutsu", Plain(dialog, ".titles"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-003")]
    [InlineData("video")]
    [InlineData("line")]
    [InlineData("tiers")]
    [InlineData("lists")]
    [InlineData("best")]
    [InlineData("peers")]
    [InlineData("boards")]
    [InlineData("settings")]
    public void AnAnswerThatFailsLeavesTheRestStandingAndShowsNoRawWords(string which)
    {
        TheirBestIs(Best(984_156));
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([On(Guid.NewGuid(), "PlayerTwo", 991_000)]);
        switch (which)
        {
            case "video": Fails<GetChartVideosQuery, IEnumerable<ChartVideoInformation>>(); break;
            case "line": Fails<GetSongLineQuery, SongLineRecord?>(); break;
            case "tiers": Fails<GetTierListWithFallbackQuery, TierListResult>(); break;
            case "lists": Fails<GetSavedChartsQuery, IEnumerable<SavedChartRecord>>(); break;
            case "best": Fails<GetPhoenixRecordQuery, RecordedPhoenixScore?>(); break;
            case "peers": Fails<GetScoresAmongPeersQuery, ScoresAmongPeers>(); break;
            case "boards": Fails<GetPhoenixScoresForChartQuery, IEnumerable<UserPhoenixScore>>(); break;
            default: UiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ThrowsAsync(new InvalidOperationException("Raw words")); break;
        }

        var dialog = Open();

        Assert.Equal(which != "best", Plain(dialog, ".cd-yours").Contains("984,156"));
        Assert.Equal(which == "boards" ? 0 : 1, dialog.FindAll(".piu-board > .row").Count);
        Assert.Contains("song by SLAM", Plain(dialog, ".cd-known"));
        Assert.Equal(2, dialog.FindAll(".cd-acts .piu-iconbtn").Count);
        Assert.Equal(which is "best" or "peers" or "boards" ? 1 : 0, dialog.FindAll("dialog button").Count(button => button.TextContent == "Try again"));
        Assert.DoesNotContain("Raw words", dialog.Markup);
    }

    [Fact]
    public async Task WhatFailedIsAskedForAgainByAPress()
    {
        SignIn();
        Mediator.SetupSequence(m => m.Send(It.IsAny<GetPhoenixRecordQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException()).ReturnsAsync(Best(984_156));
        var dialog = Open();

        await dialog.Find(".cd-yours button").ClickAsync(new MouseEventArgs());

        Assert.Contains("984,156", Plain(dialog, ".cd-yours"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-003")]
    [Trait("Verifies", "CSTATS-012")]
    public void ItSaysHowHardTheChartIsWhenBothTierListsHaveIt()
    {
        foreach (var (list, tier) in new[] { ("Pass Count", TierListCategory.Hard), ("Scores", TierListCategory.Medium) })
            Mediator.Setup(m => m.Send(It.Is<GetTierListWithFallbackQuery>(q => q.TierListName == list), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TierListResult([new SongTierListEntry(list, NineteenFifty.Id, tier, 1)], false));

        Assert.NotEmpty(Plain(Open(), ".cd-says"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-004")]
    [Trait("Verifies", "CHANNEL-013")]
    [InlineData(true, "Arcade|Channel: World Music|song by SLAM|steps by EXC|170–200 BPM|1,173 notes")]
    [InlineData(false, "Arcade|song by SLAM")]
    public void TheIdentityLineHasWhatTheCatalogHas(bool isKnown, string reads)
    {
        var chart = isKnown
            ? NineteenFifty with { StepArtist = "EXC", Song = NineteenFifty.Song with { Bpm = Bpm.From(170, 200), Channel = Channel.WorldMusic } }
            : NineteenFifty with { NoteCount = null, StepArtist = "Unknown" };

        Assert.Equal(reads.Split('|'), Open(chart).FindAll(".cd-known > span").Select(Plain));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-025")]
    [InlineData(11, "All 11 charts of 1950")]
    [InlineData(1, "The one chart of 1950")]
    public void ItLeadsToTheSongsPageAndSaysHowManyChartsItHasHad(int charts, string reads)
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        Mediator.Setup(m => m.Send(new GetSongOfAChartQuery(NineteenFifty.Id), It.IsAny<CancellationToken>())).ReturnsAsync(new SongOfAChart(NineteenFifty.Song, charts));

        var way = Open(NineteenFifty).Find(".cd-more a");

        Assert.Equal((reads, "/Songs/1950", true), (Plain(way), way.GetAttribute("href"), way.HasAttribute("data-closes")));
        Assert.Equal(["/Mixes/phoenix-2"], Open(NineteenFifty, more: p => p.Add(d => d.OpenedOn, "/Songs/1950")).FindAll(".cd-more a").Select(other => other.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-008")]
    [Trait("Verifies", "DETAILS-004")]
    [Trait("Verifies", "DETAILS-025")]
    public void ItLeadsToEachOfItsArtistsAndToItsMixButNotToThePageItWasOpenedOnAndClosesFirst()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.Live);
        var chart = NineteenFifty with { StepArtist = "EXC" };
        Mediator.Setup(m => m.Send(new GetSongOfAChartQuery(chart.Id), It.IsAny<CancellationToken>())).ReturnsAsync(new SongOfAChart(chart.Song, 11)
        {
            Artists = [new PersonInShort("MAX", "/Artists/max", 1_050), new PersonInShort("Nato", null, 1)],
            Credit = [new CreditPiece("SLAM", "MAX", "/Artists/max"), new CreditPiece(" & "), new CreditPiece("Nato", "Nato")],
            StepsCredit = SongPages.By("EXC", "/StepArtists")
        });

        var dialog = Open(chart);

        Assert.Equal(["All 11 charts of 1950", "1,050 songs by MAX", "Phoenix 2"], dialog.FindAll(".cd-more a").Select(Plain));
        Assert.Equal(["song by SLAM & Nato", "steps by EXC"], dialog.FindAll(".cd-known > span").Select(Plain).Where(fact => fact.Contains(" by ")));
        Assert.Equal(["/Artists/max", "/StepArtists/exc", "/Songs/1950", "/Artists/max", "/Mixes/phoenix-2"], dialog.FindAll("a[data-closes]").Select(way => way.GetAttribute("href")));
        Assert.Equal(["/Songs/1950", "/Mixes/phoenix-2"], Ways("/Artists/max"));
        Assert.Equal(["/Songs/1950", "/Artists/max"], Ways("/Mixes/phoenix-2"));

        IEnumerable<string?> Ways(string openedOn)
        {
            return Open(chart, more: p => p.Add(d => d.OpenedOn, openedOn)).FindAll(".cd-more a").Select(way => way.GetAttribute("href"));
        }
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-003")]
    public void WithTheToggleOffNothingLeadsToTheSongOrItsArtistsAndNothingIsAskedForThem()
    {
        Assert.Empty(Open(NineteenFifty with { StepArtist = "EXC" }).FindAll(".cd-more, .cd-known a"));
        Mediator.Verify(m => m.Send(It.IsAny<GetSongOfAChartQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "DETAILS-007")]
    [Trait("Verifies", "DETAILS-008")]
    [Trait("Verifies", "STEPS-001")]
    [InlineData(true, true, "Scores|Comments|Steps|Stats|History")]
    [InlineData(false, true, "Scores|Comments|Steps|Stats")]
    [InlineData(false, false, "Scores|Comments|Stats")]
    public void ItOffersTheTabsItHasAndNoOther(bool isSignedIn, bool hasSteps, string tabs)
    {
        if (isSignedIn) TheirBestIs(Best(984_156));
        if (hasSteps) Mediator.Setup(m => m.Send(It.IsAny<GetSongLineQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(AFewBars);
        Mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        Assert.Equal(tabs.Split('|'), Open().FindAll("[role=tab]").Select(Plain));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-010")]
    [InlineData(true, "Steps")]
    [InlineData(false, "Scores")]
    public async Task ARememberedStepsTabWaitsForTheStepsAndGivesWayOnlyWhereThereAreNone(bool hasSteps, string tab)
    {
        UiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync("Steps");
        var line = Waits<GetSongLineQuery, SongLineRecord?>();
        var dialog = Open(more: p => p.Add(d => d.Score, Best(984_156)));
        Assert.Equal("Steps", Plain(dialog, "[role=tab][aria-selected=true]"));
        Mediator.Verify(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()), Times.Never);

        await dialog.InvokeAsync(() => line.SetResult(hasSteps ? AFewBars : null));

        dialog.WaitForAssertion(() => Assert.Equal(tab, Plain(dialog, "[role=tab][aria-selected=true]")));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-001")]
    [InlineData(true, CloseRule.AskFirst)]
    [InlineData(false, CloseRule.Freely)]
    public void SomebodyWhoCanWriteIsAskedBeforeWordsAreLost(bool isSignedIn, CloseRule closes)
    {
        if (isSignedIn) SignIn();

        var dialog = Open();

        Assert.Equal((closes, "Discard this comment?"), (dialog.FindComponent<Dialog>().Instance.Closes, dialog.FindComponent<Dialog>().Instance.Ask));
        Assert.True(dialog.Find("[data-panel=Leaderboard]").HasAttribute("data-only-looks"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-001")]
    [InlineData(true, "1950")]
    [InlineData(false, "Kugutsu")]
    public void AnotherChartAsksForHalfWrittenWordsFirstAndOnlyOnce(bool stays, string shown)
    {
        SignIn();
        var asked = JSInterop.Setup<bool>("PIU.stays", _ => true).SetResult(stays);
        var dialog = Open();
        Assert.Empty(asked.Invocations);

        foreach (var _ in Enumerable.Range(0, 2)) dialog.SetParametersAndRender(p => p.Add(d => d.Chart, Kugutsu));

        Assert.StartsWith(shown, Plain(dialog, ".titles"));
        Assert.Single(asked.Invocations);
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, true));
        Assert.StartsWith("Kugutsu", Plain(dialog, ".titles"));
        Assert.Single(asked.Invocations);
    }

    [Theory]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "DETAILS-011")]
    [InlineData(null, "Steps")]
    [InlineData(ChartDetailsDialog.DetailsTab.History, null)]
    public void ATabThisChartDoesNotOfferGivesWayToScoresAndIsRememberedAsItWas(ChartDetailsDialog.DetailsTab? asked, string? remembered)
    {
        SignIn();
        UiSettings.Setup(s => s.GetSetting("ChartDetails__Tab", It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync(remembered);

        var dialog = Open(more: p => p.Add(d => d.InitialTab, asked));

        Assert.Equal("Scores", Plain(dialog, "[role=tab][aria-selected=true]"));
        UiSettings.Verify(s => s.SetSetting(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-015")]
    public void APassHasItsWorthItsPlaceInTheTopFiftyAndItsStanding()
    {
        TheirBestIs(Best(984_156));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth> { [984_156] = new(346.86, 0, 1) }, null));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoresAmongPeers(new Dictionary<PhoenixScore, PeerStanding> { [984_156] = Among() }, null, null));

        var yours = Open().Find(".cd-yours > .now");

        Assert.Contains("984,156", Plain(yours));
        Assert.Contains("#11 of 27", Plain(yours));
        Assert.Equal("347 PUMBILITY #1 in your top 50", Plain(yours.QuerySelector(".worth")!));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-015")]
    [InlineData("outside", "Not in your top 50")]
    [InlineData("broken", "You haven’t passed it yet")]
    [InlineData("none", "Not played")]
    [InlineData("visitor", "Sign in to see your score here.")]
    [InlineData("letters", "12,640,500")]
    public void WhoeverLooksItSaysHowTheyStandWithTheChart(string who, string says)
    {
        if (who != "visitor") TheirBestIs(who == "none" ? null : Best(904_156, isBroken: who == "broken"));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth> { [904_156] = new(210, 0, null) }, null));
        Mediator.Setup(m => m.Send(It.IsAny<GetXXBestChartAttemptQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new BestXXChartAttempt(NineteenFifty, new XXChartAttempt(XXLetterGrade.S, false, 12_640_500, When)));

        Assert.Contains(says, Plain(Open(mix: who == "letters" ? MixEnum.XX : MixEnum.Phoenix2), ".cd-yours > .now"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-015")]
    public async Task ASourceOfTheStandingOpensItsBoardForThatOpening()
    {
        TheirBestIs(Best(984_156));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoresAmongPeers(new Dictionary<PhoenixScore, PeerStanding> { [984_156] = Among() }, null, null));
        var dialog = Open();
        Assert.Equal("World", PickedBoard(dialog));

        await dialog.Find(".cd-yours button.piu-score").ClickAsync(new MouseEventArgs());
        await dialog.Find(".cd-yours .groups > .row").ClickAsync(new MouseEventArgs());
        Assert.Equal("Competitive level ±0.5", PickedBoard(dialog));

        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, true));
        Assert.Equal("World", PickedBoard(dialog));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-016")]
    [Trait("Verifies", "CHARTS-021")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToDoAndFavoriteSayWhetherItIsOnTheListAndTurnIt(bool isThere)
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetSavedChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(isThere ? [new SavedChartRecord(ChartListType.ToDo, NineteenFifty.Id), new SavedChartRecord(ChartListType.Favorite, NineteenFifty.Id)] : [new SavedChartRecord(ChartListType.ToDo, Guid.NewGuid())]);
        var dialog = Open();
        Assert.Equal([isThere, isThere], Pressed(dialog));

        foreach (var at in new[] { 0, 1 }) await dialog.FindAll(".cd-acts .piu-iconbtn")[at].ClickAsync(new MouseEventArgs());

        Assert.Equal([!isThere, !isThere], Pressed(dialog));
        foreach (var list in new[] { ChartListType.ToDo, ChartListType.Favorite })
        {
            Mediator.Verify(m => m.Send(new SaveChartToListCommand(list, NineteenFifty.Id), It.IsAny<CancellationToken>()), isThere ? Times.Never : Times.Once);
            Mediator.Verify(m => m.Send(new RemoveChartFromListCommand(list, NineteenFifty.Id), It.IsAny<CancellationToken>()), isThere ? Times.Once : Times.Never);
        }
    }

    [Fact]
    [Trait("Verifies", "DETAILS-016")]
    [Trait("Verifies", "DETAILS-024")]
    public async Task WhatThePageKnowsOfToDoStandsUntilTheListsComeAndItHearsOfEveryChange()
    {
        SignIn();
        var (lists, told) = (Waits<GetSavedChartsQuery, IEnumerable<SavedChartRecord>>(), new List<ChartListed>());
        var dialog = Open(more: p => p.Add(d => d.IsToDo, true).Add(d => d.OnToDo, _ => Assert.Fail("The page would save it a second time")).Add(d => d.OnListed, told.Add));
        Assert.Equal([true, false], Pressed(dialog));
        await dialog.InvokeAsync(() => lists.SetResult([new SavedChartRecord(ChartListType.ToDo, NineteenFifty.Id)]));

        foreach (var button in new[] { 0, 1 }) await dialog.FindAll(".cd-acts .piu-iconbtn")[button].ClickAsync(new MouseEventArgs());

        Assert.Equal([new ChartListed(NineteenFifty.Id, ChartListType.ToDo, false), new ChartListed(NineteenFifty.Id, ChartListType.Favorite, true)], told);
        Assert.Equal([false, true], Pressed(dialog));
        Mediator.Verify(m => m.Send(new RemoveChartFromListCommand(ChartListType.ToDo, NineteenFifty.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AListThatCouldNotBeChangedIsAsItWasAndSaysSo()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<SaveChartToListCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Raw words"));
        var dialog = Open();

        await dialog.FindAll(".cd-acts .piu-iconbtn")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal([false, false], Pressed(dialog));
        Assert.Contains("Something went wrong.", $"{JSInterop.Invocations["PIU.toast"].Single().Arguments[1]}");
    }

    [Fact]
    [Trait("Verifies", "DETAILS-016")]
    public void AVisitorFindsSignInThereAndComesBackToThePage()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("/TierLists/Single/20?x=1");
        var acts = Open().Find(".cd-acts");

        Assert.Empty(acts.QuerySelectorAll("button"));
        Assert.Equal(("Sign in", "/Login?returnUrl=%2FTierLists%2FSingle%2F20%3Fx%3D1"), (Plain(acts), acts.QuerySelector("a")!.GetAttribute("href")));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-019")]
    [Trait("Verifies", "VIDEO-004")]
    [Trait("Verifies", "VIDEO-013")]
    [InlineData(null, false)]
    [InlineData(12.4, true)]
    public void TheVideoStartsWithTheSongAndWithoutItsStartNoTimeCanBePressed(double? start, bool isPressed)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Film(null, null, (decimal?)start)]);
        Mediator.Setup(m => m.Send(It.IsAny<GetSongLineQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(AFewBars);

        var dialog = Open();

        var (video, line) = (dialog.FindComponent<ChartVideo>().Instance, dialog.FindComponent<SongLine>().Instance);
        Assert.Equal((start ?? 0, false), (video.From, video.Plays));
        Assert.Equal(isPressed ? (dialog.Find("[data-film]").Closest("[id]")!.Id, start!.Value) : (null, 0), (line.Video, line.StartsAt));
        Assert.Equal((1d, 3d), (line.Hardest!.From, line.Hardest.To));
        Assert.Contains("0:01", Plain(dialog, ".cd-song"));
    }

    [Fact]
    [Trait("Verifies", "VIDEO-004")]
    public void AChartWithoutAVideoShowsItsPictureAndFromAQualifierBoardOnePlaysByItself()
    {
        Assert.Empty(Open().FindAll("[data-film], .cd-film button"));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Film(null, null, null)]);

        Assert.True(Open(more: p => p.Add(d => d.AutoPlay, true)).FindComponent<ChartVideo>().Instance.Plays);
    }

    [Theory]
    [Trait("Verifies", "VIDEO-006")]
    [InlineData(VideoSide.Left, true, "S20", "S16")]
    [InlineData(VideoSide.Right, true, "S20", "S16")]
    [InlineData(VideoSide.Right, false, "S20", null)]
    [InlineData(null, false, "S20", null)]
    public void ASharedVideoNamesBothHalvesOnTheMixItShows(VideoSide? side, bool isPartnerHere, string own, string? partners)
    {
        var partner = Named("1950", 16);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartVideosQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Film(side, side == null ? null : partner.Id, null)]);
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.ChartIds!.Contains(partner.Id)), It.IsAny<CancellationToken>())).ReturnsAsync(isPartnerHere ? [partner] : []);

        var video = Open().FindComponent<ChartVideo>().Instance;

        Assert.Equal((side, own, partners), (video.Half, video.OwnLabel, video.PartnerLabel));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-020")]
    [InlineData(5, "5 of 5 stage breaks here")]
    [InlineData(1, "1 run ended early")]
    [InlineData(0, null)]
    public void WhereRunsEndedStandsOnTheLine(int runs, string? says)
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetSongLineQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(AFewBars);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartStageBreaksQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStageBreaksRecord(Enumerable.Range(0, runs).Select(_ => new ChartStageBreakRecord(2, false, false)).ToArray(), 0));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartStepChartQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ChartStepChartRecord("82626", When, 5, true,
            StepChartVisibility.Full, 3, 3, new[] { 1m, 2m, 3m }.Select(at => new StepChartRowRecord(at, 1, 1, 4, null)).ToArray(), [], [], [], []));

        var line = Open().Find(".cd-song");

        Assert.Equal(says != null, line.TextContent.Contains(says ?? "early"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-021")]
    public void AfterAPassItSaysHowManyGreatsTheNextGradeTakes()
    {
        TheirBestIs(Best(984_156));

        var goals = Open().FindComponent<GradeGoals>().Instance;

        Assert.Equal([PhoenixLetterGrade.SSPlus, PhoenixLetterGrade.SSS, PhoenixLetterGrade.SSSPlus], goals.Goals.Select(goal => goal.Grade!.Value));
        Assert.Equal((goals.Goals[0].Id, 984_156, 3), (goals.Value, goals.Best, goals.Goals[0].Greats));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-022")]
    [InlineData(true, "Half of 29 peers got 977,000 or better", PhoenixLetterGrade.SPlus)]
    [InlineData(false, "Half of 29 players got 977,000 or better", PhoenixLetterGrade.SPlus)]
    public void BeforeAPassItSaysWhatAGradeLeavesRoomFor(bool isSignedIn, string note, PhoenixLetterGrade picked)
    {
        if (isSignedIn) TheirBestIs(null);
        Mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScoresAmongPeers.None with { HalfHave = new MiddleScore(977_000, 29) });

        var goals = Open().FindComponent<GradeGoals>().Instance;

        Assert.Equal((note, picked, null), (goals.Note, goals.Goals.Single(goal => goal.Id == goals.Value).Grade, goals.Best));
        Assert.True(goals.Goals.Zip(goals.Goals.Skip(1)).All(pair => pair.First.Grade > pair.Second.Grade));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-021")]
    [Trait("Verifies", "DETAILS-022")]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.XX)]
    public void APerfectGameAndAnOlderMixHaveNothingToAimFor(MixEnum mix)
    {
        TheirBestIs(Best(1_000_000, PhoenixPlate.PerfectGame));

        Assert.Empty(Open(mix: mix).FindAll(".cd-yours > .goals"));
    }

    private static readonly Chart Kugutsu = Named("Kugutsu", 21);

    private static readonly SongLineRecord AFewBars = new([new SongLineBar(1, SectionDifficulty.Hardest)], new HardestPart(1m, 3m, null), 3m, true);

    private static ChartVideoInformation Film(VideoSide? side, Guid? partner, decimal? start) => new(NineteenFifty.Id, new Uri("https://www.youtube.com/embed/abc"), "NEVSISTER", side, partner, start);

    private static PeerStanding Among() => new(30, 26, 10, 0, 0, [new PeerStandingSource(PeerSourceKind.CompetitiveLevel, null, null, false, false, 30, 26, 10, 0)], null);

    private static string PickedBoard(IRenderedFragment dialog) => dialog.Find(".cd-line option[data-on]").GetAttribute("value")!;

    private static bool[] Pressed(IRenderedFragment dialog) => dialog.FindAll(".cd-acts .piu-iconbtn").Select(button => button.GetAttribute("aria-pressed") == "true").ToArray();

    private TaskCompletionSource<TAnswer> Waits<TQuestion, TAnswer>() where TQuestion : IRequest<TAnswer>
    {
        var answer = new TaskCompletionSource<TAnswer>();
        Mediator.Setup(m => m.Send(It.IsAny<TQuestion>(), It.IsAny<CancellationToken>())).Returns(answer.Task);
        return answer;
    }
}
