using System;
using System.Threading;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.MoM;
using ScoreTracker.Web.Pages.Competition.MoM;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed partial class MoMSeasonPageTests
{
    [Fact]
    [Trait("Verifies", "MOM-016")]
    [Trait("Verifies", "MOM-017")]
    public void YourStandingIsYourBestSessionAndTheSegmentsCarryIt()
    {
        SignIn();
        Page(doublesStanding: new MoMStanding(3, 11, Guid.NewGuid(), 47300, 36,
            TimeSpan.FromMinutes(24) + TimeSpan.FromSeconds(46), 2));

        var cut = RenderComponent<Season>();

        var standing = cut.Find("[data-testid=mom-standing]");
        Assert.Contains("3rd", standing.TextContent);
        Assert.Contains("of 11", standing.TextContent);
        Assert.Contains("47,300", standing.TextContent);
        Assert.Contains("your best of 2 sessions", standing.TextContent);
        Assert.Contains("24:46 downtime", standing.TextContent);
        Assert.Contains("2 sessions", cut.FindAll("[data-testid=mom-board-segment]")[0].TextContent);
        Assert.NotEmpty(cut.FindAll(".mom-legend"));
    }

    [Fact]
    [Trait("Verifies", "MOM-016")]
    public void TheBoardYouPlayedOpensFirst()
    {
        SignIn();
        Page(singlesStanding: new MoMStanding(2, 5, Guid.NewGuid(), 42596, 36, TimeSpan.FromMinutes(24), 1));

        var cut = RenderComponent<Season>();

        var segments = cut.FindAll("[data-testid=mom-board-segment]");
        Assert.Equal("false", segments[0].GetAttribute("aria-pressed"));
        Assert.Equal("true", segments[1].GetAttribute("aria-pressed"));
        Assert.Contains("Nobody has played Singles yet this season.", cut.Find(".mom-empty-board").TextContent);
        Assert.Contains("Singles", cut.Find("[data-testid=mom-standing] .k").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MOM-016")]
    public void TheQueryStringPicksTheBoard()
    {
        Page();
        Services.GetRequiredService<NavigationManager>().NavigateTo("/MarchOfMurlocs?board=Single");
        var cut = RenderComponent<Season>();
        Assert.Equal("true", cut.FindAll("[data-testid=mom-board-segment]")[1].GetAttribute("aria-pressed"));
        Assert.Empty(cut.FindAll("[data-testid=mom-board-row]"));
    }

    [Fact]
    [Trait("Verifies", "MOM-001")]
    public void PhoenixTwoShowsItsOwnBoards()
    {
        _mix = MixEnum.Phoenix2;
        Page();

        var cut = RenderComponent<Season>();

        Assert.Contains("Phoenix 2 · March of Murlocs", cut.Find(".pmb-eyebrow").TextContent);
        Assert.Equal(2, cut.FindAll("[data-testid=mom-board-segment]").Count);
        Assert.NotEmpty(cut.FindAll("[data-testid=mom-board-row]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-no-boards]"));
        Assert.DoesNotContain("scoring is settled", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MOM-001")]
    public void AnEndedSeasonThatOnlyPhoenixPlayedNamesPhoenixAndReadsTheRestByIt()
    {
        SignIn();
        _mix = MixEnum.Phoenix2;
        Page();
        Mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonPageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MoMSeasonPage(
                new MoMSeasonSummary(Guid.NewGuid(), "March of Murlocs 2", Now.AddMonths(-8), Now.AddMonths(-6), false),
                new[]
                {
                    new MoMBoardView(Doubles, ChartType.Double, MixEnum.Phoenix, TimeSpan.FromMinutes(105),
                        new[] { Row(1, Player("김재현"), 59319) }, null)
                }, null, null));

        var cut = RenderComponent<Season>();

        Assert.Equal("Phoenix · March of Murlocs", cut.Find(".pmb-eyebrow").TextContent.Trim());
        Assert.Contains("59,319", cut.Find("[data-testid=mom-board-row]").TextContent);
        Assert.Empty(cut.FindAll("[data-testid=mom-no-boards]"));
        Assert.Equal(MixEnum.Phoenix, cut.FindComponent<MoMPastSeasonsIsland>().Instance.Mix);
        Mediator.Verify(m => m.Send(It.Is<GetMyRivalsQuery>(q => q.Mix == MixEnum.Phoenix), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.Is<GetMyRivalsQuery>(q => q.Mix != MixEnum.Phoenix), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "MOM-022")]
    public void ASeasonWithoutThisMixBoardsYetSaysSoInOneLine()
    {
        _mix = MixEnum.Phoenix2;
        Page();
        Mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonPageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetMoMSeasonPageQuery q, CancellationToken _) =>
                new MoMSeasonPage(new MoMSeasonSummary(Guid.NewGuid(), "Summer 2026", Now.AddDays(-20), Now.AddDays(40), true),
                    Array.Empty<MoMBoardView>(), null, null));

        var cut = RenderComponent<Season>();

        Assert.NotEmpty(cut.FindAll("[data-testid=mom-no-boards]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-board-segment]"));
        Assert.Empty(cut.FindAll("[data-testid=mom-standing]"));
    }

    [Fact]
    [Trait("Verifies", "MOM-019")]
    public void ANewcomerGetsTheCardAndTheChipAndBothLandOnTheRulesPage()
    {
        Page();

        var cut = RenderComponent<Season>();

        var card = cut.Find("[data-testid=mom-howto]");
        Assert.Contains("How March of Murlocs works", card.TextContent);
        Assert.Equal(4, card.QuerySelectorAll(".facts span").Length);
        Assert.Equal(MoMText.RulesRoute, cut.Find("[data-testid=mom-howto-rules]").GetAttribute("href"));
        Assert.Equal(MoMText.RulesRoute, cut.Find("nav.mom-frame-nav a[href='/MarchOfMurlocs/Rules']").GetAttribute("href"));
        Assert.NotEmpty(card.QuerySelectorAll(".mom-howto-art svg rect"));
        Assert.Empty(cut.FindAll(".pmb-eyebrow-link"));
        Assert.Empty(cut.FindAll(".mom-rules"));
        Assert.DoesNotContain("docs.google.com", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "MOM-019")]
    public void AViewerWhoHasPublishedASessionKeepsOnlyTheChip()
    {
        SignIn();
        Page(viewerHasPublished: true);

        var cut = RenderComponent<Season>();

        Assert.Empty(cut.FindAll("[data-testid=mom-howto]"));
        Assert.NotEmpty(cut.FindAll("nav.mom-frame-nav a[href='/MarchOfMurlocs/Rules']"));
    }

    [Fact]
    [Trait("Verifies", "MOM-022")]
    public void NoSeasonYetIsOneCalmLine()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetMoMSeasonPageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MoMSeasonPage?)null);
        var cut = RenderComponent<Season>();
        Assert.Contains("The first season is being set up.", cut.Markup);
    }
}
