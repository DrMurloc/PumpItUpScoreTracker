using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RecapPageModelTests : RecapTestBase
{
    private static readonly RecapDeck Told = DeckOf(new CoverSlide(new[] { MixEnum.Phoenix2 }, false));

    private void GivenARecap(RecapDeck? deck)
    {
        Mediator.Setup(m => m.Send(new GetRecapQuery("2026", PlayerOne), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SeenRecap(PlayerOne, false,
                new Dictionary<Guid, RecapPerson> { [PlayerOne] = new(PlayerOne, "PLAYERONE", null) }, deck));
        Mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix2, null, null, null, false),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { LogIn });
    }

    private void SignedInAs(User? user)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(user != null);
        if (user != null) CurrentUser.SetupGet(c => c.User).Returns(user);
    }

    private async Task<(IActionResult Answer, RecapModel Page)> Open(string edition = "2026")
    {
        var page = new RecapModel(Mediator.Object, new FeatureGate(Toggles, CurrentUser.Object))
            { PageContext = new PageContext { HttpContext = new DefaultHttpContext() } };
        return (await page.OnGetAsync(PlayerOne, edition, CancellationToken.None), page);
    }

    [Theory]
    [InlineData(FeatureState.Dark, true, false)]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    [InlineData(FeatureState.Live, false, true)]
    [Trait("Verifies", "TOGGLE-002")]
    public async Task ThePageIsOnlyThereForWhomItIsOn(FeatureState state, bool isTheOwner, bool isThere)
    {
        Toggles.Set(FeatureToggle.Recap2026, state);
        SignedInAs(isTheOwner ? Owner : null);
        GivenARecap(Told);

        var (answer, _) = await Open();

        Assert.IsType(isThere ? typeof(PageResult) : typeof(NotFoundResult), answer);
        if (!isThere) Mediator.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task ARecapThereIsNoneOfIsNotFound()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);

        Assert.IsType<NotFoundResult>((await Open("2031")).Answer);
        Mediator.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task WhoMayNotOpenItIsSentToTheHomePage()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);

        Assert.Equal("/", Assert.IsType<LocalRedirectResult>((await Open()).Answer).Url);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task WhoMayOpenItGetsTheDeckAndTheChartsItNames()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenARecap(Told);

        var (answer, page) = await Open();

        Assert.IsType<PageResult>(answer);
        Assert.Same(Told, page.Recap.Deck);
        Assert.Equal("PLAYERONE", page.Recap.Player.Name);
        Assert.Same(LogIn, page.Recap.ChartOf(LogIn.Id));
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task TheBrowserKeepsNoCopyOfARecap()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenARecap(Told);

        Assert.Equal("no-store", (await Open()).Page.Response.Headers.CacheControl);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARecapWithNoSlideToShowYetIsNotFound(bool isWorkedOut)
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenARecap(isWorkedOut ? DeckOf() : null);

        Assert.IsType<NotFoundResult>((await Open()).Answer);
    }
}
