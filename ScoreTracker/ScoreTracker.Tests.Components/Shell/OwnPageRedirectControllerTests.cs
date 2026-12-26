using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class OwnPageRedirectControllerTests
{
    private static readonly User PlayerSix = new(Guid.Parse("66666666-6666-6666-6666-666666666666"), "PlayerSix", true, null,
        new Uri("https://piu.test/six.png"), null);

    [Theory]
    [InlineData(null, true, "/Player/66666666-6666-6666-6666-666666666666")]
    [InlineData("Sessions", true, "/Player/66666666-6666-6666-6666-666666666666/Sessions")]
    [InlineData("Sessions", false, "/Login?returnUrl=%2FPlayer%2FMe%2FSessions")]
    [InlineData("..//example.test", true, "/Player/66666666-6666-6666-6666-666666666666/..%2F%2Fexample.test")]
    [Trait("Verifies", "SIGNIN-008")]
    public void YourOwnPageIsFoundOnceTheSiteKnowsWhoYouAre(string? page, bool isSignedIn, string address)
    {
        var answer = Assert.IsType<LocalRedirectResult>(ForPlayerSix(isSignedIn).Open(page));

        Assert.Equal((address, false), (answer.Url, answer.Permanent));
    }

    [Theory]
    [InlineData(true, "/Player/66666666-6666-6666-6666-666666666666/Recap/2026")]
    [InlineData(false, "/Login?returnUrl=%2FRecap%2F2026")]
    [Trait("Verifies", "DECK-022")]
    [Trait("Verifies", "SIGNIN-008")]
    public void TheRecapsAddressLeadsToYourOwnThroughSigningInWhenYouHaveTo(bool isSignedIn, string address)
    {
        var answer = Assert.IsType<LocalRedirectResult>(ForPlayerSix(isSignedIn, FeatureState.Live).OpenRecap("2026"));

        Assert.Equal((address, false), (answer.Url, answer.Permanent));
    }

    [Fact]
    [Trait("Verifies", "DECK-022")]
    public void WhatTheSearchGivesAVisitorForMyRecapGoesTheSameWay()
    {
        var found = Destinations.All.Single(d => d.Id == "my-2026-recap").Address.Replace(Destination.Me, OwnPageRedirectController.Me);

        Assert.Contains(found.Replace("2026", "{edition}"), typeof(OwnPageRedirectController)
            .GetMethod(nameof(OwnPageRedirectController.OpenRecap))!.GetCustomAttributes<HttpMethodAttribute>().Select(at => at.Template));
    }

    [Theory]
    [InlineData(FeatureState.Dark, "2026")]
    [InlineData(FeatureState.SemiDark, "2026")]
    [InlineData(FeatureState.Live, "2031")]
    [Trait("Verifies", "DECK-022")]
    [Trait("Verifies", "TOGGLE-002")]
    public void UntilItIsLiveNobodyIsSentToSignInForIt(FeatureState state, string edition)
    {
        Assert.IsType<NotFoundResult>(ForPlayerSix(false, state).OpenRecap(edition));
        Assert.IsType<NotFoundResult>(ForPlayerSix(true, state).OpenRecap(edition));
    }

    private static OwnPageRedirectController ForPlayerSix(bool isSignedIn, FeatureState recap = FeatureState.Dark)
    {
        var currentUser = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn == isSignedIn && c.User == PlayerSix);
        var toggles = new FakeFeatureToggles();
        toggles.Set(FeatureToggle.Recap2026, recap);
        return new OwnPageRedirectController(currentUser, new FeatureGate(toggles, currentUser));
    }
}
