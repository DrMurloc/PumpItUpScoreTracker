using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Middleware;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ImportScoresAddressTests
{
    private static readonly User PlayerTwo = new(Guid.NewGuid(), "PlayerTwo", true, null, new Uri("https://piu.test/avatar.png"), null);
    private static readonly User Owner = new(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"), "Owner", true, null, new Uri("https://piu.test/avatar.png"), null);

    [Theory]
    [Trait("Verifies", "IMPORT-003")]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Rise, false)]
    [InlineData(MixEnum.RiseArcade, false)]
    [InlineData(MixEnum.XX, false)]
    [InlineData(MixEnum.Prime2, false)]
    public async Task OnceItIsLiveTheAddressLeadsToTheOwnSessionsPageOnAMixWithAnOfficialSite(MixEnum mix, bool leadsAway)
    {
        var (answer, isTheOldPage) = await OpenAsync(PlayerTwo, FeatureState.Live, mix);

        Assert.Equal((leadsAway ? 302 : 200, leadsAway ? $"/Player/{PlayerTwo.Id}/Sessions?options=open" : "", !leadsAway), (answer.StatusCode, answer.Headers.Location.ToString(), isTheOldPage));
    }

    [Theory]
    [Trait("Verifies", "IMPORT-003")]
    [Trait("Verifies", "TOGGLE-002")]
    [InlineData(FeatureState.Dark, false, false)]
    [InlineData(FeatureState.Dark, true, false)]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    public async Task UntilThenItLeadsAwayOnlyWhoSeesTheNewPage(FeatureState state, bool isTheOwner, bool leadsAway)
    {
        var (_, isTheOldPage) = await OpenAsync(isTheOwner ? Owner : PlayerTwo, state, MixEnum.Phoenix2);

        Assert.Equal(!leadsAway, isTheOldPage);
    }

    [Fact]
    [Trait("Verifies", "IMPORT-001")]
    public async Task AVisitorStillGetsTheOldPageWhichSendsThemToSignIn()
    {
        var (_, isTheOldPage) = await OpenAsync(null, FeatureState.Live, MixEnum.Phoenix2);

        Assert.True(isTheOldPage);
    }

    private static async Task<(HttpResponse Answer, bool IsTheOldPage)> OpenAsync(User? reader, FeatureState state, MixEnum mix)
    {
        var currentUser = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn == (reader != null) && c.User == reader);
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<string, string> { ["Universal__CurrentMix"] = $"{mix}" });
        var toggles = new FakeFeatureToggles();
        toggles.Set(FeatureToggle.Skyline, state);
        var wentOn = false;
        var address = new ImportScoresAddressMiddleware(_ =>
        {
            wentOn = true;
            return Task.CompletedTask;
        });
        var visit = new DefaultHttpContext { Request = { Path = ImportScoresAddressMiddleware.Address } };
        await address.InvokeAsync(visit, currentUser, new FeatureGate(toggles, currentUser), new ShellModelFactory(mediator.Object, currentUser, new MemoryCache(new MemoryCacheOptions()), new ShellContext()));
        return (visit.Response, wentOn);
    }
}
