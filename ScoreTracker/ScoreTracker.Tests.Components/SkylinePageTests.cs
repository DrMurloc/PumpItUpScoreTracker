using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.SessionsPage;
using ScoreTracker.Web.Pages.Progress;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SkylinePageTests : ComponentTestBase
{
    private static readonly Guid Reno = Guid.NewGuid();
    private const string StillBeingWorkedOut = "What they moved is still being worked out.";

    private static readonly DateTimeOffset Now = new(2026, 7, 13, 0, 0, 0, TimeSpan.Zero);

    private readonly UiNotificationHub _hub = new();
    private readonly Dictionary<MixEnum, SkylineNights> _played = [];
    private readonly List<ScoreSessionRecord> _stored = [];
    private readonly List<ScoreHighlightRecord> _highlights = [];
    private readonly DefaultHttpContext _request = new();
    private MixEnum? _newestOn;
    private bool _isPublic = true;

    public SkylinePageTests()
    {
        Services.AddSingleton<IUiNotificationHub>(_hub);
        Services.AddTheImport(Mock.Of<IImportCredentialClientStore>());
        TheMixInViewIs(MixEnum.Phoenix2);
        Answer<GetUserByIdQuery, User?>(asked => asked.UserId == Reno ? Player(Reno, "Reno", _isPublic) : null);
        Answer<GetSessionHistoryQuery, SessionHistory>(asked => _played.GetValueOrDefault(asked.Mix)?.History ?? SessionHistory.Empty);
        Answer<GetChartsQuery, IEnumerable<Chart>>(asked => _played.GetValueOrDefault(asked.Mix)?.ChartsFor(asked) ?? []);
        Answer<GetPlayerMilestonesQuery, IEnumerable<PlayerMilestoneRecord>>(asked => _played.GetValueOrDefault(asked.Mix)?.Milestones ?? []);
        Answer<GetUserUiSettingsQuery, IDictionary<string, string>>(_ => new Dictionary<string, string>());
        Answer<GetPlayerStatsQuery, PlayerStatsRecord>(asked => Stats(_played.GetValueOrDefault(asked.Mix)?.Milestones.LastOrDefault(each => each.Kind == MilestoneKind.PumbilityGain)?.NewValue ?? 0));
        Answer<GetScoreSessionsQuery, IReadOnlyList<ScoreSessionRecord>>(_ => _stored);
        Answer<GetScoreHighlightsQuery, IEnumerable<ScoreHighlightRecord>>(_ => _highlights);
        Answer<GetTitleRarityQuery, TitleRarityRecord>(_ => new TitleRarityRecord(new Dictionary<Name, int>(), 0));
        Answer<GetRecentSessionsQuery, RecentSessionsPage>(_ => _newestOn is { } mix ? new RecentSessionsPage(1, [_played[mix].History.Sessions.Append(_played[mix].History.BeforeSessions!).First().Group]) : new RecentSessionsPage(0, []));
    }

    private static User Player(Guid id, string name, bool isPublic) => new(id, Name.From(name), isPublic, null, new Uri("https://piu.test/avatar.png"), null);

    private void Answer<TAsked, TAnswer>(Func<TAsked, TAnswer> answer) where TAsked : IRequest<TAnswer> =>
        Mediator.Setup(m => m.Send(It.IsAny<TAsked>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<TAnswer> asked, CancellationToken _) => answer((TAsked)asked));

    private void TheMixInViewIs(MixEnum mix) => UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

    private void SignedInAs(Guid id)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Player(id, "Reader", true));
    }

    private SkylineNights Played(MixEnum mix = MixEnum.Phoenix2) => _played[mix] = new SkylineNights(mix);

    private Guid ANight(MixEnum mix, int day, int passes)
    {
        var nights = _played.GetValueOrDefault(mix) ?? Played(mix);
        var id = nights.Night(At(6, day), nights.New(ChartType.Single, 15, passes));
        _stored.Add(new ScoreSessionRecord(id, Reno, mix, "officialImport", null, null, At(6, day), At(6, day), passes, passes, 0));
        return id;
    }

    private Guid[] FourNightsThatMovedNothing() => Enumerable.Range(1, 4).Select(day => ANight(MixEnum.Phoenix2, day, day)).ToArray();

    private Guid[] FourNights()
    {
        var ids = FourNightsThatMovedNothing();
        for (var at = 0; at < 4; at++) _played[MixEnum.Phoenix2].Moved(ids[at], MilestoneKind.PumbilityGain, 17_000 + at * 10, 17_010 + at * 10);
        return ids;
    }

    private string Address => Services.GetRequiredService<FakeNavigationManager>().Uri;

    private void Opens(Guid? session) => Services.GetRequiredService<FakeNavigationManager>().NavigateTo($"/Player/{Reno}/Sessions{(session is { } id ? $"?session={id}" : "")}");

    private IRenderedComponent<PlayerSessionsPage> FirstResponse(Guid? session = null)
    {
        this.RenderStatic();
        ComponentFactories.AddStub<LiveSessions>("<live></live>");
        ComponentFactories.AddStub<PlayerSessions>("<today></today>");
        Opens(session);
        return RenderComponent<PlayerSessionsPage>(p => p.Add(page => page.UserIdParam, Reno).AddCascadingValue<HttpContext>(_request));
    }

    private IRenderedComponent<LiveSessions> Live(Guid? session = null)
    {
        this.RenderInteractive();
        Opens(session);
        return RenderComponent<LiveSessions>(p => p.Add(page => page.Player, Reno));
    }

    private static string Title(IRenderedFragment page) => page.Find("h1").TextContent;

    private static string Lede(IRenderedFragment page) => page.Find(".piu-lede").TextContent;

    private static string Headline(IRenderedFragment page) => page.Find(".sn-head > .piu-num").TextContent;

    private static IElement Way(IRenderedFragment page, string label) => page.Find($".ways [aria-label='{label}']");

    [Fact]
    [Trait("Verifies", "TOGGLE-003")]
    public void WithTheToggleOffThePageIsTodays()
    {
        FourNights();

        var page = FirstResponse();

        page.MarkupMatches("<today></today>");
        Assert.False(_request.Response.Headers.ContainsKey("X-Robots-Tag"));
        Mediator.Verify(m => m.Send(It.IsAny<GetSessionHistoryQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SESSION-025")]
    [Trait("Verifies", "SESSION-029")]
    public void TheFirstResponseHoldsTheHeadlineTheNumbersTheTowersAndTheBars()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        var ids = FourNights();

        var page = FirstResponse();

        Assert.Equal(("Session 4, Thu 4 Jun", "4 new passes"), (Title(page), Headline(page)));
        Assert.Equal(["4 plays"], page.FindAll(".sn-facts > button").Select(fact => fact.TextContent));
        Assert.Equal("17,040", page.Find("[data-number=Pumbility] .n > b").TextContent);
        Assert.Equal(["Single 15: 10 passed, 4 new"], page.FindAll("button.tower > .piu-hide").Select(tower => tower.TextContent));
        Assert.Equal("10 charts passed on Phoenix 2", page.Find(".sn-total > p > span").TextContent);
        Assert.Equal(4, page.FindAll(".piu-strip .bars > i").Count);
        Assert.Equal(["1", "3", "6", "10"], JsonSerializer.Deserialize<string[]>(page.Find("[data-sn-totals]").GetAttribute("data-sn-totals")!));
        Assert.Equal(ids, JsonSerializer.Deserialize<Guid[]>(page.Find("[data-sn-sessions]").GetAttribute("data-sn-sessions")!));
        Assert.Single(page.FindAll("live"));
        Assert.Equal("noindex", _request.Response.Headers["X-Robots-Tag"]);
    }

    [Fact]
    [Trait("Verifies", "SESSION-025")]
    public void BeforeTheConnectionIsUpTheWaysAreLinksAndTheBarsWorkByThemselves()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        var ids = FourNights();

        var page = FirstResponse(ids[1]);

        string To(int at) => $"/Player/{Reno}/Sessions?session={ids[at]}";
        Assert.Equal([To(3), To(0), To(2)], page.FindAll(".ways a").Select(way => way.GetAttribute("href")));
        Assert.True(page.Find(".piu-strip").HasAttribute("data-local"));
        Assert.True(page.Find(".piu-skyline").HasAttribute("data-live"));
    }

    [Theory]
    [Trait("Verifies", "SESSION-001")]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void AnybodyElseLeavesAPrivatePageWithoutLearningWhoseItIsSignedInOrNot(bool isSignedIn, bool isTheFirstResponse)
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        _isPublic = false;
        FourNights();
        if (isSignedIn) SignedInAs(Guid.NewGuid());
        else CurrentUser.SetupGet(c => c.User).Throws<UserNotLoggedInException>();

        IRenderedFragment page = isTheFirstResponse ? FirstResponse() : Live();

        page.MarkupMatches("");
        Assert.EndsWith("/", Address);
        Assert.DoesNotContain("Player", Address);
    }

    [Fact]
    [Trait("Verifies", "SESSION-025")]
    public void TheLivePageDrawsWhatTheFirstScreenDrewAndNothingThatWouldMoveIt()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        FourNights();

        var live = Drawn(Live());
        var first = Drawn(FirstResponse());

        Assert.Contains("piu-hide: Single 15: 10 passed, 4 new", first);
        Assert.Equal(first, live);

        static string[] Drawn(IRenderedFragment page) => page.FindAll(".sn-all *").Where(each => each.Closest("dialog, style") == null)
            .Select(each => $"{each.ClassName}: {(each.ChildElementCount == 0 ? each.TextContent.Trim() : "")}").ToArray();
    }

    [Theory]
    [Trait("Verifies", "SESSION-001")]
    [InlineData(true)]
    [InlineData(false)]
    public void ThePageSaysWhoseItIsToAnybodyButThePlayer(bool isTheirs)
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        _isPublic = !isTheirs;
        FourNights();
        SignedInAs(isTheirs ? Reno : Guid.NewGuid());

        var page = FirstResponse();

        Assert.Equal(isTheirs ? [] : ["Reno"], page.FindAll(".sn-head > .who .name").Select(name => name.TextContent));
        Assert.Equal(isTheirs ? 1 : 0, page.FindAll(".piu-strip .bars > i[data-next]").Count);
    }

    [Fact]
    [Trait("Verifies", "SESSION-024")]
    public void ThePageShowsTheMixOfTheLinkElseTheOneInViewElseTheNewestSessions()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        var phoenix = ANight(MixEnum.Phoenix, 3, 2);
        ANight(MixEnum.Phoenix, 9, 5);
        ANight(MixEnum.Phoenix2, 1, 1);
        _newestOn = MixEnum.Phoenix;

        Assert.Equal("2 charts passed on Phoenix", Total(FirstResponse(phoenix)));
        Assert.Equal("1 charts passed on Phoenix 2", Total(FirstResponse()));
        TheMixInViewIs(MixEnum.Rise);
        Assert.Equal("7 charts passed on Phoenix", Total(FirstResponse()));

        static string Total(IRenderedFragment page) => page.Find(".sn-total > p > span").TextContent;
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    public void ALinkToTheFirstImportOfANightOpensTheWholeNight()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        var ids = FourNights();

        var page = FirstResponse(_played[MixEnum.Phoenix2].FirstImportOf(ids[1]));

        Assert.Equal(("Session 2, Tue 2 Jun", "2 new passes"), (Title(page), Headline(page)));
        Assert.Empty(page.FindAll(".piu-notice"));
    }

    [Fact]
    [Trait("Verifies", "SESSION-005")]
    public void ALinkToAnUndoneSessionSaysSoOverTheNewestOne()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        FourNights();

        var page = FirstResponse(Guid.NewGuid());

        Assert.Equal("That session was undone, so it no longer exists. Showing the most recent one instead.", page.Find(".piu-notice p").TextContent);
        Assert.StartsWith("Session 4", Title(page));
    }

    [Theory]
    [Trait("Verifies", "SESSION-025")]
    [InlineData(false, "Reno has not imported any scores yet. Once they do, every chart passed is a light here.")]
    [InlineData(true)]
    public void SomebodyWithoutASessionOnAnyMixHasDarkTowers(bool isTheirs, params string[] says)
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        if (isTheirs)
        {
            SignedInAs(Reno);
            TheMixInViewIs(MixEnum.Rise);
        }

        var page = FirstResponse();

        Assert.Equal(("Sessions", "No sessions yet"), (Title(page), Headline(page)));
        Assert.Equal(says, page.FindAll(".piu-lede").Select(lede => lede.TextContent));
        Assert.Equal("first", page.Find(".piu-skyline").GetAttribute("data-load"));
        Assert.Empty(page.FindAll(".sn-tile, .piu-strip, .sn-total"));
    }

    [Fact]
    [Trait("Verifies", "SESSION-032")]
    public void AnOldMixHasItsTowersAndNoNumberAndNothingSaysSo()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        TheMixInViewIs(MixEnum.XX);
        var xx = Played(MixEnum.XX);
        xx.BeforeSessions(At(3, 2), xx.New(ChartType.Single, 15, 3));

        var page = FirstResponse();

        Assert.Equal(("Before sessions were kept, Mon 2 Mar", "3 new passes"), (Title(page), Headline(page)));
        Assert.Empty(page.FindAll(".sn-tile, .piu-strip, .ways, .piu-notice"));
        Assert.Equal(("Where it starts", "This is where it starts. The highest is Single 15."), (page.Find("section:has(.sn-built) h2").TextContent, Lede(page)));
        Assert.Equal("3 charts passed on XX", page.Find(".sn-total > p > span").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayerMilestonesQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SESSION-008")]
    public void WhileASessionIsWorkedOutTheNumbersStandWhereTheOneBeforeLeftThem()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        FourNights();
        var justNow = ANight(MixEnum.Phoenix2, 9, 3);
        _stored[^1] = _stored[^1] with { LastActivityAt = Now.AddMinutes(-4) };

        var page = FirstResponse();

        Assert.Equal(("Session 5, Tue 9 Jun", "3 new passes"), (Title(page), Headline(page)));
        Assert.Equal(StillBeingWorkedOut, Lede(page));
        Assert.Equal(("What it built on", "Titles, PUMBILITY, folders and places are being worked out. This page fills in by itself."), (page.Find("section:has(.sn-built) h2").TextContent, page.Find("section:has(.sn-built) .note").TextContent));
        Assert.Equal((4, 0), (page.FindAll(".sn-built > .piu-skel").Count, page.FindAll(".sn-built > .piu-built").Count));
        Assert.Equal(["17,040"], page.FindAll(".sn-tile .n").Select(number => number.TextContent));
        Assert.Equal(["Before this session"], page.FindAll(".sn-tile small").Select(note => note.TextContent));
        Assert.Empty(page.FindAll(".sn-tile .piu-climb i[data-now]"));
        Assert.Equal("Single 15: 13 passed, 3 new", page.Find("button.tower > .piu-hide").TextContent);

        _highlights.Add(new ScoreHighlightRecord(Guid.NewGuid(), justNow, Now, HighlightFlags.PumbilityTop50, 15, null));
        Assert.NotEqual(StillBeingWorkedOut, Lede(FirstResponse()));
        Assert.Single(FirstResponse().FindAll(".sn-built > .piu-built"));
    }

    [Theory]
    [Trait("Verifies", "SESSION-008")]
    [InlineData(-6, "officialImport")]
    [InlineData(-1, ScoreJournalEntry.PlaysApiSourcePrefix + "tool")]
    public void AnOldSessionAndASittingThatIsStillOpenAreNotWorkedOut(int minutes, string source)
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        ANight(MixEnum.Phoenix2, 9, 3);
        _stored[0] = _stored[0] with { LastActivityAt = Now.AddMinutes(minutes), Source = source, NewCount = 0 };

        Assert.NotEqual(StillBeingWorkedOut, Lede(FirstResponse()));
    }

    [Fact]
    [Trait("Verifies", "SESSION-008")]
    public void ASessionThatMovedNothingAndIsMarkedAsWorkedThroughIsNotWorkedOut()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        ANight(MixEnum.Phoenix2, 9, 3);
        _stored[0] = _stored[0] with { LastActivityAt = Now.AddMinutes(-1) };
        Assert.Equal(StillBeingWorkedOut, Lede(FirstResponse()));

        _stored[0] = _stored[0] with { ProcessedAt = Now.AddMinutes(-1) };

        Assert.NotEqual(StillBeingWorkedOut, Lede(FirstResponse()));
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public void PlaysOnGhostChartsAreAmongThePlaysAndOutsideTheTowers()
    {
        Toggles.Set(FeatureToggle.Skyline, FeatureState.Live);
        var nights = Played();
        nights.Night(At(6, 1), [.. nights.New(ChartType.Single, 15), New(nights.Ghost(ChartType.HalfDouble, 21, "Conflict"))]);

        var page = FirstResponse();

        Assert.Equal(("The first 2 passes", "1 charts passed on Phoenix 2"), (Headline(page), page.Find(".sn-total > p > span").TextContent));
        Assert.Equal(["Single 15: 1 passed, 1 new"], page.FindAll("button.tower > .piu-hide").Select(tower => tower.TextContent));
        Assert.Equal(2, page.FindAll(".sn-plays .piu-chartrow").Count);
        Assert.Contains(page.FindAll(".sn-plays .piu-chartrow .name"), name => name.TextContent.Contains("Conflict", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "SESSION-029")]
    [Trait("Verifies", "SESSION-004")]
    public async Task TheWaysGoFromSessionToSessionInPlace()
    {
        var ids = FourNights();
        var page = Live();
        Assert.Empty(page.FindAll(".ways .piu-btn"));
        Assert.True(Way(page, "Session after").HasAttribute("disabled"));

        await Way(page, "Session before").ClickAsync(new MouseEventArgs());
        await Way(page, "Session before").ClickAsync(new MouseEventArgs());

        Assert.Equal(("Session 2, Tue 2 Jun", "2 new passes"), (Title(page), Headline(page)));
        Assert.Equal("17,020", page.Find("[data-number=Pumbility] .n > b").TextContent);
        Assert.Equal(("1", "1"), (page.Find(".piu-skyline").GetAttribute("data-at"), page.Find(".piu-strip").GetAttribute("data-holds")));
        Assert.Equal("Showing Session 2, 2 Jun: 2 new passes", page.Find("[role=status].piu-hide").TextContent);
        Assert.Equal($"/Player/{Reno}/Sessions?session={ids[1]}", JSInterop.Invocations["history.replaceState"][^1].Arguments[2]);
        Mediator.Verify(m => m.Send(It.IsAny<GetSessionHistoryQuery>(), It.IsAny<CancellationToken>()), Times.Once);

        await page.Find(".ways .piu-btn").ClickAsync(new MouseEventArgs());

        Assert.StartsWith("Session 4", Title(page));
        Assert.Empty(page.FindAll(".ways .piu-btn"));
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    public async Task LettingGoOfABarShowsItsSessionAndTheLastPickWins()
    {
        FourNightsThatMovedNothing();
        var page = Live();
        var answers = new Queue<TaskCompletionSource<IReadOnlyList<ScoreSessionRecord>>>([new(), new()]);
        var asked = answers.ToArray();
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreSessionsQuery>(), It.IsAny<CancellationToken>())).Returns(() => answers.Dequeue().Task);

        var first = page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = "0" });
        var second = page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 2, To = "1" });
        var third = page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 3, To = "2" });
        asked[0].SetResult([]);
        asked[1].SetResult([]);
        await Task.WhenAll(first, second, third);

        Assert.StartsWith("Session 3", Title(page));
        Assert.Empty(answers);
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    public async Task PickingTheOneThatIsStillShownTakesTheLastPickBack()
    {
        FourNightsThatMovedNothing();
        var page = Live();
        var slow = new TaskCompletionSource<IReadOnlyList<ScoreSessionRecord>>();
        Mediator.SetupSequence(m => m.Send(It.IsAny<GetScoreSessionsQuery>(), It.IsAny<CancellationToken>())).Returns(slow.Task).ReturnsAsync([]);

        var away = page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = "0" });
        var back = page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 2, To = "3" });
        slow.SetResult([]);
        await Task.WhenAll(away, back);

        Assert.StartsWith("Session 4", Title(page));
        Assert.Equal(("2", "3"), (page.Find(".piu-strip").GetAttribute("data-hears"), page.Find(".piu-strip").GetAttribute("data-holds")));
    }

    [Fact]
    [Trait("Verifies", "SESSION-004")]
    public async Task ThePlaysFromBeforeSessionsWereKeptCannotBePicked()
    {
        FourNights();
        _played[MixEnum.Phoenix2].BeforeSessions(At(3, 2), _played[MixEnum.Phoenix2].New(ChartType.Single, 15));
        var page = Live();

        await page.Find(".piu-strip").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, To = "0" });

        Assert.StartsWith("Session 4", Title(page));
        Assert.Equal(("1", "4"), (page.Find(".piu-strip").GetAttribute("data-hears"), page.Find(".piu-strip").GetAttribute("data-holds")));
        Assert.Contains("Those plays are from before sessions were kept.", JSInterop.Invocations.SelectMany(call => call.Arguments).Select(argument => argument is null ? "" : JsonSerializer.Serialize(argument)).Aggregate("", string.Concat));
    }

    [Theory]
    [Trait("Verifies", "SESSION-009")]
    [InlineData(false, "Session 5")]
    [InlineData(true, "Session 2")]
    public async Task YourOwnPageCatchesUpWhenTheHighlightsAreWritten(bool isLookingBack, string shows)
    {
        SignedInAs(Reno);
        var ids = FourNights();
        var page = Live(isLookingBack ? ids[1] : null);

        var newest = ANight(MixEnum.Phoenix2, 9, 3);
        _played[MixEnum.Phoenix2].Moved(newest, MilestoneKind.PumbilityGain, 17_040, 17_055);
        await _hub.PublishAsync(UiTopics.User(Reno), ScoreHighlightsCapturedEvent.Create(Now, Reno, MixEnum.Phoenix2, newest, []));

        Assert.StartsWith(shows, Title(page));
        Assert.Equal(5 + 1, page.FindAll(".piu-strip .bars > i").Count);
    }

    [Fact]
    [Trait("Verifies", "SESSION-009")]
    public async Task SomebodyElsesPageStaysAsItIsUntilItIsOpenedAgain()
    {
        FourNights();
        var page = Live();

        ANight(MixEnum.Phoenix2, 9, 3);
        await _hub.PublishAsync(UiTopics.User(Reno), ScoreHighlightsCapturedEvent.Create(Now, Reno, MixEnum.Phoenix2, null, []));

        Assert.StartsWith("Session 4", Title(page));
    }

    [Theory]
    [Trait("Verifies", "SESSION-029")]
    [InlineData(1, 0, 0)]
    [InlineData(2, 2, 0)]
    [InlineData(3, 3, 2)]
    public void OneSessionHasNoBarsAndTwoHaveNothingToPlay(int sessions, int bars, int buttons)
    {
        foreach (var day in Enumerable.Range(1, sessions)) ANight(MixEnum.Phoenix2, day, 2);

        var page = Live();

        Assert.Equal((bars, buttons), (page.FindAll(".piu-strip .bars > i").Count, page.FindAll(".sn-total > .play > button").Count));
        Assert.Equal(sessions > 1 ? 1 : 0, page.FindAll(".ways").Count);
    }
}
