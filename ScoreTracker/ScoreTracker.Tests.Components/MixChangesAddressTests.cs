using Microsoft.AspNetCore.Http;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Middleware;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MixChangesAddressTests
{
    private static readonly User PlayerTwo = new(Guid.NewGuid(), "PlayerTwo", true, null, new Uri("https://piu.test/avatar.png"), null);
    private static readonly User Owner = new(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"), "Owner", true, null, new Uri("https://piu.test/avatar.png"), null);

    [Theory]
    [Trait("Verifies", "MIXPAGE-009")]
    [InlineData("/MixChanges", "/Mixes/prime?Show=up")]
    [InlineData("/mixchanges/", "/Mixes/prime?Show=up")]
    [InlineData("/MixChanges/phoenix/phoenix-2", "/Mixes/phoenix-2?Show=up")]
    [InlineData("/MixChanges/XX/Phoenix-2", "/Mixes/phoenix-2?From=xx&Show=up")]
    [InlineData("/MixChanges/phoenix-2/phoenix", "/Mixes/phoenix?From=phoenix-2&Show=up")]
    [InlineData("/MixChanges/rise/phoenix-2", "/Mixes/phoenix-2?From=rise&Show=up")]
    [InlineData("/MixChanges/2nd-ultimate-remix/the-1st-dance-floor", "/Mixes/the-1st-dance-floor?Show=up")]
    [InlineData("/MixChanges/xx/xx", "/Mixes/prime?Show=up")]
    [InlineData("/MixChanges/no-such-mix/phoenix-2", "/Mixes/prime?Show=up")]
    [InlineData("/MixChanges/xx/<script>", "/Mixes/prime?Show=up")]
    public async Task OnceItIsLiveAnOlderAddressLeadsToTheMixsPageForNowAndNobodyKeepsTheAnswer(string path, string leadsTo)
    {
        var (answer, isTheOldPage) = await OpenAsync(path, null, FeatureState.Live);

        Assert.Equal((302, leadsTo, "no-store", false), (answer.StatusCode, answer.Headers.Location.ToString(), answer.Headers.CacheControl.ToString(), isTheOldPage));
    }

    [Theory]
    [Trait("Verifies", "TOGGLE-002")]
    [InlineData(FeatureState.Dark, true, true)]
    [InlineData(FeatureState.SemiDark, false, true)]
    [InlineData(FeatureState.SemiDark, true, false)]
    public async Task UntilThenItLeadsAwayOnlyWhoSeesTheNewPages(FeatureState state, bool isTheOwner, bool isTheOldPage)
    {
        var (answer, wentOn) = await OpenAsync("/MixChanges/phoenix/phoenix-2", isTheOwner ? Owner : PlayerTwo, state);

        Assert.Equal((isTheOldPage, isTheOldPage ? 0 : 1), (wentOn, answer.Headers.CacheControl.Count));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-009")]
    [InlineData("/MixChanges/phoenix")]
    [InlineData("/MixChanges/phoenix/phoenix-2/songs")]
    public async Task AnAddressItNeverHadIsNobodysBusiness(string path)
    {
        Assert.True((await OpenAsync(path, null, FeatureState.Live)).IsTheOldPage);
    }

    private static async Task<(HttpResponse Answer, bool IsTheOldPage)> OpenAsync(string path, User? reader, FeatureState state)
    {
        var currentUser = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn == (reader != null) && c.User == reader);
        var settings = new Mock<IUiSettingsAccessor>();
        settings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Prime);
        var toggles = new FakeFeatureToggles();
        toggles.Set(FeatureToggle.EveryMix, state);
        var wentOn = false;
        var address = new MixChangesAddressMiddleware(_ =>
        {
            wentOn = true;
            return Task.CompletedTask;
        });
        var visit = new DefaultHttpContext { Request = { Path = path } };
        await address.InvokeAsync(visit, new FeatureGate(toggles, currentUser), settings.Object);
        return (visit.Response, wentOn);
    }
}
