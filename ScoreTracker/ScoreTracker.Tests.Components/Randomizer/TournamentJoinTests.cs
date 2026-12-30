using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.EventCompetition.Contracts.Commands;
using ScoreTracker.Web.Pages.Competition;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class TournamentJoinTests : RandomizerTestBase
{
    private static readonly Guid Link = Guid.NewGuid();
    private static readonly Guid Cup = Guid.NewGuid();

    private IRenderedComponent<TournamentJoin> Follow() => RenderComponent<TournamentJoin>(p => p.Add(page => page.Token, Link));

    [Theory]
    [Trait("Verifies", "TOURN-006")]
    [InlineData(FeatureState.Live, "/Tournament/{0}", true)]
    [InlineData(FeatureState.Dark, "/ChartRandomizer?tournament={0}", false)]
    public void ALinkThatHoldsLetsThePlayerInAndLeadsToTheTournament(FeatureState randomizer, string leadsTo, bool inItsPlace)
    {
        SignIn();
        Toggles.Set(FeatureToggle.Randomizer, randomizer);
        Mediator.Setup(m => m.Send(new RedeemTournamentRoleInviteCommand(Link), It.IsAny<CancellationToken>())).ReturnsAsync(Cup);

        Follow();

        var sent = Assert.Single(Services.GetRequiredService<FakeNavigationManager>().History);
        Assert.Equal((string.Format(leadsTo, Cup), inItsPlace), (sent.Uri, sent.Options.ReplaceHistoryEntry));
        Assert.Equal("You're in! This tournament is now available on the randomizer.", Assert.Single(Services.GetRequiredService<ISnackbar>().ShownSnackbars).Message);
    }

    [Theory]
    [Trait("Verifies", "TOURN-006")]
    [InlineData(true, "This invite link is invalid or has expired", "Ask the tournament organizer for a fresh link.")]
    [InlineData(false, "Log in to join this tournament", "Open this invite link again after logging in.")]
    public void AnOldLinkAndSomebodyNotSignedInAreToldWhatToDoAndStay(bool isSignedIn, string says, string then)
    {
        if (isSignedIn) SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<RedeemTournamentRoleInviteCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TournamentInviteInvalidException());

        var page = Follow();

        Assert.Equal((says, then), (page.Find("h6").TextContent, page.Find("p").TextContent));
        Assert.Equal(isSignedIn ? null : "/Login", page.FindAll("a").SingleOrDefault()?.GetAttribute("href"));
        Mediator.Verify(m => m.Send(It.IsAny<RedeemTournamentRoleInviteCommand>(), It.IsAny<CancellationToken>()), Times.Exactly(isSignedIn ? 1 : 0));
        Assert.Empty(Services.GetRequiredService<FakeNavigationManager>().History);
    }
}
