using System;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Web.Accessors;
using ScoreTracker.Web.Components.Account;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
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

    private async Task<ITempDataDictionary> LeaveAsync(FeatureState state, DateTimeOffset? purgeAfter, User? whoseSignInHasEnded)
    {
        _http.RequestServices = new ServiceCollection().AddSingleton(_signIns.Object).BuildServiceProvider();
        if (whoseSignInHasEnded != null) _http.Features.Set(new EndedSignIn(whoseSignInHasEnded.GetClaimsPrincipal()));
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new GetPendingAccountDeletionQuery(PlayerSix.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(purgeAfter is { } day ? new PendingAccountDeletion(day.AddDays(-7), day) : null);
        var toggles = new Mock<IFeatureToggleReader>();
        toggles.Setup(t => t.IsOnFor(FeatureToggle.AccountPage, It.IsAny<User?>())).Returns(state == FeatureState.Live);
        var kept = new TempDataDictionary(_http, Mock.Of<ITempDataProvider>());

        var answer = await new LogoutController(mediator.Object, Mock.Of<ICurrentUserAccessor>())
            { ControllerContext = new ControllerContext { HttpContext = _http }, TempData = kept }.Leave(toggles.Object);

        if (whoseSignInHasEnded == null) Assert.Equal("/Login", Assert.IsType<RedirectResult>(answer).Url);
        else AssertForgets(answer, whoseSignInHasEnded);
        _signIns.Verify(s => s.SignOutAsync(_http, null, null), Times.Once);
        return kept;
    }

    [Fact]
    [Trait("Verifies", "DELDATA-013")]
    public async Task WhoeverAskedToBeDeletedIsSignedOutAndTheSignInPageIsToldTheDayThatIsSaved()
    {
        var day = new DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero);

        var kept = await LeaveAsync(FeatureState.Live, day, PlayerSix);

        Assert.Equal(DateOnly.FromDateTime(day.LocalDateTime).DayNumber, kept[LeavingLine.LastDay]);
    }

    [Theory]
    [Trait("Verifies", "DELDATA-013")]
    [InlineData(FeatureState.Dark, true, true)]
    [InlineData(FeatureState.Live, false, true)]
    [InlineData(FeatureState.Live, true, false)]
    public async Task WithTheNewPageOffNothingScheduledOrNobodyThereTheSignInPageIsToldNothing(FeatureState state, bool isScheduled, bool isSomebody)
    {
        Assert.Empty(await LeaveAsync(state, isScheduled ? DateTimeOffset.UtcNow.AddDays(7) : null, isSomebody ? PlayerSix : null));
    }

    [Theory]
    [Trait("Verifies", "MERGE-012")]
    [Trait("Verifies", "RECENT-011")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task WhoeverKeptTheOtherAccountIsSignedOutAndTheSignInPageIsToldItsName(bool theyMerged)
    {
        var left = new LeftForThePlayer(new MemoryCache(new MemoryCacheOptions()));
        left.Leave(theyMerged ? PlayerSix.Id : Guid.NewGuid(), new AccountKeptInstead("2027-01-01"));
        _http.RequestServices = new ServiceCollection().AddSingleton(_signIns.Object).BuildServiceProvider();
        _http.Features.Set(new EndedSignIn(PlayerSix.GetClaimsPrincipal()));
        var kept = new TempDataDictionary(_http, Mock.Of<ITempDataProvider>());

        var answer = await new LogoutController(Mock.Of<IMediator>(), Mock.Of<ICurrentUserAccessor>())
            { ControllerContext = new ControllerContext { HttpContext = _http }, TempData = kept }.LeaveForTheAccountKept(left);

        AssertForgets(answer, PlayerSix);
        _signIns.Verify(s => s.SignOutAsync(_http, null, null), Times.Once);
        Assert.Equal(theyMerged ? new[] { "2027-01-01" } : null, kept[KeptLine.Name]);
        Assert.Null(left.Take<AccountKeptInstead>(PlayerSix.Id));
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    public async Task AVisitorKeepsTheirList()
    {
        Assert.Equal("/Login", Assert.IsType<RedirectResult>(await LogOutAsync(null)).Url);
        Assert.False(_http.Response.Headers.ContainsKey("Cache-Control"));
    }
}
