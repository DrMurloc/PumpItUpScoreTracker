using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Security;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class HttpContextUserAccessorTests
{
    private static ClaimsPrincipal Authenticated(Guid userId)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, "Tester"),
            new Claim(ScoreTrackerClaimTypes.IsPublic, "true")
        }, "TestAuth"));
    }

    private static Mock<IHttpContextAccessor> ContextWith(ClaimsPrincipal? user)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.SetupGet(a => a.HttpContext)
            .Returns(user == null ? null : new DefaultHttpContext { User = user });
        return accessor;
    }

    [Fact]
    public void CachesTheUserOnFirstReadSoALaterNullHttpContextStaysLoggedIn()
    {
        var userId = Guid.NewGuid();
        var accessor = ContextWith(Authenticated(userId));
        var sut = new HttpContextUserAccessor(accessor.Object, new AmbientUserContext());

        Assert.True(sut.IsLoggedIn);
        Assert.Equal(userId, sut.User.Id);

        accessor.SetupGet(a => a.HttpContext).Returns((HttpContext?)null);
        Assert.True(sut.IsLoggedIn);
        Assert.Equal(userId, sut.User.Id);
    }

    [Theory]
    [InlineData("OR")]
    [InlineData(null)]
    [Trait("Verifies", "SIGNIN-012")]
    public void ASignInCarriesTheStateBesideTheCountry(string? state)
    {
        var account = new User(Guid.NewGuid(), "Tester", true, null, new Uri("https://piuimages.arroweclip.se/avatars/x.png"),
            Places.UnitedStates, State: state == null ? null : UsState.From(state));

        Assert.Equal(account, account.GetClaimsPrincipal().GetUser());
    }

    [Fact]
    public void ASignInFromBeforeThereWereStatesHasNone()
    {
        Assert.Null(Authenticated(Guid.NewGuid()).GetUser().State);
    }

    [Fact]
    public void ReportsLoggedOutWhenThereIsNoContextAndNothingCached()
    {
        var sut = new HttpContextUserAccessor(ContextWith(null).Object, new AmbientUserContext());

        Assert.False(sut.IsLoggedIn);
        Assert.Throws<ScoreTracker.Domain.Exceptions.UserNotLoggedInException>(() => sut.User);
    }

    [Fact]
    public void SetScopedUserEstablishesTheUserWithNoRequestContext()
    {
        var userId = Guid.NewGuid();
        var sut = new HttpContextUserAccessor(ContextWith(null).Object, new AmbientUserContext());

        sut.SetScopedUser(new User(userId, "Tester", true, null,
            new Uri("https://piuimages.arroweclip.se/avatars/x.png"), null, false));

        Assert.True(sut.IsLoggedIn);
        Assert.Equal(userId, sut.User.Id);
    }
}
