using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using MediatR;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.Web.Pages.Progress;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PumbilityHardmodePageTests : ComponentTestBase
{
    private static readonly Guid Me = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "HARDMODE-001")]
    public async Task ThePagePricesItsRecordOnceTheFrameHasResolved()
    {
        var cut = Render(pool: null);
        await WaitForLoad(cut);

        Assert.DoesNotContain("pmb-frame-waiting", cut.Markup);
        Assert.Contains("pmb-poolsplit", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-003")]
    [Trait("Verifies", "PMBPLAY-005")]
    public async Task ThePageAsksForTheFramesSavedPoolNotTheCombinedOne()
    {
        var cut = Render(pool: ChartType.Double);
        await WaitForLoad(cut);

        Mediator.Verify(m => m.Send(
            It.Is<GetHardmodePageQuery>(q => q.Pool == ChartType.Double && q.UserId == Me),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        Mediator.Verify(m => m.Send(
            It.Is<GetHardmodePageQuery>(q => q.Pool == null),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-002")]
    public async Task TheBoardIsAskedForTheViewerAndSaysNothingAboutWhoIsMissing()
    {
        var cut = Render(pool: null, board: new HardmodeBoardRecord(
            new[] { new HardmodeBoardRow(1, Guid.NewGuid(), 14_000, 30) }));
        await WaitForLoad(cut);

        Mediator.Verify(m => m.Send(It.Is<GetHardmodeBoardQuery>(q => q.ViewerId == Me),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        Assert.DoesNotContain("hardmode-private", cut.Markup);
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public async Task WhileTheSectionIsHiddenFromThemAPlayerKeepsTheTabsOwnBoard(FeatureState state)
    {
        Toggles.Set(FeatureToggle.Leaderboards, state);

        var cut = Render(pool: null);
        await WaitForLoad(cut);

        Assert.Contains("Hardmode leaderboard", cut.Markup);
        Assert.Equal("#4 of 30", cut.Find(".cld-standing-place").TextContent.Trim());
        Assert.Empty(cut.FindAll("[data-testid=hardmode-standing]"));
        Mediator.Verify(m => m.Send(It.IsAny<GetLeaderboardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(null, "#1005 of 3,038 PIU Scores · All · 12 of 50 held", "/Leaderboards/Rankings?b=hard")]
    [InlineData(ChartType.Single, "#6 of 27 PIU Scores · Singles · 8 of 50 held", "/Leaderboards/Rankings?b=hard&t=sng")]
    [InlineData(ChartType.Double, "#7 of 16 PIU Scores · Doubles · 4 of 50 held", "/Leaderboards/Rankings?b=hard&t=dbl")]
    [Trait("Verifies", "HARDMODE-006")]
    public async Task TheLineSaysWhereTheViewerStandsOnTheirOwnBoardAndOpensIt(ChartType? pool, string line, string address)
    {
        GivenTheSectionIsLive();

        var cut = Render(pool);
        await WaitForLoad(cut);

        AssertTheLine(cut, line, address);
        Mediator.Verify(m => m.Send(It.IsAny<GetHardmodeBoardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetOfficialHardmodeBoardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-006")]
    public async Task WithNothingOnThePoolTheLineOnlyLeadsToItsBoard()
    {
        GivenTheSectionIsLive(isOnTheBoards: false);

        var cut = Render(ChartType.Double);
        await WaitForLoad(cut);

        AssertTheLine(cut, "See the leaderboard →", "/Leaderboards/Rankings?b=hard&t=dbl");
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-006")]
    public async Task PickingAnotherPoolMovesTheLineToItsBoard()
    {
        GivenTheSectionIsLive();
        var cut = Render(pool: null);
        await WaitForLoad(cut);

        await cut.FindAll(".pmb-poolsplit button").Single(b => b.TextContent.Contains("Singles"))
            .ClickAsync(new MouseEventArgs());

        AssertTheLine(cut, "#6 of 27 PIU Scores · Singles · 8 of 50 held", "/Leaderboards/Rankings?b=hard&t=sng");
        Mediator.Verify(m => m.Send(It.IsAny<GetLeaderboardQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-001")]
    public async Task TheLineStandsWhereTheBoardWas()
    {
        GivenTheSectionIsLive();

        var cut = Render(pool: null, rails: new TitleRail(PumbilityPool.Total, 1200, null, 0, "[P.B] BRONZE", 10_000, 200,
            100, null, Array.Empty<AskExample>(), null));
        await WaitForLoad(cut);
        cut.WaitForElement("[data-testid=hardmode-standing]");

        var parts = new[]
        {
            "pmb-hero-value", "hardmode-optin-off", "hardmode-standing", ">Titles, on Hardmode</h2>",
            ">Your Hardmode pool</h2>", ">Which charts qualify</h2>"
        }.Select(part => cut.Markup.IndexOf(part, StringComparison.Ordinal)).ToArray();
        Assert.DoesNotContain(-1, parts);
        Assert.Equal(parts.Order(), parts);
        Assert.DoesNotContain("Hardmode leaderboard", cut.Markup);
        Assert.DoesNotContain("Find a player", cut.Markup);
    }

    private void GivenTheSectionIsLive(bool isOnTheBoards = true)
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        Mediator.Setup(m => m.Send(It.Is<GetLeaderboardQuery>(q => q.Mix == MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetLeaderboardQuery q, CancellationToken _) =>
            {
                var (place, players) = q.Board switch
                {
                    LeaderboardKind.SinglesHardmode => (6, 27),
                    LeaderboardKind.DoublesHardmode => (7, 16),
                    _ => (1_005, 3_038)
                };
                return HardmodeBoardPage.Of(q.Board!.Value, isOnTheBoards ? place : null, players);
            });
    }

    private static void AssertTheLine(IRenderedFragment cut, string expected, string address)
    {
        cut.WaitForAssertion(() =>
        {
            var line = cut.Find("a[data-testid=hardmode-standing]");
            Assert.Equal(expected, string.Join(' ', line.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
            Assert.Equal(address, line.GetAttribute("href"));
        });
    }

    private static async Task WaitForLoad(IRenderedFragment cut)
    {
        cut.WaitForState(() => !cut.Markup.Contains("pmb-frame-waiting"), TimeSpan.FromSeconds(5));
        await Task.CompletedTask;
    }

    private IRenderedComponent<PumbilityHardmode> Render(ChartType? pool,
        HardmodeBoardRecord? board = null, params TitleRail[] rails)
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(new User(Me, "Probe", true, null, new Uri("https://piu.test/me.png"), null));
        UiSettings.Setup(s => s.GetSelectedMix()).ReturnsAsync(MixEnum.Phoenix2);
        UiSettings.Setup(s => s.GetSetting(PumbilitySectionFrame.PoolSettingKey))
            .ReturnsAsync(pool?.ToString() ?? string.Empty);
        UiSettings.Setup(s => s.GetSetting(It.Is<string>(k => k != PumbilitySectionFrame.PoolSettingKey)))
            .ReturnsAsync(string.Empty);

        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PumbilityPageRecord(MixEnum.Phoenix2, null, 0, null, null,
                Array.Empty<PoolEntry>(), Array.Empty<PoolEntry>(), Array.Empty<PumbilityTarget>()));
        Mediator.Setup(m => m.Send(It.IsAny<GetHardmodePageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetHardmodePageQuery q, CancellationToken _) => HardmodePage(q.Pool) with { Rails = rails });

        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CommunityOverviewRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RivalSubject>());
        Mediator.Setup(m => m.Send(It.IsAny<GetHardmodeBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(board ?? HardmodeBoardRecord.Empty);
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialHardmodeBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OfficialHardmodeRow>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetHardmodeChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyDictionary<Guid, ChartIdentityRecord>)new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PeerStanding>());

        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>())).ReturnsAsync(Array.Empty<User>());
        Services.AddSingleton(users.Object);
        Services.AddScoped<CommunityGlowReader>();

        this.RenderInteractive();
        return RenderComponent<PumbilityHardmode>();
    }

    private static HardmodePageRecord HardmodePage(ChartType? pool) =>
        new(MixEnum.Phoenix2, pool,
            new HardmodePoolTotals(1200, 12, 4, 30), new HardmodePoolTotals(800, 8, 5, 20),
            new HardmodePoolTotals(400, 4, 6, 10), Array.Empty<PoolEntry>(), Array.Empty<PoolEntry>(),
            Array.Empty<TitleRail>(), 1208);
}
