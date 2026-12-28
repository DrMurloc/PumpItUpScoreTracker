using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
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

    private void GivenARecap(RecapDeck? deck, InPlaceOfARecap? inItsPlace = null)
    {
        Mediator.Setup(m => m.Send(new GetRecapQuery("2026", PlayerOne), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SeenRecap(PlayerOne, false,
                new Dictionary<Guid, RecapPerson> { [PlayerOne] = new(PlayerOne, "PLAYERONE", null) }, deck) { InItsPlace = inItsPlace });
        Mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix2, null, null, null, false),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { LogIn });
    }

    private void SignedInAs(User? user)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(user != null);
        if (user != null) CurrentUser.SetupGet(c => c.User).Returns(user);
    }

    private async Task<(IActionResult Answer, RecapModel Page)> Open(string edition = "2026", string? behind = null)
    {
        var metadata = new EmptyModelMetadataProvider();
        var page = new RecapModel(Mediator.Object, new FeatureGate(Toggles, CurrentUser.Object))
        {
            MetadataProvider = metadata,
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext(), ViewData = new ViewDataDictionary(metadata, new ModelStateDictionary())
            }
        };
        return (await page.OnGetAsync(PlayerOne, edition, behind, CancellationToken.None), page);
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
        Assert.Same(LogIn, page.Recap.ChartOn(MixEnum.Phoenix2, LogIn.Id));
    }

    [Fact]
    [Trait("Verifies", "Y26-011")]
    public async Task OnlyTheMixesWhoseChartsItNamesAreRead()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        var onPhoenix = LogIn with { Mix = MixEnum.Phoenix, Level = 19 };
        var inTheArcade = ChartOn(MixEnum.RiseArcade, "Slam", ChartType.Single, 18);
        GivenARecap(Told with
        {
            Card = new CardSlide([new PlainProof.HardestPass(LogIn.Id, 990_000) { Mix = MixEnum.Phoenix }]),
            Rise = new RiseSlide(69, 1, new ScoreOnRise(inTheArcade.Id, MixEnum.RiseArcade, 912_345))
        });
        foreach (var chart in new[] { onPhoenix, inTheArcade })
            Mediator.Setup(m => m.Send(new GetChartsQuery(chart.Mix, null, null, null, false), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { chart });

        var (_, page) = await Open();

        Assert.Equal(new[] { MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.RiseArcade },
            Mediator.Invocations.Select(call => call.Arguments[0]).OfType<GetChartsQuery>().Select(asked => asked.Mix));
        Assert.Same(LogIn, page.Recap.ChartOn(MixEnum.Phoenix2, LogIn.Id));
        Assert.Same(onPhoenix, page.Recap.ChartOn(MixEnum.Phoenix, LogIn.Id));
        Assert.Same(inTheArcade, page.Recap.ChartOn(MixEnum.RiseArcade, inTheArcade.Id));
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
    [InlineData("sh-type", false)]
    [InlineData("sh-thing-achievement-TacoCat", false)]
    [InlineData("sh-world", true)]
    [Trait("Verifies", "DECK-030")]
    public async Task OnePageBehindItIsAnsweredAloneWithEverybodyOnIt(string behind, bool withTheNamesInFirst)
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenARecap(Told);
        Mediator.Setup(m => m.Send(new GetRecapQuery("2026", PlayerOne) { WithEverybody = true, WithTheNamesInFirst = withTheNamesInFirst }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SeenRecap(PlayerOne, false, new Dictionary<Guid, RecapPerson> { [PlayerOne] = new(PlayerOne, "PLAYERONE", null) }, Told));

        var (answer, page) = await Open(behind: behind);

        Assert.Equal(("_RecapPageBehind", page), (Assert.IsType<PartialViewResult>(answer).ViewName, ((PartialViewResult)answer).Model));
        Assert.Equal((behind, true, "no-store"), (page.Recap.Behind, page.Recap.IsWhole, page.Response.Headers.CacheControl.ToString()));
        Assert.False((await Open()).Page.Recap.IsWhole);
    }

    [Fact]
    [Trait("Verifies", "DECK-013")]
    public async Task WhoMayNotOpenTheRecapGetsNoPageBehindItEither()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);

        Assert.IsType<NotFoundResult>((await Open(behind: "sh-type")).Answer);
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Dark);
        Assert.IsType<NotFoundResult>((await Open(behind: "sh-type")).Answer);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-001")]
    public async Task AWelcomeIsAPageLikeAnyOther()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        GivenARecap(DeckOf() with { Hello = new HelloSlide(813, false) });

        var (answer, page) = await Open();

        Assert.IsType<PageResult>(answer);
        Assert.NotNull(page.Recap.Deck.Hello);
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-014")]
    public async Task WithoutARecapThePageInItsPlaceOpensWithTheChartItNames()
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);
        var onPhoenix = LogIn with { Mix = MixEnum.Phoenix };
        var left = new InPlaceOfARecap.NothingThisYear(2, 0, new ScoreOnAMix(MixEnum.Phoenix, onPhoenix.Id, 960_200));
        GivenARecap(null, left);
        Mediator.Setup(m => m.Send(new GetChartsQuery(MixEnum.Phoenix, null, null, null, false), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { onPhoenix });

        var (answer, page) = await Open();

        Assert.IsType<PageResult>(answer);
        Assert.Same(left, page.Recap.InItsPlace);
        Assert.Same(onPhoenix, page.Recap.ChartOn(MixEnum.Phoenix, onPhoenix.Id));
    }
}
