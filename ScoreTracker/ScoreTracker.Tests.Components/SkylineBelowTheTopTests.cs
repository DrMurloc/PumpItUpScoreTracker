using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using PeerStanding = ScoreTracker.Domain.Models.PeerStanding;

namespace ScoreTracker.Tests.Components;

public sealed class SkylineBelowTheTopTests : ComponentTestBase
{
    private static readonly Guid Reno = Guid.NewGuid();
    private static readonly Guid Board = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 7, 13, 0, 0, 0, TimeSpan.Zero);

    private readonly UiNotificationHub _hub = new();
    private readonly SkylineNights _nights = new();
    private readonly List<ScoreHighlightRecord> _highlights = [];
    private readonly List<ScoreSessionRecord> _stored = [];
    private readonly Dictionary<ScoreOnChart, PeerStanding> _standings = [];
    private Task? _peersTakeUntil;
    private MoMOnRamp? _march;

    public SkylineBelowTheTopTests()
    {
        Services.AddSingleton<IUiNotificationHub>(_hub);
        ComponentFactories.AddStub<ChartDetailsDialog>();
        ComponentFactories.AddStub<ScoreBreakdownDialog>();
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Answer<GetUserByIdQuery, User?>(_ => Person(Reno, "RENO"));
        Answer<GetSessionHistoryQuery, SessionHistory>(_ => _nights.History);
        Answer<GetChartsQuery, IEnumerable<Chart>>(_ => _nights.Charts);
        Answer<GetPlayerMilestonesQuery, IEnumerable<PlayerMilestoneRecord>>(_ => _nights.Milestones);
        Answer<GetScoreHighlightsQuery, IEnumerable<ScoreHighlightRecord>>(_ => _highlights);
        Answer<GetTitleRarityQuery, TitleRarityRecord>(_ => new TitleRarityRecord(_nights.TitleHolders, 0));
        Answer<GetScoreSessionsQuery, IReadOnlyList<ScoreSessionRecord>>(_ => _stored);
        Answer<DetectMoMSessionQuery, MoMOnRamp?>(_ => _march);
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsForScoresQuery>(), It.IsAny<CancellationToken>())).Returns(async (IRequest<IReadOnlyDictionary<ScoreOnChart, PeerStanding>> _, CancellationToken _) =>
        {
            if (_peersTakeUntil != null) await _peersTakeUntil;
            return _standings;
        });
    }

    private static User Person(Guid id, string name) => new(id, Name.From(name), true, null, new Uri("https://piu.test/avatar.png"), null);

    private void Answer<TAsked, TAnswer>(Func<TAsked, TAnswer> answer) where TAsked : IRequest<TAnswer> =>
        Mediator.Setup(m => m.Send(It.IsAny<TAsked>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<TAnswer> asked, CancellationToken _) => answer((TAsked)asked));

    private IRenderedComponent<LiveSessions> Live(bool isYours = true, Guid? session = null)
    {
        this.RenderInteractive();
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(isYours ? Person(Reno, "RENO") : Person(Guid.NewGuid(), "Visitor"));
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo($"/Player/{Reno}/Sessions{(session is { } id ? $"?session={id}" : "")}");
        return RenderComponent<LiveSessions>(p => p.Add(page => page.Player, Reno));
    }

    private Play[] Passes(int many) => _nights.New(ChartType.Single, 15, many);

    private static PeerStanding Fourth(params PeerStandingSource[] sources) => new(12, 9, 3, 0, 0, sources, null);

    private static PeerStandingSource Source(PeerSourceKind kind, string? community = null) => new(kind, community == null ? null : Guid.NewGuid(), community, false, false, 12, 9, 3, 0);

    private static IReadOnlyList<IElement> Rows(IRenderedFragment page) => page.FindAll(".sn-plays .piu-chartrow");

    private static string[] Tabs(IRenderedFragment page) => page.FindAll(".sn-plays .piu-chip").Select(chip => chip.TextContent.Trim()).ToArray();

    private static string Open(IRenderedFragment page) => page.Find(".sn-plays .piu-chip:has(input[data-on])").TextContent.Trim();

    private static Task PickAsync(IRenderedFragment page, string tab) => page.FindAll(".sn-plays .piu-chip").Single(chip => chip.TextContent.Trim().StartsWith(tab, StringComparison.Ordinal)).QuerySelector("input")!.ChangeAsync(new ChangeEventArgs { Value = true });

    private static string[] Cards(IRenderedFragment page) => page.FindAll(".sn-every .piu-sessioncard .when > b").Select(title => title.TextContent).ToArray();

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public async Task EightPlaysAreThereThenFiftyMoreAtAPressAndTheRestOnceTheyAreFiftyOrFewer()
    {
        _nights.Night(At(6, 1), Passes(120));
        var page = Live();

        Assert.Equal(["All plays120", "New Passes120"], Tabs(page));
        Assert.Equal((8, "Show 50 more of 120"), (Rows(page).Count, page.Find("[data-sn-more]").TextContent.Trim()));
        Assert.Equal(3, page.FindAll(".sn-plays [data-late]").Count);

        await page.Find("[data-sn-more]").ClickAsync(new MouseEventArgs());
        Assert.Equal((58, "Show 50 more of 120", 0), (Rows(page).Count, page.Find("[data-sn-more]").TextContent.Trim(), page.FindAll(".sn-plays [data-late]").Count));

        await page.Find("[data-sn-more]").ClickAsync(new MouseEventArgs());
        Assert.Equal((108, "Show all 120"), (Rows(page).Count, page.Find("[data-sn-more]").TextContent.Trim()));

        await page.Find("[data-sn-more]").ClickAsync(new MouseEventArgs());
        Assert.Equal((120, 0), (Rows(page).Count, page.FindAll("[data-sn-more]").Count));
    }

    [Theory]
    [Trait("Verifies", "SESSION-017")]
    [InlineData(5, 0, false)]
    [InlineData(7, 1, true)]
    [InlineData(9, 1, false)]
    public void OnlyAPhoneNeedsAButtonForTheSixthToTheEighth(int plays, int buttons, bool isForAPhone)
    {
        _nights.Night(At(6, 1), Passes(plays));

        var page = Live();

        Assert.Equal(buttons, page.FindAll("[data-sn-more]").Count);
        Assert.Equal(isForAPhone, page.FindAll("[data-sn-more][data-few]").Count == 1);
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public void HighlightsAreOpenWhenThereAreAnyAndAChartsPlaysStayTogether()
    {
        var chart = _nights.Chart(ChartType.Double, 23);
        var night = _nights.Night(At(6, 1), [.. Passes(3), .. Enumerable.Repeat(new Play(chart.Id, ScoreEventClassification.Break), 4), New(chart)]);
        Assert.Equal("All plays8", Open(Live()));

        _highlights.Add(new ScoreHighlightRecord(chart.Id, night, Now, HighlightFlags.PumbilityTop50, 23, null));
        var page = Live();

        Assert.Equal(["Highlights1", "All plays8", "New Passes4", "Breaks4"], Tabs(page));
        Assert.Equal(("Highlights1", 1), (Open(page), Rows(page).Count));
        Assert.Equal("In your PUMBILITY top 50", page.Find(".sn-plays .piu-earned .mark").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "SESSION-017")]
    public async Task ATabNarrowsTheListAndAChartsPlaysAreJoinedInOneHalf()
    {
        var chart = _nights.Chart(ChartType.Double, 23);
        _nights.Night(At(6, 1), [.. Passes(3), .. Enumerable.Repeat(new Play(chart.Id, ScoreEventClassification.Break), 4), New(chart)]);
        var page = Live();

        Assert.Equal([5, 3], page.FindAll(".sn-two .piu-rows").Select(half => half.Children.Length));
        Assert.Equal([false, true, true, true, true, false, false, false], Rows(page).Select(row => row.HasAttribute("data-joined")));

        await PickAsync(page, "Breaks");

        Assert.Equal(("Breaks4", 4), (Open(page), Rows(page).Count));
        Assert.Equal(["Break", "Break", "Break", "Break"], page.FindAll(".sn-plays .past > .piu-tag").Select(tag => tag.TextContent));
    }

    [Fact]
    [Trait("Verifies", "SESSION-016")]
    public async Task ThePlaysAreThereBeforeTheirPeersAndTheColorsComeIntoTheRoomKeptForThem()
    {
        _nights.Night(At(6, 1), [.. Passes(2), .. _nights.Broken(ChartType.Single, 22)]);
        _standings[new ScoreOnChart(_nights.Charts[0].Id, 960_000)] = Fourth(Source(PeerSourceKind.CompetitiveLevel));
        var peers = new TaskCompletionSource();
        _peersTakeUntil = peers.Task;

        var page = Live();

        Assert.Equal((3, 2, 0), (Rows(page).Count, page.FindAll(".peers > .room").Count, page.FindAll(".peers > button").Count));
        Assert.DoesNotContain(page.FindAll(".sn-plays .piu-score"), score => (score.GetAttribute("style") ?? "").Contains("--score", StringComparison.Ordinal));

        await page.InvokeAsync(peers.SetResult);

        page.WaitForAssertion(() => Assert.Equal(["#4 of 10 peers"], page.FindAll(".peers > button").Select(standing => standing.TextContent)));
        Assert.Equal((3, 2), (Rows(page).Count, page.FindAll(".peers > .room").Count));
        Assert.Contains("--score", page.Find(".sn-plays .piu-score[style]").GetAttribute("style"), StringComparison.Ordinal);
        Assert.Equal("#4", page.Find(".peers > button > b").TextContent);
        Mediator.Verify(m => m.Send(It.Is<GetPeerStandingsForScoresQuery>(asked => asked.SubjectUserId == Reno && asked.Mix == MixEnum.Phoenix2 && asked.Scores.Count == 2), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SESSION-016")]
    public async Task PeersThatComeLateBelongToTheSessionThatIsShown()
    {
        var older = _nights.Night(At(6, 1), Passes(1));
        _nights.Night(At(6, 2), Passes(1));
        _march = new MoMOnRamp(Board, null, null);
        var peers = new TaskCompletionSource();
        _peersTakeUntil = peers.Task;
        var page = Live();
        Assert.Contains("Record as a March of Murlocs session", page.Find(".sn-after").TextContent, StringComparison.Ordinal);
        _march = null;

        var showing = page.Find($".piu-sessioncard[data-session='{older}']").ClickAsync(new MouseEventArgs());
        Assert.Empty(page.Find(".sn-after").TextContent.Trim());
        await page.InvokeAsync(peers.SetResult);
        await showing;

        Assert.Empty(page.Find(".sn-after").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "SESSION-018")]
    [Trait("Verifies", "DETAILS-010")]
    public async Task ASongNameOpensItsChartAndAStandingItsBoard()
    {
        _nights.Night(At(6, 1), Passes(1));
        _standings[new ScoreOnChart(_nights.Charts[0].Id, 960_000)] = Fourth(Source(PeerSourceKind.Community, "Night Owls"), Source(PeerSourceKind.CompetitiveLevel));
        var page = Live();
        Assert.False(Details().Get(dialog => dialog.Visible));

        await page.Find(".sn-plays .piu-chartrow .name").ClickAsync(new MouseEventArgs());
        Assert.Equal((true, _nights.Charts[0], MixEnum.Phoenix2, Reno), (Details().Get(dialog => dialog.Visible), Details().Get(dialog => dialog.Chart), Details().Get(dialog => dialog.Mix), Details().Get(dialog => dialog.BoardSubject)));
        Assert.Equal((ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers, null), (Details().Get(dialog => dialog.BoardScope), Details().Get(dialog => dialog.InitialTab)));

        await page.Find(".peers > button").ClickAsync(new MouseEventArgs());
        Assert.Equal((ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers, ChartDetailsDialog.DetailsTab.Leaderboard), (Details().Get(dialog => dialog.BoardScope), Details().Get(dialog => dialog.InitialTab)));

        await page.Find(".sn-plays button.piu-score").ClickAsync(new MouseEventArgs());
        await page.FindAll(".piu-standing .row")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal((ChartLeaderboardScopes.LeaderboardScope.Community, Name.From("Night Owls")), (Details().Get(dialog => dialog.BoardScope), Details().Get(dialog => dialog.BoardCommunity)));

        CapturedParameterView<ChartDetailsDialog> Details() => page.FindComponent<Stub<ChartDetailsDialog>>().Instance.Parameters;
    }

    [Fact]
    [Trait("Verifies", "SESSION-019")]
    [Trait("Verifies", "PSCALC-022")]
    public async Task TheJudgmentsOfAPlayOpenItsBreakdownAndThoseOfAStageBreakDoNot()
    {
        var judgements = new JudgementCounts(900, 20, 5, 1, 2, 400);
        _nights.Night(At(6, 1), New(_nights.Chart(ChartType.Single, 20)) with { Kept = row => row with { Judgements = judgements, Source = "csv" } }, New(_nights.Chart(ChartType.Single, 19)),
            _nights.Broken(ChartType.Single, 18)[0] with { Kept = row => row with { Judgements = judgements, Score = null, IsStageBroken = true } });
        var page = Live();
        Assert.Equal(["BUTTON", null, "SPAN"], Rows(page).Select(row => row.QuerySelector(".piu-judge")?.TagName));

        await page.Find(".sn-plays button.piu-judge").ClickAsync(new MouseEventArgs());

        var shown = page.FindComponent<Stub<ScoreBreakdownDialog>>().Instance.Parameters;
        Assert.Equal((true, _nights.Charts[0], 960_000, PhoenixPlate.SuperbGame, false, judgements, "CSV Upload"),
            (shown.Get(dialog => dialog.Visible), shown.Get(dialog => dialog.Chart), shown.Get(dialog => dialog.Score), shown.Get(dialog => dialog.Plate), shown.Get(dialog => dialog.IsBroken), shown.Get(dialog => dialog.Judgements), shown.Get(dialog => dialog.SourceLabel)));
    }

    [Fact]
    [Trait("Verifies", "SESSION-026")]
    public async Task WhatTheHeadlineLeavesOutLeadsToItsPlays()
    {
        var chart = _nights.Chart(ChartType.Single, 18);
        _nights.Night(At(6, 1), New(chart));
        var night = _nights.Night(At(6, 2), [.. Passes(2), Better(chart)]);
        _highlights.Add(new ScoreHighlightRecord(chart.Id, night, Now, HighlightFlags.PumbilityTop50, 23, null));
        var page = Live();
        Assert.Equal("Highlights1", Open(page));

        await page.FindAll(".sn-facts > button")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal("All plays3", Open(page));

        await page.FindAll(".sn-facts > button")[1].ClickAsync(new MouseEventArgs());
        Assert.Equal("Upscores1", Open(page));
    }

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    public void TheSumsSayTheTotalWhatTheSessionAddedAndWhatWasBefore()
    {
        foreach (var day in Enumerable.Range(1, 4)) _nights.Night(At(6, day), Sums(plays: 10, arrows: 300_000, hours: 1.5), Passes(1));
        _nights.Night(At(6, 5), Sums(plays: 55, arrows: 49_649, hours: 1.68), Passes(1));
        _nights.PlaysCountSince = At(6, 1);

        var page = Live();

        Assert.Equal("All 5 sessions together", page.Find(".piu-panel h2").GetAttribute("aria-label"));
        Assert.Equal("Phoenix 2, since 1 June", page.Find(".piu-panel .note").TextContent);
        Assert.Equal(["Arrows Pressed: 1,249,649+: +49,649", "Time Played: 7 h 41 min+: +1 h 41 min, the most of any session", "Plays: 95+: +55, the most of any session", "Days played: 5+: +1"],
            page.FindAll("[data-sum]").Select(sum => string.Join(": ", new[] { ".what", ".to", ".add" }.Select(part => sum.QuerySelector(part)!.TextContent))));
        Assert.Equal(["1", "1", "1", "1", "0.165"], page.FindAll("[data-sum=Arrows] .bars > i").Select(bar => bar.GetAttribute("style")!["--v:".Length..]));
        Assert.Equal(1, page.FindAll("[data-sum=Arrows] .bars > i[data-now]").Count);
    }

    [Fact]
    [Trait("Verifies", "SESSION-030")]
    public void AFirstSessionHasSumsWithoutWhatItAddedAndNothingThatCountsHasNone()
    {
        _nights.Night(At(6, 1), Sums(plays: 13), Passes(1));
        Assert.Equal(["Plays 13+", "Days played 1+"], Live().FindAll("[data-sum]").Select(sum => string.Join(' ', sum.Children.Select(part => part.TextContent))));

        _nights.Night(At(5, 1), Sums(days: 0), Passes(1));
        Assert.Equal(["None this time", "None this time"], Live().FindAll("[data-sum] .add").Select(added => added.TextContent));
    }

    [Fact]
    [Trait("Verifies", "SESSION-022")]
    public async Task EightCardsAreOnAPageTheNewestFirstAndTheOneShownSaysSo()
    {
        foreach (var day in Enumerable.Range(1, 10)) _nights.Night(At(6, day), Passes(1));

        var page = Live();

        Assert.Equal(Enumerable.Range(3, 8).Reverse().Select(number => $"Session {number}"), Cards(page));
        Assert.Equal("10", page.Find(".sn-every .piu-sectionhead .n").TextContent);
        Assert.Equal(["Session 10"], page.FindAll(".piu-sessioncard[aria-current=true] .when > b").Select(title => title.TextContent));
        Assert.Equal("Showing", page.Find(".piu-sessioncard .news > .piu-tag").TextContent);

        await page.Find(".piu-pager [rel=next], .piu-pager .step:last-of-type").ClickAsync(new MouseEventArgs());

        Assert.Equal(["Session 2", "Session 1"], Cards(page));
    }

    [Fact]
    [Trait("Verifies", "SESSION-022")]
    public void ACardShowsItsNightAndItsThreeHardestJackets()
    {
        var hard = _nights.New(ChartType.Double, 22);
        _nights.Night(At(6, 1), [.. Passes(3), .. hard, Better(_nights.Charts[0])]);

        var card = Live().Find(".piu-sessioncard");

        Assert.Equal(2, card.QuerySelectorAll(".piu-nightsky path[style]:not([data-better])").Length);
        Assert.Single(card.QuerySelectorAll(".piu-nightsky path[data-better]"));
        Assert.InRange(card.QuerySelectorAll(".shots > *").Length, 1, 3);
        Assert.Equal("Phoenix 2 import. S15, D22", card.QuerySelector(".meta > small")!.TextContent);
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    public async Task ACardShowsItsSessionOnTopAndLeavesTheCardsOnTheirPage()
    {
        var ids = Enumerable.Range(1, 10).Select(day => _nights.Night(At(6, day), Passes(day))).ToArray();
        var page = Live();
        await page.Find(".piu-pager .step:last-of-type").ClickAsync(new MouseEventArgs());

        await page.Find($".piu-sessioncard[data-session='{ids[1]}']").ClickAsync(new MouseEventArgs());

        Assert.StartsWith("Session 2", page.Find("h1").TextContent, StringComparison.Ordinal);
        Assert.Equal(["Session 2", "Session 1"], Cards(page));
        Assert.Equal("Session 2", page.Find(".piu-sessioncard[aria-current=true] .when > b").TextContent);
        Assert.Equal("All plays2", Open(page));
        Assert.Equal($"/Player/{Reno}/Sessions?session={ids[1]}", JSInterop.Invocations["history.replaceState"][^1].Arguments[2]);
    }

    [Fact]
    [Trait("Verifies", "SESSION-023")]
    public async Task ADayLeavesTheSessionsThatEndedBeforeItAndClearingItBringsAllBack()
    {
        foreach (var day in Enumerable.Range(1, 10)) _nights.Night(At(6, day), Passes(1));
        var page = Live();
        await page.Find(".piu-pager .step:last-of-type").ClickAsync(new MouseEventArgs());

        await JumpToAsync("2026-06-04");
        Assert.Equal(["Session 3", "Session 2", "Session 1"], Cards(page));
        Assert.StartsWith("Session 10", page.Find("h1").TextContent, StringComparison.Ordinal);

        await JumpToAsync("2026-06-01");
        Assert.Empty(Cards(page));
        Assert.Equal(["No sessions here", "Nothing was recorded before that day."], page.FindAll(".sn-every .piu-empty > *").Select(line => line.TextContent));

        await JumpToAsync("");
        Assert.Equal(8, Cards(page).Length);
        Assert.Equal(SessionDays.DayOf(Now).ToString("O"), page.Find(".sn-foot input[type=date]").GetAttribute("max"));

        Task JumpToAsync(string day) => page.Find(".sn-foot input[type=date]").ChangeAsync(new ChangeEventArgs { Value = day });
    }

    [Theory]
    [Trait("Verifies", "SESSION-022")]
    [Trait("Verifies", "SESSION-023")]
    [InlineData(8, 0)]
    [InlineData(9, 1)]
    public void OnePageOfCardsHasNoPagesAndNoDay(int sessions, int there)
    {
        foreach (var day in Enumerable.Range(1, sessions)) _nights.Night(At(6, day), Passes(1));

        var page = Live();

        Assert.Equal((there, there), (page.FindAll(".piu-pager").Count, page.FindAll(".sn-foot input").Count));
    }

    [Fact]
    [Trait("Verifies", "SESSION-031")]
    public async Task ThePlaysFromBeforeSessionsWereKeptAreOneLastCardThatCannotBePressed()
    {
        _nights.BeforeSessions(At(3, 2), Passes(2));
        foreach (var day in Enumerable.Range(1, 9)) _nights.Night(At(6, day), Passes(1));
        var page = Live();
        Assert.Equal(("9", 8), (page.Find(".sn-every .piu-sectionhead .n").TextContent, Cards(page).Length));

        await page.Find(".piu-pager .step:last-of-type").ClickAsync(new MouseEventArgs());

        Assert.Equal(["Session 1", "Before sessions"], Cards(page));
        Assert.Equal([false, true], page.FindAll(".piu-sessioncard").Select(card => card.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "SESSION-031")]
    public void SomebodyWithNothingElseIsShownThemAsTheirOneSession()
    {
        _nights.BeforeSessions(At(3, 2), Passes(640));

        var page = Live();

        Assert.Equal(("Before sessions were kept, Mon 2 Mar", "640 new passes"), (page.Find("h1").TextContent, page.Find(".sn-head > .piu-num").TextContent));
        Assert.Equal(["Before sessions"], Cards(page));
        Assert.Empty(page.FindAll(".sn-every .piu-sectionhead .n"));
        Assert.Equal(("The count starts here", 8), (page.Find(".piu-panel h2").GetAttribute("aria-label"), Rows(page).Count));
    }

    [Fact]
    [Trait("Verifies", "SESSION-022")]
    [Trait("Verifies", "SESSION-008")]
    public async Task ACardSaysItsSessionIsStillBeingWorkedOutAlsoWhileAnotherIsShown()
    {
        var older = _nights.Night(At(6, 1), Passes(1));
        var newest = _nights.Night(At(6, 2), Passes(1));
        _highlights.Add(new ScoreHighlightRecord(_nights.Charts[0].Id, older, Now, HighlightFlags.PumbilityTop50, 15, null));
        _stored.Add(new ScoreSessionRecord(newest, Reno, MixEnum.Phoenix2, "officialImport", null, null, Now.AddMinutes(-3), Now.AddMinutes(-2), 1, 1, 0));
        var page = Live();

        Assert.Equal(["Still being worked out", "Up to Single 15"], News());
        await page.Find($".piu-sessioncard[data-session='{older}']").ClickAsync(new MouseEventArgs());
        Assert.Equal(["Still being worked out", "Up to Single 15"], News());

        _highlights.Add(new ScoreHighlightRecord(_nights.Charts[1].Id, newest, Now, HighlightFlags.PumbilityTop50, 15, null));
        await _hub.PublishAsync(UiTopics.User(Reno), ScoreHighlightsCapturedEvent.Create(Now, Reno, MixEnum.Phoenix2, newest, []));
        Assert.Equal(["1 more Single 15", "Up to Single 15"], News());

        string[] News() => page.FindAll(".piu-sessioncard").Select(card => card.QuerySelector(".news > b")?.TextContent ?? "").ToArray();
    }

    [Theory]
    [Trait("Verifies", "BUILTON-010")]
    [InlineData(4, 4, 0, null, null)]
    [InlineData(5, 5, 1, "Show 1 more", null)]
    [InlineData(6, 6, 2, "Show 2 more", null)]
    [InlineData(9, 6, 2, "Show 5 more", "Show 3 more")]
    public async Task FourCardsStandAtFirstOnAPhoneAndSixWhereItIsWider(int cards, int atFirst, int lateOnAPhone, string? few, string? lots)
    {
        ANightThatMoved(cards);
        var page = Live();

        Assert.Equal((atFirst, lateOnAPhone), (page.FindAll(".sn-built > .piu-built").Count, page.FindAll(".sn-built > [data-late]").Count));
        var button = page.FindAll(".sn-built + .sn-after [data-sn-more]").SingleOrDefault();
        Assert.Equal((few, lots), (button?.QuerySelector(".few")?.TextContent, button?.QuerySelector(".lots")?.TextContent));
        Assert.Equal(few != null && lots == null, button?.HasAttribute("data-few") ?? false);
        if (button == null) return;

        await button.ClickAsync(new MouseEventArgs());

        Assert.Equal((cards, 0, 0), (page.FindAll(".sn-built > .piu-built").Count, page.FindAll(".sn-built > [data-late]").Count, page.FindAll(".sn-built + .sn-after").Count));

        await page.Find(".ways [aria-label='Session before']").ClickAsync(new MouseEventArgs());
        await page.Find(".ways .piu-btn").ClickAsync(new MouseEventArgs());
        Assert.Equal(atFirst, page.FindAll(".sn-built > .piu-built").Count);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    [Trait("Verifies", "BUILTON-002")]
    public void TheCardsStandDirectlyInTheirGridAndOnlyTheFirstIsLarge()
    {
        ANightThatMoved(9);

        var cards = Live().FindAll(".sn-built > .piu-built");

        Assert.Equal(["large", null, null, null, null, null], cards.Select(card => card.GetAttribute("data-size") is "large" ? "large" : null));
        Assert.Equal("What it built onon Phoenix 2", Live().Find("section:has(.sn-built) .piu-sectionhead .line").TextContent);
        Assert.All(cards, card => Assert.NotEmpty(card.QuerySelector(".art")!.Children));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void ASessionThatMovedNothingHasNoSuchPart()
    {
        _nights.Night(At(6, 1), Passes(3));
        _nights.Night(At(6, 9), new Play(_nights.Charts[0].Id, ScoreEventClassification.Played));

        var page = Live();

        Assert.Empty(page.FindAll(".sn-built"));
        Assert.Equal("A Song S15 once more.", page.Find(".piu-lede").TextContent);
        Assert.Equal(["A Song S15 again", "Up to Single 15"], page.FindAll(".piu-sessioncard .news > b").Select(news => news.TextContent));
    }

    private void ANightThatMoved(int cards)
    {
        var tried = Enumerable.Range(0, 3).Select(_ => _nights.Chart(ChartType.Single, 15)).ToArray();
        var known = Passes(9);
        _nights.Night(At(6, 1), [.. known, .. tried.Select(Fail)]);
        var night = _nights.Night(At(6, 9), [.. tried.Select(New), .. cards > 4 ? new[] { Better(_nights.Charts[3]) } : []]);
        _nights.Moved(night, MilestoneKind.TitleCompleted, null, null, title: "SCROOGE");
        if (cards > 5) _nights.Moved(night, MilestoneKind.FolderProgress, null, null, "S15|80|AA|60|");
        if (cards > 6) _nights.Moved(night, MilestoneKind.SinglesPumbilityGain, 5_000, 5_700);
        if (cards > 7) _nights.Moved(night, MilestoneKind.SinglesCompetitiveGain, 14.8, 15.1);
        if (cards > 8) _nights.Moved(night, MilestoneKind.PumbilityGain, 17_190, 17_210);
    }

    [Fact]
    [Trait("Verifies", "SESSION-021")]
    [Trait("Verifies", "MOMREC-015")]
    [Trait("Verifies", "MOMREC-016")]
    public void ASessionShapedStretchHasACalloutAndTheLink()
    {
        _nights.Night(At(6, 1), Passes(1));
        _march = new MoMOnRamp(Board, null, new MoMSessionCandidate(Board, ChartType.Double, 31, TimeSpan.FromMinutes(61.5), TimeSpan.FromMinutes(43.5), At(6, 1, 18, 59), At(6, 1, 20, 44), 2));

        var page = Live();

        Assert.Equal("This looks like a March of Murlocs session.", page.Find(".piu-notice b").TextContent);
        Assert.Equal("Doubles, 6:59 pm to 8:44 pm. 31 charts, 1:01:30 of songs, 43:30 rest in 1:45, 2 stage breaks.", page.Find(".piu-notice p").TextContent);
        Assert.Equal([$"/MarchOfMurlocs/Record/{Board}", $"/MarchOfMurlocs/Record/{Board}"], page.FindAll("a[href*=MarchOfMurlocs]").Select(link => link.GetAttribute("href")));
        Assert.Equal("Record as a March of Murlocs session", page.Find(".sn-after a").TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "SESSION-021")]
    [Trait("Verifies", "MOMREC-015")]
    public void ASessionAlreadyOnABoardSaysItsPlaceAndNothingElse()
    {
        _nights.Night(At(6, 1), Passes(1));
        var recorded = Guid.NewGuid();
        _march = new MoMOnRamp(Board, new MoMRecordedNight(recorded, ChartType.Double, 3, 12, 398_150), null);

        var page = Live();

        var chip = Assert.Single(page.FindAll("a[href*=MarchOfMurlocs]"));
        Assert.Equal(("March of Murlocs session: 3rd on Doubles · 398,150 points", $"/MarchOfMurlocs/Session/{recorded}"), (chip.TextContent.Trim(), chip.GetAttribute("href")));
        Assert.Empty(page.FindAll(".piu-notice"));
    }

    [Fact]
    [Trait("Verifies", "SESSION-021")]
    [Trait("Verifies", "SESSION-016")]
    public void SomebodyElseIsOfferedNothingAndNeverReadsYou()
    {
        var night = _nights.Night(At(6, 1), Passes(1));
        _highlights.Add(new ScoreHighlightRecord(_nights.Charts[0].Id, night, Now, HighlightFlags.PumbilityTop50, 15, null, new HighlightDetail(PumbilityGain: 3)));
        _standings[new ScoreOnChart(_nights.Charts[0].Id, 960_000)] = Fourth(Source(PeerSourceKind.CompetitiveLevel));
        _march = new MoMOnRamp(Board, null, new MoMSessionCandidate(Board, ChartType.Double, 31, TimeSpan.FromMinutes(61.5), TimeSpan.FromMinutes(43.5), Now, Now, 2));

        var page = Live(isYours: false);

        Assert.DoesNotMatch(@"\b[Yy]ours?\b|\b[Yy]ou\b", page.Markup);
        Assert.Empty(page.FindAll("a[href*=MarchOfMurlocs]"));
        Assert.Equal("#4 of 10 peers", page.Find(".peers > button").TextContent);
        Assert.Contains("--score", page.Find(".sn-plays span.piu-score").GetAttribute("style"), StringComparison.Ordinal);
        Mediator.Verify(m => m.Send(It.IsAny<DetectMoMSessionQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SESSION-032")]
    public void AnOldMixHasItsPlaysAndCardsAndNoRoomForPeers()
    {
        var xx = new SkylineNights(MixEnum.XX);
        xx.BeforeSessions(At(3, 2), New(xx.Chart(ChartType.Single, 15)) with { Kept = row => row with { Score = null, Plate = null } });
        Answer<GetSessionHistoryQuery, SessionHistory>(_ => xx.History);
        Answer<GetChartsQuery, IEnumerable<Chart>>(_ => xx.Charts);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.XX);

        var page = Live();

        Assert.Equal((1, 0, 0), (Rows(page).Count, page.FindAll(".peers").Count, page.FindAll(".sn-plays .piu-help-mark").Count));
        Assert.Equal(["Before sessions"], Cards(page));
        Mediator.Verify(m => m.Send(It.IsAny<GetPeerStandingsForScoresQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
