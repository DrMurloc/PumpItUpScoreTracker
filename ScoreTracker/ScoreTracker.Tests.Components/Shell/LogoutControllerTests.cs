using System;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Security;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class LogoutControllerTests
{
    private static readonly User PlayerSix = new(Guid.Parse("66666666-6666-6666-6666-666666666666"), "PlayerSix", true, "SIX",
        new Uri("https://piu.test/six.png"), null);

    private readonly DefaultHttpContext _http = new();
    private readonly Mock<IAuthenticationService> _signIns = new();

    private async Task<IActionResult> LogOutAsync(User? signedIn, User? whoseSignInHasEnded = null)
    {
        _http.RequestServices = new ServiceCollection().AddSingleton(_signIns.Object).BuildServiceProvider();
        if (whoseSignInHasEnded != null) _http.Features.Set(new EndedSignIn(whoseSignInHasEnded.GetClaimsPrincipal()));
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.IsLoggedIn).Returns(signedIn != null);
        currentUser.SetupGet(c => c.User).Returns(() => signedIn ?? throw new InvalidOperationException("Nobody is signed in."));

        var answer = await new LogoutController(Mock.Of<IMediator>(), currentUser.Object)
            { ControllerContext = new ControllerContext { HttpContext = _http } }.LogOut();

        _signIns.Verify(s => s.SignOutAsync(_http, null, null), Times.Once);
        return answer;
    }

    private void AssertForgets(IActionResult answer, User account)
    {
        var page = Assert.IsType<ContentResult>(answer);
        Assert.Equal("text/html; charset=utf-8", page.ContentType);
        Assert.Equal("no-store", _http.Response.Headers.CacheControl.ToString());
        Assert.Contains($"localStorage.removeItem('recent-pages:{account.Id}');", page.Content);
        Assert.Contains("location.replace('/Login');", page.Content);
        Assert.Contains("""<noscript><meta http-equiv="refresh" content="0;url=/Login" /></noscript>""", page.Content);
        Assert.Equal(2, page.Content!.Split("<script>").Length);
        Assert.All(new[] { account.Name.ToString(), "piu.test", "<script ", "src=", "<link", "clarity" },
            piece => Assert.DoesNotContain(piece, page.Content, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "SIGNIN-011")]
    public async Task WhoeverIsSignedInLeavesThroughAPageThatForgetsTheirList()
    {
        AssertForgets(await LogOutAsync(PlayerSix), PlayerSix);
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "DELDATA-013")]
    [Trait("Verifies", "MERGE-012")]
    public async Task ADeletionOrAMergeThatEndedTheSignInFirstStillSaysWhoLeaves()
    {
        AssertForgets(await LogOutAsync(null, PlayerSix), PlayerSix);
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    public async Task AVisitorKeepsTheirList()
    {
        Assert.Equal("/Login", Assert.IsType<RedirectResult>(await LogOutAsync(null)).Url);
        Assert.False(_http.Response.Headers.ContainsKey("Cache-Control"));
    }
}
