using System.Net.Http.Json;
using System.Security.Claims;
using AspNet.Security.OAuth.Discord;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Facebook;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Security;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ExternalSignInTests
{
    private const string Cancel = "error=access_denied";
    private const string Allow = "code=a-code";

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<ILogger> _log = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly IServiceProvider _services;

    private Func<HttpResponseMessage> _provider = () => throw new HttpRequestException("No route to the provider");

    public ExternalSignInTests()
    {
        var backchannel = new Backchannel(() => _provider());
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<ILoggerFactory>(f => f.CreateLogger(It.IsAny<string>()) == _log.Object));
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        services.AddAuthentication("DefaultAuthentication")
            .AddCookie("DefaultAuthentication")
            .AddCookie("ExternalAuthentication")
            .AddExternalSignIn(new DiscordConfiguration { ClientId = "an-id", ClientSecret = "a-secret" },
                new GoogleConfiguration { ClientId = "an-id", ClientSecret = "a-secret" },
                new FacebookConfiguration { AppId = "an-id", AppSecret = "a-secret" });
        services.Configure<DiscordAuthenticationOptions>("Discord", o => o.BackchannelHttpHandler = backchannel);
        services.Configure<GoogleOptions>("Google", o => o.BackchannelHttpHandler = backchannel);
        services.Configure<FacebookOptions>("Facebook", o => o.BackchannelHttpHandler = backchannel);
        _services = services.BuildServiceProvider();
    }

    [Theory]
    [InlineData("Discord")]
    [InlineData("Google")]
    [InlineData("Facebook")]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task CancellingAtTheProviderGoesBackToLoginStillCarryingTheReturnAddress(string provider)
    {
        var back = await ComeBack(login => login.SignIn(provider, "/CommunityTools"), Cancel);

        AssertSentBack("/Login?signInResult=Cancelled&returnUrl=%2FCommunityTools", back);
        VerifyLoggedAsAnError(provider, Times.Never());
    }

    [Theory]
    [InlineData("Discord")]
    [InlineData("Google")]
    [InlineData("Facebook")]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task AProviderThatCannotBeReachedGoesBackToLoginAsAFailureAndIsLogged(string provider)
    {
        var back = await ComeBack(login => login.SignIn(provider, "/Developers"), Allow);

        AssertSentBack("/Login?signInResult=Failed&returnUrl=%2FDevelopers", back);
        VerifyLoggedAsAnError(provider, Times.Once());
    }

    [Theory]
    [InlineData("Discord")]
    [InlineData("Google")]
    [InlineData("Facebook")]
    [Trait("Verifies", "SIGNIN-002")]
    public async Task AFinishedSignInStillGoesOnToTheCallback(string provider)
    {
        _provider = () => new HttpResponseMessage
        {
            Content = JsonContent.Create(new { access_token = "a-token", id = "42", name = "PlayerOne" })
        };

        var back = await ComeBack(login => login.SignIn(provider, null), Allow);

        Assert.Equal($"/Login/{provider}/Callback", back.Headers.Location);
        Assert.Contains(back.Headers.SetCookie, c => c!.StartsWith(".AspNetCore.ExternalAuthentication="));
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task CancellingAPageLeftOpenTooLongIsStillACancel()
    {
        var back = await ComeBack(login => login.SignIn("Discord", "/CommunityTools"), Cancel, false);

        AssertSentBack("/Login?signInResult=Cancelled&returnUrl=%2FCommunityTools", back);
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task AnAnswerToNoSignInCarriesNoReturnAddress()
    {
        var back = await Send("/signin-google", $"?{Allow}&state=not-one-of-ours", null);

        AssertSentBack("/Login?signInResult=Failed", back);
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task ACancelDropsAReturnAddressOnAnotherSite()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);

        var back = await ComeBack(login => login.VerifySignIn("Discord", "https://elsewhere.example/"), Cancel);

        AssertSentBack("/Login?signInResult=Cancelled", back);
    }

    [Theory]
    [InlineData("Link", null, "/Account?tab=signin")]
    [InlineData("Link", "/Developers/5f0c3c47/players", "/Developers/5f0c3c47/players")]
    [InlineData("Verify", "/Account/Merge?with=5f0c3c47&returnUrl=%2FSetup",
        "/Account/Merge?with=5f0c3c47&returnUrl=%2FSetup")]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task ASignedInPlayerWhoCancelsIsSentOnToWhereTheyStarted(string flow, string? returnUrl,
        string landsOn)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);

        var back = await ComeBack(login => flow == "Link"
            ? login.LinkSignIn("Discord", returnUrl)
            : login.VerifySignIn("Discord", returnUrl), Cancel);

        AssertSentBack($"/Login?signInResult=Cancelled&returnUrl={Uri.EscapeDataString(landsOn)}", back);
        Assert.Equal(landsOn, await OpenLoginSignedIn(back.Headers.Location.ToString()));
        _mediator.VerifyNoOtherCalls();
    }

    private async Task<HttpResponse> ComeBack(Func<LoginController, Task<IActionResult>> start, string answer,
        bool inTime = true)
    {
        var leaving = NewContext();
        var login = new LoginController(_mediator.Object, _currentUser.Object,
            Options.Create(new DevAuthConfiguration()), new AccountProofService(_cache))
        {
            ControllerContext = new ControllerContext { HttpContext = leaving }
        };
        var challenge = Assert.IsType<ChallengeResult>(await start(login));
        await leaving.ChallengeAsync(challenge.AuthenticationSchemes.Single(), challenge.Properties);

        var asked = QueryHelpers.ParseQuery(new Uri(leaving.Response.Headers.Location.ToString()).Query);
        return await Send(new Uri(asked["redirect_uri"].ToString()).AbsolutePath,
            $"?{answer}&state={Uri.EscapeDataString(asked["state"].ToString())}",
            inTime ? leaving.Response.Headers.SetCookie.ToString().Split(';')[0] : null);
    }

    private async Task<HttpResponse> Send(string path, string query, string? cookie)
    {
        var context = NewContext();
        context.Request.Path = path;
        context.Request.QueryString = new QueryString(query);
        context.Request.Headers.Cookie = cookie;
        await new AuthenticationMiddleware(
            _ => throw new InvalidOperationException("The answer went on to the site"),
            _services.GetRequiredService<IAuthenticationSchemeProvider>()).Invoke(context);
        return context.Response;
    }

    private DefaultHttpContext NewContext()
    {
        var context = new DefaultHttpContext { RequestServices = _services.CreateScope().ServiceProvider };
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("scores.example");
        return context;
    }

    private async Task<string> OpenLoginSignedIn(string location)
    {
        var context = NewContext();
        context.Request.QueryString = new QueryString(location["/Login".Length..]);
        context.User = new ClaimsPrincipal(new ClaimsIdentity("DefaultAuthentication"));
        var page = new FrontDoorModel(_mediator.Object, Options.Create(new DevAuthConfiguration()), _cache,
            Mock.Of<IDateTimeOffsetAccessor>())
        {
            PageContext = new PageContext { HttpContext = context }
        };
        return Assert.IsType<LocalRedirectResult>(await page.OnGetAsync(CancellationToken.None)).Url;
    }

    private static void AssertSentBack(string location, HttpResponse back)
    {
        Assert.Equal(StatusCodes.Status302Found, back.StatusCode);
        Assert.Equal(location, back.Headers.Location);
        Assert.DoesNotContain(back.Headers.SetCookie, c => c!.Contains("Authentication="));
    }

    private void VerifyLoggedAsAnError(string provider, Times times)
    {
        _log.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((line, _) => line.ToString()!.Contains(provider)),
            It.IsNotNull<HttpRequestException>(), It.IsAny<Func<It.IsAnyType, Exception?, string>>()), times);
    }

    private sealed class Backchannel(Func<HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(answer());
        }
    }
}
