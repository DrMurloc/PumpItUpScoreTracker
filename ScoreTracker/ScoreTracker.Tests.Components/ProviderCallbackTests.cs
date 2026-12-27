using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Commands;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ProviderCallbackTests
{
    private static readonly User PlayerOne = new(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/one.png"), null);
    private static readonly User PlayerTwo = new(Guid.NewGuid(), "PlayerTwo", true, null, new Uri("https://piu.test/two.png"), null);

    private readonly Mock<IMediator> _mediator = new();
    private readonly AccountProofService _proofs = new(new MemoryCache(new MemoryCacheOptions()));
    private readonly LeftForThePlayer _left = new(new MemoryCache(new MemoryCacheOptions()));

    private LoginController ComingBack(string? returnUrl)
    {
        var properties = new AuthenticationProperties();
        if (returnUrl != null) properties.Items["returnUrl"] = returnUrl;
        var principal = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "their-id")], "made-up"));
        var signIns = new Mock<IAuthenticationService>();
        signIns.Setup(s => s.AuthenticateAsync(It.IsAny<HttpContext>(), "Discord")).ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(principal, properties, "Discord")));
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        currentUser.SetupGet(c => c.User).Returns(PlayerOne);
        return new LoginController(_mediator.Object, currentUser.Object, Options.Create(new DevAuthConfiguration()), _proofs)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = new ServiceCollection().AddSingleton(signIns.Object).BuildServiceProvider() } }
        };
    }

    private void TheSignInIsHeldBy(User? holder) =>
        _mediator.Setup(m => m.Send(new GetUserByExternalLoginQuery("their-id", "Discord"), It.IsAny<CancellationToken>())).ReturnsAsync(holder);

    [Theory]
    [Trait("Verifies", "SIGNMETH-005")]
    [Trait("Verifies", "SIGNMETH-006")]
    [InlineData(null, "/Account?linkResult=Linked&linkProvider=Discord")]
    [InlineData("/Account?open=signin", "/Account?open=signin")]
    [InlineData("/Developers/7/players", "/Developers/7/players")]
    [InlineData("https://elsewhere.example/", "/Account?linkResult=Linked&linkProvider=Discord")]
    public async Task AConnectedMethodLandsWhereItAlwaysDidAndTheResultWaitsForThatPlayerAlone(string? returnUrl, string landing)
    {
        TheSignInIsHeldBy(null);

        var answer = await ComingBack(returnUrl).LinkCallback("Discord", _left);

        Assert.Equal(landing, Assert.IsType<LocalRedirectResult>(answer).Url);
        _mediator.Verify(m => m.Send(new CreateExternalLoginCommand(PlayerOne.Id, "their-id", "Discord"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Null(_left.Take<SignInMethodConnected>(PlayerTwo.Id));
        Assert.Equal(new SignInMethodConnected("Linked"), _left.Take<SignInMethodConnected>(PlayerOne.Id));
        Assert.Null(_left.Take<SignInMethodConnected>(PlayerOne.Id));
    }

    [Fact]
    [Trait("Verifies", "SIGNMETH-005")]
    public async Task AMethodHeldAlreadyAndOneOfAnotherAccountAreSaidAsSuch()
    {
        TheSignInIsHeldBy(PlayerOne);
        Assert.Equal("/Account?linkResult=AlreadyLinked&linkProvider=Discord", Assert.IsType<LocalRedirectResult>(await ComingBack(null).LinkCallback("Discord", _left)).Url);
        Assert.Equal(new SignInMethodConnected("AlreadyLinked"), _left.Take<SignInMethodConnected>(PlayerOne.Id));

        TheSignInIsHeldBy(PlayerTwo);
        Assert.Equal($"/Account?linkResult=Conflict&linkProvider=Discord&mergeWith={PlayerTwo.Id}", Assert.IsType<LocalRedirectResult>(await ComingBack("/Account?open=signin").LinkCallback("Discord", _left)).Url);
        Assert.Equal(new SignInMethodConnected("Conflict"), _left.Take<SignInMethodConnected>(PlayerOne.Id));
        Assert.True(_proofs.HasProof(PlayerOne.Id, PlayerTwo.Id));
        _mediator.Verify(m => m.Send(It.IsAny<CreateExternalLoginCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "MERGE-004")]
    [Trait("Verifies", "MERGE-005")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ASignInAsProofProvesItsHolderAloneAndComesBackToTheMerge(bool isHeld)
    {
        TheSignInIsHeldBy(isHeld ? PlayerTwo : null);
        var merge = $"/Account/Merge?with={PlayerTwo.Id}";

        var answer = await ComingBack(merge).VerifyCallback("Discord", _left);

        Assert.Equal(merge, Assert.IsType<LocalRedirectResult>(answer).Url);
        Assert.Equal(isHeld, _proofs.HasProof(PlayerOne.Id, PlayerTwo.Id));
        Assert.Equal(new SignInTriedAsProof("Discord"), _left.Take<SignInTriedAsProof>(PlayerOne.Id));
        _mediator.Verify(m => m.Send(It.IsAny<CreateExternalLoginCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
