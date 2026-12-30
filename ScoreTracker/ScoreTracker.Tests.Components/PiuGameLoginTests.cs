using System.Security.Authentication;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PiuGameLoginTests : ComponentTestBase
{
    [Theory]
    [Trait("Verifies", "SIGNIN-006")]
    [InlineData("the wrong password", "wrong", typeof(InvalidCredentialException), "Invalid username or password")]
    [InlineData("no password", " ", null, "Invalid username or password")]
    [InlineData("no game played yet", "right", typeof(NoGameAccountAssociatedException), "Your account is not associated with a game profile yet. Play a game on your account first, then try again.")]
    [InlineData("the official site away", "right", typeof(HttpRequestException), "Could not reach PIUGAME, try again later")]
    public async Task ARefusedSignInLeadsBackToTheFormWhichSaysWhyAndKeepsTheWayBack(string what, string password, Type? refusal, string says)
    {
        if (refusal != null) Mediator.Setup(m => m.Send(It.IsAny<GetPiuGameAccountIdentityQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync((Exception)Activator.CreateInstance(refusal)!);
        var request = new DefaultHttpContext { Request = { Host = new HostString("scores.example"), Headers = { Origin = "https://scores.example" } } };
        var signIn = new LoginController(Mediator.Object, CurrentUser.Object, Options.Create(new DevAuthConfiguration()), new AccountProofService(new MemoryCache(new MemoryCacheOptions())))
        {
            ControllerContext = new ControllerContext { HttpContext = request }
        };

        var answer = Assert.IsType<LocalRedirectResult>(await signIn.PiuGameLogin("nightjar", password, "/CommunityTools"));
        this.RenderInteractive();
        Services.GetRequiredService<FakeNavigationManager>().NavigateTo(answer.Url);
        var form = RenderComponent<PiuGameLogin>();

        Assert.True(answer.Url.StartsWith("/PiuGameLogin?", StringComparison.Ordinal), $"{what} led to {answer.Url}");
        Assert.Equal(says, form.Find(".mud-alert-text-error .mud-alert-message").TextContent.Trim());
        Assert.Equal("/CommunityTools", form.Find("input[name=returnUrl]").GetAttribute("value"));
        CurrentUser.Verify(c => c.SetCurrentUser(It.IsAny<User>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetPiuGameAccountIdentityQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(refusal == null ? 0 : 1));
    }
}
