using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FormOriginTests
{
    private readonly Mock<IMediator> _mediator = new();

    [Theory]
    [InlineData("https://scores.example", "scores.example")]
    [InlineData("https://Scores.Example", "scores.example")]
    [InlineData("http://localhost:5000", "localhost:5000")]
    public void AcceptsAFormPostedFromThisSite(string origin, string host)
    {
        Assert.True(FormOrigin.IsThisSite(origin, host));
    }

    [Theory]
    [InlineData(null, "scores.example")]
    [InlineData("", "scores.example")]
    [InlineData("null", "scores.example")]
    [InlineData("https://elsewhere.example", "scores.example")]
    [InlineData("https://images.scores.example", "scores.example")]
    [InlineData("https://scores.example.elsewhere.example", "scores.example")]
    [InlineData("https://scores.example:8443", "scores.example")]
    [InlineData("https://scores.example", "")]
    public void RefusesAFormPostedFromAnywhereElse(string? origin, string host)
    {
        Assert.False(FormOrigin.IsThisSite(origin, host));
    }

    [Fact]
    public async Task TheGameSiteSignInRefusesAFormPostedFromAnotherSiteBeforeCheckingCredentials()
    {
        var result = await SignInFrom("https://elsewhere.example").PiuGameLogin("player", "hunter2", null);

        Assert.IsType<BadRequestResult>(result);
        _mediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task TheGameSiteSignInChecksTheCredentialsOfAFormPostedFromThisSite()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPiuGameAccountIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCredentialException());

        var result = await SignInFrom("https://scores.example").PiuGameLogin("player", "hunter2", null);

        Assert.IsType<LocalRedirectResult>(result);
        _mediator.Verify(m => m.Send(It.IsAny<GetPiuGameAccountIdentityQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private LoginController SignInFrom(string origin)
    {
        var context = new DefaultHttpContext();
        context.Request.Host = new HostString("scores.example");
        context.Request.Headers.Origin = origin;
        return new LoginController(_mediator.Object, new Mock<ICurrentUserAccessor>().Object,
            Options.Create(new DevAuthConfiguration()), new AccountProofService(new MemoryCache(new MemoryCacheOptions())))
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
