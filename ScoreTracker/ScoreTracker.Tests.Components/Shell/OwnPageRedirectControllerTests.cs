using System;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Controllers;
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
        var currentUser = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn == isSignedIn && c.User == PlayerSix);

        var answer = Assert.IsType<LocalRedirectResult>(new OwnPageRedirectController(currentUser).Open(page));

        Assert.Equal((address, false), (answer.Url, answer.Permanent));
    }
}
