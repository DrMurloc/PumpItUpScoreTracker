using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Components.Theming;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Web.Components.Account;
using ScoreTracker.Web.Components.Account.Settings;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services.Theming;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class AccountPageTests : AccountTestBase
{
    private static readonly Guid NorCal = Guid.NewGuid();
    private static readonly Guid Brazil = Guid.NewGuid();
    private static readonly Guid World = Guid.NewGuid();

    private static string[] Rows(IRenderedFragment page) => page.FindAll(".ac-list .piu-listrow")
        .Select(row => $"{row.GetAttribute("data-row")}: {row.QuerySelector(".title")!.TextContent} | {row.QuerySelector(".note")!.TextContent.Trim()}").ToArray();

    private static string Answer(IRenderedFragment page, string name) => page.Find($"[data-row={name}] .note").TextContent.Trim();

    private static string[] OpenRows(IRenderedFragment page) => page.FindAll(".ac-list [data-open]").Select(row => row.GetAttribute("data-row")!).ToArray();

    private void IAmIn(params CommunityOverviewRecord[] communities) =>
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(communities);

    [Fact]
    [Trait("Verifies", "ACCOUNT-019")]
    public void AnOrdinaryPlayersListAnswersAllTwelve()
    {
        Tools = new[] { "Arrow Count", "PIU Tracker", "Rank Bot" };
        Logins = new[] { "PiuGame", "Discord", "PiuGame" };
        Token = Guid.NewGuid();
        Settings[PeerSourceSelection.SettingKey] = new PeerSourceSelection(true, true, true, new HashSet<Guid> { World, Brazil, NorCal, Guid.NewGuid() }).Serialize();
        Settings[ScoreColorSettings.SettingKey] = new ScoreColorSettings(ScoreColorSystem.Podium, GlowRule.TopPlaces, 3).Serialize();
        Settings[HardmodeOptIn.SettingKey] = "true";
        Settings[RiseLink.SettingKey] = "True";
        Settings[MixThemes.OverrideSettingKey] = "XX";
        Settings["Culture"] = "ko-KR";
        IAmIn(new CommunityOverviewRecord("World", CommunityPrivacyType.Public, 900, true, World),
            new CommunityOverviewRecord("Brazil", CommunityPrivacyType.Public, 90, true, Brazil),
            new CommunityOverviewRecord("NorCal Pump", CommunityPrivacyType.Private, 12, false, NorCal));

        var page = Open();

        Assert.Equal(new[]
        {
            "name: Your name and picture | NIGHTJAR, Brazil",
            "visibility: Who can see you | Public, so everyone",
            "tools: Community tools | 3 tools reading now",
            "peers: Your peers | Rivals, NorCal Pump, Brazil, World, Competitive level (peers), PUMBILITY peers",
            "colors: Score colors and glow | Podium, top 3 glow",
            "hardmode: Hardmode | Shown on your sessions, Discord cards and highlights",
            "rise: RISE songs | RISE linked",
            "data: Your data | Download, undo an import, delete",
            "theme: Site colors | Always XX",
            "language: Language | 한국어",
            "signin: Ways to sign in | Discord, PIUGAME",
            "api: For your own programs | You have an API token"
        }, Rows(page));
        Assert.Equal(new[] { "You and other players", "Your scores", "Site and account" }, page.FindAll(".ac-list h2").Select(h => h.TextContent.Trim()));
        Assert.Contains($"Id: {MyId}", page.Find(".ac-id").TextContent);
        Assert.Equal("Used Primarily for debugging", page.Find(".ac-id [data-tip]").GetAttribute("data-tip"));
        Assert.Equal((MyId.ToString(), "Copied to Clipboard!"), (page.Find(".ac-id button").GetAttribute("data-copy"), page.Find(".ac-id button").GetAttribute("data-said")));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-019")]
    public void ANewPlayersListAnswersAllTwelve()
    {
        Me = Me with { IsPublic = false, Country = null, GameTag = null };
        Logins = new[] { "Google" };

        var page = Open();

        Assert.Equal(new[]
        {
            "name: Your name and picture | NIGHTJAR",
            "visibility: Who can see you | Private",
            "tools: Community tools | Nothing is shared with tools",
            "peers: Your peers | Competitive level (peers)",
            "colors: Score colors and glow | Judgement spectrum, top 10% glows",
            "hardmode: Hardmode | Not shown",
            "rise: RISE songs | Not linked, so those songs are left out",
            "data: Your data | Download, undo an import, delete",
            "theme: Site colors | Match Current Mix",
            "language: Language | Automatic, English now",
            "signin: Ways to sign in | Google is your only way in",
            "api: For your own programs | No API token"
        }, Rows(page));
        Assert.NotNull(page.Find("[data-row=signin] .ac-warns .piu-icon"));
        Assert.Single(page.FindAll(".ac-warns"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-019")]
    public void NobodyTickedAndOneToolAreSaidAsWell()
    {
        Tools = new[] { "Rank Bot" };
        Settings[PeerSourceSelection.SettingKey] = PeerSourceSelection.Nothing.Serialize();

        var page = Open();

        Assert.Equal("1 tool reading now", Answer(page, "tools"));
        Assert.Equal("Nobody, so scores render plain", Answer(page, "peers"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-019")]
    [InlineData(ScoreColorSystem.Classic, GlowRule.PerfectGames, 1, "Classic, Perfect Games glow")]
    [InlineData(ScoreColorSystem.GradeMetals, GlowRule.TopPlaces, 1, "Letter-grade metals, first place glows")]
    [InlineData(ScoreColorSystem.SingleHue, GlowRule.TopPercent, 25, "Single hue, top 25% glows")]
    [InlineData(ScoreColorSystem.ResultScreen, GlowRule.UnderPointsToNextGrade, 2500, "Result screen, under 2,500 from the next grade glows")]
    [InlineData(ScoreColorSystem.ThreeSteps, GlowRule.LastPercentOfGrade, 20, "Three steps, last 20% of a grade glows")]
    [InlineData(ScoreColorSystem.ActualGrade, GlowRule.Off, 1, "Actual letter grade, no glow")]
    [InlineData(ScoreColorSystem.None, GlowRule.Off, 1, "No color, no glow")]
    public void ScoreColorsAreSaidWithTheirGlowAndDrawnInTheirInks(ScoreColorSystem system, GlowRule rule, int at, string answer)
    {
        Settings[ScoreColorSettings.SettingKey] = new ScoreColorSettings(system, rule, at).Serialize();

        var page = Open();

        Assert.Equal(answer, Answer(page, "colors"));
        Assert.Equal(system == ScoreColorSystem.None, page.FindAll(".ac-inks i").Count == 1);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-019")]
    public void WithoutAChoiceRiseIsLinkedByAScoreOnOneOfItsDoubles()
    {
        var chart = ScoreFileRoundTrip.CatalogChart(MixEnum.Phoenix2, "Skybound", ChartType.Double, 20);
        chart = chart with { Song = chart.Song with { Channel = Channel.RiseVol1 } };
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { chart });
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new RecordedPhoenixScore(chart.Id, PhoenixScore.From(950_000), null, false, DateTimeOffset.UnixEpoch) });

        Assert.Equal("RISE linked", Answer(Open(), "rise"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public void OnlyTheListsAnswersAreAskedForAndNothingAnyClosedWindowShows()
    {
        Settings[RiseLink.SettingKey] = "False";

        Open("/Account?open=api");

        Assert.Equal(new[]
        {
            nameof(GetActiveAccountMergesQuery), nameof(GetExternalLoginsQuery), nameof(GetPendingAccountDeletionQuery), nameof(GetToolsReadingMeQuery), nameof(GetUserApiTokenQuery), nameof(GetUserByIdQuery), nameof(GetUserUiSettingsQuery)
        }, Mediator.Invocations.Select(call => call.Arguments[0].GetType().Name).Order());
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    public void NoRowLeadsToATabOfTodayAnyMore()
    {
        var page = Open();

        Assert.Empty(page.FindAll(".ac-list a"));
        Assert.Equal(12, page.FindAll(".ac-list button.title").Count);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task PressingARowOpensItsSettingAndHandsTheBrowserItsAddress()
    {
        var page = Open();
        Assert.Equal(new[] { "name" }, OpenRows(page));

        await page.Find("[data-row=language] button.title").ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { "language" }, OpenRows(page));
        Assert.Equal("true", page.Find("[data-row=language]").GetAttribute("aria-current"));
        Assert.Equal("Language", page.Find("dialog .head h2").TextContent);
        Assert.Contains("Automatic follows your browser.", page.Find(".ac-pane").TextContent);
        Assert.Contains("/Account?open=language", Assert.Single(Script.Invocations["show"]).Arguments[0]!.ToString());
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-020")]
    [InlineData("/Account?tab=API", "api")]
    [InlineData("/Account?tab=profile", "name")]
    [InlineData("/Account?open=hardmode", "hardmode")]
    [InlineData("/Account?open=rise", "rise")]
    [InlineData("/Account?open=language", "language")]
    [InlineData("/Account?tab=peers", "peers")]
    [InlineData("/Account?open=colors", "colors")]
    public void AnAddressOpensItsSetting(string address, string setting)
    {
        TheWindowIs(wide: false);

        Assert.Equal(new[] { setting }, OpenRows(Open(address)));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task OnANarrowPageTheListIsAloneUntilARowIsPressedAndItsSheetClosed()
    {
        TheWindowIs(wide: false);
        var page = Open();
        Assert.Empty(OpenRows(page));

        await page.Find("[data-row=theme] button.title").ClickAsync(new MouseEventArgs());
        Assert.Equal(new[] { "theme" }, OpenRows(page));

        await page.InvokeAsync(() => page.FindComponent<AccountPage>().Instance.Closed(1));
        Assert.Empty(OpenRows(page));
        Assert.Empty(page.FindAll(".ac-pane"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-021")]
    [InlineData("language")]
    [InlineData("theme")]
    public async Task ASheetThatClosedBeforeTheLastPressLeavesTheSettingPressedOpen(string next)
    {
        TheWindowIs(wide: false);
        var page = Open();
        await page.Find("[data-row=theme] button.title").ClickAsync(new MouseEventArgs());
        await page.Find($"[data-row={next}] button.title").ClickAsync(new MouseEventArgs());

        await page.InvokeAsync(() => page.FindComponent<AccountPage>().Instance.Closed(1));

        Assert.Equal(new[] { next }, OpenRows(page));
        Assert.Equal(next, page.Find(".ac-pane").GetAttribute("data-open"));
        await page.InvokeAsync(() => page.FindComponent<AccountPage>().Instance.Closed(2));
        Assert.Empty(OpenRows(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task ARowPressedBeforeTheScriptIsThereOpensOnceItIs()
    {
        var start = Script.Setup<bool>("start", _ => true);
        var page = Open();

        var press = page.Find("[data-row=language] button.title").ClickAsync(new MouseEventArgs());
        Assert.Empty(Script.Invocations["show"]);
        await page.InvokeAsync(() => start.SetResult(false));
        await press;

        Assert.Single(Script.Invocations["show"]);
        Assert.Equal(new[] { "language" }, OpenRows(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task APageThatChangesItsWidthKeepsTheSettingThatIsOpen()
    {
        var page = Open("/Account?open=api");
        var account = page.FindComponent<AccountPage>();
        var window = page.FindComponent<ApiSetting>().Instance;

        await page.InvokeAsync(() => account.Instance.Turned(false, true));
        await page.InvokeAsync(() => account.Instance.Turned(true, true));

        Assert.Same(window, page.FindComponent<ApiSetting>().Instance);
        await page.InvokeAsync(() => account.Instance.Turned(false, false));
        Assert.Empty(OpenRows(page));
        await page.InvokeAsync(() => account.Instance.Turned(true, true));
        Assert.Equal(new[] { "name" }, OpenRows(page));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-021")]
    public async Task OnANarrowPageYouStandOnTheLeaderboardAboveTheListAndChangeOpensYourName()
    {
        Board = Board with
        {
            Above = new[] { Row(111, "Tomas", new PlayerFigures { Pumbility = 17_764 }) }, Place = 112, Yours = new PlayerFigures { Pumbility = 17_738.4 },
            Below = new[] { Row(113, "KESTREL9", new PlayerFigures { Pumbility = 17_709 }) }
        };
        TheWindowIs(wide: false);

        var page = Open();

        var card = page.Find(".ac-mine");
        Assert.Equal("On the PUMBILITY leaderboard", card.QuerySelector("figcaption b")!.TextContent);
        Assert.Equal(new[] { "111 Tomas", "112 NIGHTJAR", "113 KESTREL9" }, card.QuerySelectorAll(".row").Select(row => $"{row.QuerySelector(".place")!.TextContent} {row.QuerySelector(".name")!.TextContent}"));
        Assert.Equal(("", "/UploadPhoenixScores"), (card.QuerySelector(".ac-from p")!.TextContent.Trim(), card.QuerySelector(".ac-from > a")!.GetAttribute("href")));
        Assert.Empty(OpenRows(page));

        var change = page.Find("#account-page [data-opens=name]");
        Assert.Equal(("Change your name, picture and country", "Change"), (change.GetAttribute("aria-label"), change.TextContent.Trim()));
        await change.ClickAsync(new MouseEventArgs());

        Assert.Equal(new[] { "name" }, OpenRows(page));
        Assert.Contains("/Account?open=name", Assert.Single(Script.Invocations["show"]).Arguments[0]!.ToString());
    }

    [Fact]
    [Trait("Verifies", "PAGE-006")]
    public void TheSitesReconnectCardIsNoPopoverSoAnOpenSheetCanTakeItIn()
    {
        Assert.Contains("""<div id="components-reconnect-modal" data-nosnippet aria-live="assertive">""", SourceTree.ReadAllText("ScoreTracker/ScoreTracker/App.razor"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public void OnAWidePageNobodyAsksForTheCardOfANarrowOne()
    {
        Open("/Account?open=api");

        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0] is GetBoardAroundYouQuery);
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-012")]
    public async Task AnAccountThatIsLeavingSaysSoOnTopAndCanStay()
    {
        Leaving = new PendingAccountDeletion(DateTimeOffset.UnixEpoch, new DateTimeOffset(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Local)));
        Me = Me with { IsPublic = false };
        Mediator.Setup(m => m.Send(It.IsAny<CancelAccountDeletionCommand>(), It.IsAny<CancellationToken>())).Callback(() => Leaving = null).Returns(Task.CompletedTask);
        Mediator.Setup(m => m.Send(It.Is<GetUserByIdQuery>(q => q.UserId == MyId), It.IsAny<CancellationToken>())).ReturnsAsync(() => Me with { IsPublic = true });
        var page = Open();
        var notice = page.Find(".ac-notices").TextContent;
        Assert.Contains("Your account is scheduled for deletion on Friday, 1 January 2027.", notice);
        Assert.Contains("Until then your profile is hidden and your game tag is cleared.", notice);

        await page.Find(".ac-notices button").ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new CancelAccountDeletionCommand(MyId), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(page.FindAll(".ac-notices"));
        Assert.Equal("Public, so everyone", Answer(page, "visibility"));
        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("Your account will not be deleted"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-023")]
    public async Task ADeletionThatCouldNotBeCancelledIsSaidAndItsNoticeStays()
    {
        Leaving = new PendingAccountDeletion(DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch.AddDays(9));
        Mediator.Setup(m => m.Send(It.IsAny<CancelAccountDeletionCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        var page = Open();

        await page.Find(".ac-notices button").ClickAsync(new MouseEventArgs());

        Assert.Contains(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("That didn’t work."));
        Assert.DoesNotContain(JSInterop.Invocations, call => call.Identifier == "PIU.toast" && $"{call.Arguments[1]}".Contains("will not be deleted"));
        Assert.Null(page.Find(".ac-notices button").GetAttribute("aria-busy"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-012")]
    public void AnAccountThatStaysHasNoNotice()
    {
        Assert.Empty(Open().FindAll(".ac-notices"));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-001")]
    public void AVisitorIsSentToSignInAndAPlayerCanSignOut()
    {
        Assert.Equal("/Logout", Open().Find(".ac-top a").GetAttribute("href"));
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        Mediator.Invocations.Clear();

        Open();

        Assert.EndsWith("/Login", Nav.Uri);
        Assert.DoesNotContain(Mediator.Invocations, call => call.Arguments[0] is GetToolsReadingMeQuery);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.Live)]
    [Trait("Verifies", "ACCOUNT-001")]
    public void NobodysAccountIsAskedForOnTheWayToTheSignIn(FeatureState state)
    {
        Toggles.Set(FeatureToggle.AccountPage, state);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);
        CurrentUser.SetupGet(c => c.User).Throws(new UserNotLoggedInException());

        Assert.Empty(Open().Nodes);

        Assert.EndsWith("/Login", Nav.Uri);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhereItIsNotOnEveryAddressIsTodaysPage(FeatureState state)
    {
        Toggles.Set(FeatureToggle.AccountPage, state);

        foreach (var address in new[] { "/Account", "/Account?open=theme", "/Account?tab=api", "/Account?tab=nonsense" })
        {
            var page = Open(address);

            Assert.Empty(page.FindAll(".ac-page"));
            Assert.Equal(4, page.FindAll(".mud-tab").Count);
        }

        Assert.Empty(Script.Invocations);
    }

    [Fact]
    public void WhereItIsOnTheOwnerAloneTheOwnerSeesIt()
    {
        Toggles.Set(FeatureToggle.AccountPage, FeatureState.SemiDark);
        Me = Owner;

        Assert.NotNull(Open().Find(".ac-page"));
    }

    [Theory]
    [Trait("Verifies", "ACCOUNT-020")]
    [InlineData("/Account?tab=profile", 0)]
    [InlineData("/Account?tab=signin", 1)]
    [InlineData("/Account?linkResult=Linked", 1)]
    [InlineData("/Account?linkResult=Conflict&mergeWith=66666666-6666-6666-6666-666666666666", 1)]
    public void WithTheToggleOffTheAddressIsTodaysPageOnThatTab(string address, int tab)
    {
        Toggles.Set(FeatureToggle.AccountPage, FeatureState.Dark);

        var page = Open(address);

        Assert.Empty(page.FindAll(".ac-page"));
        Assert.Contains("mud-tab-active", page.FindAll(".mud-tab")[tab].ClassName);
    }

    [Fact]
    public void WithTheToggleOffMergingIsTodaysPage()
    {
        Toggles.Set(FeatureToggle.AccountPage, FeatureState.Dark);

        Assert.Contains("Choose the account to merge with", RenderComponent<AccountMerge>().Markup);
    }
}
