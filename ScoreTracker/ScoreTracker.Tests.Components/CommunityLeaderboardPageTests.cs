using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages.Communities;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityLeaderboardPageTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IUiSettingsAccessor> _uiSettings = new();

    private static readonly Guid PlayerId = Guid.NewGuid();

    public CommunityLeaderboardPageTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(PlayerId, Name.From("Tester"), true, null,
            new Uri("https://piu.test/avatar.png"), null));
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix);

        var community = new Community(Name.From("Acme"), Guid.NewGuid(), CommunityPrivacyType.Public,
            new[] { PlayerId }, Array.Empty<Community.ChannelConfiguration>(),
            new Dictionary<Guid, DateOnly?>(), false);
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(community);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new CommunityOverviewRecord(Name.From("Acme"), CommunityPrivacyType.Public, 1, false, Guid.NewGuid()) });
        GivenTheTesterIs(true);
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommunityRoleQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Communities.Contracts.CommunityRoleRecord(CommunityRole.Member, CommunityPermission.None));
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityPlayCountsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [PlayerId] = 42 });
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityCoOpCompletionQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [PlayerId] = 0.5 });
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityRosterQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new Communities.Contracts.CommunityMemberRecord(PlayerId, Name.From("Tester"),
                    new Uri("https://piu.test/avatar.png"), CommunityRole.Member, CommunityPermission.None, true),
                new Communities.Contracts.CommunityMemberRecord(Guid.NewGuid(), Name.From("Newcomer"),
                    new Uri("https://piu.test/avatar.png"), CommunityRole.Member, CommunityPermission.None, true),
                new Communities.Contracts.CommunityMemberRecord(Guid.NewGuid(), Name.From("Exiled"),
                    new Uri("https://piu.test/avatar.png"), CommunityRole.Banned, CommunityPermission.None, true)
            });
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new User(PlayerId, Name.From("Tester"), true, null, new Uri("https://piu.test/avatar.png"), null)
            });

        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_users.Object);
        Services.AddSingleton(_uiSettings.Object);
    }

    private FakeNavigationManager Nav => Services.GetRequiredService<FakeNavigationManager>();

    private IRenderedComponent<CommunityLeaderboard> Render(string query = "CommunityName=Acme")
    {
        this.RenderInteractive();
        Nav.NavigateTo("/Community/Leaderboard?" + query);
        return RenderComponent<CommunityLeaderboard>();
    }

    private void GivenCommunity(string name, bool isRegional)
    {
        _mediator.Setup(m => m.Send(It.Is<GetCommunityQuery>(q => q.CommunityName == name), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Community(Name.From(name), Guid.Empty, CommunityPrivacyType.Public, new[] { PlayerId },
                Array.Empty<Community.ChannelConfiguration>(), new Dictionary<Guid, DateOnly?>(), isRegional));
    }

    [Theory]
    [InlineData("CommunityName=World")]
    [InlineData("communityname=world")]
    [InlineData("CommunityName=WORLD&type=Singles&tab=2")]
    [InlineData("CommunityName=%20World%20")]
    [InlineData("CommunityName=%2557orld")]
    [Trait("Verifies", "CBOARD-001")]
    public void WorldsAddressSendsItsViewerToTheSectionOnceAndBackSkipsIt(string query)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        var cut = Render(query);

        var sent = Assert.Single(Nav.History);
        Assert.Equal(("/Leaderboards/Rankings", true, true), (sent.Uri, sent.Options.ForceLoad, sent.Options.ReplaceHistoryEntry));
        Assert.Empty(cut.FindAll(".olb-grid-row"));
        _mediator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheSectionIsHiddenFromThemAViewerKeepsWorldsBoard(FeatureState state)
    {
        Toggles.Set(FeatureToggle.Leaderboards, state);
        GivenCommunity("World", isRegional: false);

        var cut = Render("CommunityName=World");

        Assert.Single(Nav.History);
        Assert.Single(cut.FindAll(".olb-grid-row"));
        Assert.Contains("2 members", cut.Markup);
        Assert.Contains("No scores in this mix yet", cut.Markup);
    }

    [Theory]
    [InlineData("Acme", false)]
    [InlineData("World Warriors", false)]
    [InlineData("Peru", true)]
    [Trait("Verifies", "CBOARD-001")]
    [Trait("Verifies", "CBOARD-009")]
    [Trait("Verifies", "CBOARD-010")]
    public void EveryOtherCommunityKeepsItsBoard(string name, bool isRegional)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        GivenCommunity(name, isRegional);

        var cut = Render("CommunityName=" + Uri.EscapeDataString(name));

        Assert.Single(Nav.History);
        Assert.Equal(name, cut.Find("h4").TextContent);
        Assert.Equal(isRegional, cut.Markup.Contains("Show Regional Guests"));
        Assert.Equal(!isRegional, cut.Markup.Contains("No scores in this mix yet"));
        Assert.Equal(isRegional ? 0 : 1, cut.FindAll(".olb-grid-row").Count);
    }

    private void GivenTheTesterIs(bool isPublic)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityLeaderboardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new CommunityLeaderboardRecord(Name.From("Tester"), isPublic,
                    new Uri("https://piu.test/avatar.png"), PlayerId,
                    12000, 22, 500, 300, 900000, 867, 950000, 20.5, 871, 960000, 20.9, 852, 940000, 20.1,
                    20.6, 20.8, 20.2)
            });
    }

    [Fact]
    [Trait("Verifies", "CBOARD-003")]
    [Trait("Verifies", "CBOARD-005")]
    public void CombinedBoardShowsPumbilityCompetitiveAndPlayCountOnCompactRows()
    {
        var cut = Render();
        Assert.NotEmpty(cut.FindAll(".olb-grid-row"));
        Assert.Empty(cut.FindAll("th"));
        Assert.Contains("title=\"PUMBILITY\"", cut.Markup);
        Assert.Contains("title=\"Comp Lv\"", cut.Markup);
        Assert.Contains("title=\"Charts Played\"", cut.Markup);
        var toggles = cut.FindAll("button").Select(b => b.TextContent.Trim()).ToArray();
        Assert.Contains("Combined", toggles);
        Assert.Contains("Singles", toggles);
        Assert.Contains("Doubles", toggles);
        Assert.Contains("CoOp", toggles);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Combined, Singles, Doubles, CoOp")]
    [InlineData(MixEnum.Rise, "Combined, Singles, Doubles")]
    [InlineData(MixEnum.RiseArcade, "Combined, Singles, Doubles")]
    [Trait("Verifies", "CBOARD-003")]
    public void OnlyAMixWithCoOpsOffersACoOpBoard(MixEnum mix, string boards)
    {
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);

        var cut = Render();

        Assert.Equal(boards,
            string.Join(", ", cut.FindAll(".mud-button-group-root button").Select(b => b.TextContent.Trim())));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-005")]
    public void RankingsRenderThePlayerRowWithPlayCount()
    {
        var cut = Render();
        Assert.Contains("Tester", cut.Markup);
        Assert.Contains("867", cut.Markup);
        Assert.Contains("42", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-006")]
    public async Task CoOpBoardRanksOnTheCoOpRatingWithCompletionBesideIt()
    {
        var cut = Render();
        await cut.FindAll("button").First(b => b.TextContent.Trim() == "CoOp").ClickAsync(new MouseEventArgs());
        Assert.Contains("title=\"CO-OP Rating\"", cut.Markup);
        Assert.Contains(">300<", cut.Markup);
        Assert.Contains("title=\"CoOp Completion\"", cut.Markup);
        Assert.Contains("50", cut.Markup);
        Assert.DoesNotContain("title=\"Comp Lv\"", cut.Markup);
        Assert.DoesNotContain("title=\"PUMBILITY\"", cut.Markup);
    }

    [Fact]
    public void UntilTheNewRecapIsOnTheFlameLeadsToTheOldOneOnPhoenixAlone()
    {
        Assert.Equal("Phoenix Recap", Render().Find($"a[href='/Player/{PlayerId}/PhoenixRecap']").GetAttribute("title"));

        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        var phoenix2 = Render();
        Assert.DoesNotContain("/PhoenixRecap", phoenix2.Markup);
        Assert.DoesNotContain("/Recap/2026", phoenix2.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Rise, true)]
    [InlineData(MixEnum.Rise, false)]
    [Trait("Verifies", "CBOARD-005")]
    [Trait("Verifies", "DECK-023")]
    public void OnceItIsOnAPublicMembersRowCarriesTheSparkleOnEveryMix(MixEnum mix, bool isPublic)
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        _uiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        GivenTheTesterIs(isPublic);

        var board = Render();

        Assert.Equal(isPublic ? ["2026 Recap"] : [],
            board.FindAll($"a[href='/Player/{PlayerId}/Recap/2026']").Select(button => button.GetAttribute("title")));
        Assert.DoesNotContain("/PhoenixRecap", board.Markup);
    }

    [Fact]
    public void ByChartAndMembersTabsAreGone()
    {
        var cut = Render();
        Assert.DoesNotContain("By Chart", cut.Markup);
        Assert.DoesNotContain("Shared PGs", cut.Markup);
    }

    [Fact]
    public void PlaystyleBandsTheStoredTopFiftyAverageAndWearsItsGradeColor()
    {
        var cut = Render();
        Assert.Contains("Pass Refiner", cut.Markup);
        Assert.Contains(PlayerTypeChip.ChipStyle(RecapPlayerType.PassRefiner), cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-001")]
    [Trait("Verifies", "CBOARD-009")]
    public void MembersWithoutScoresRollCallBelowTheTableWithoutBans()
    {
        var cut = Render();
        Assert.Contains("No scores in this mix yet", cut.Markup);
        Assert.Contains("Newcomer", cut.Markup);
        Assert.DoesNotContain("Exiled", cut.Markup);
        Assert.Contains("2 members", cut.Markup);
    }
}
