using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Middleware;
using ScoreTracker.Web.Security;

namespace ScoreTracker.Tests.Api;

[ExcludeFromCodeCoverage]
public sealed class V2AuthenticationTests
{
    private const string ToolKey = "piu_scores_live_" + Sixty4;
    private const string LegacyToolKey = "pst_live_" + Sixty4;
    private const string Sixty4 = "4f8c21ab90de7715c3a06b28f4e15d934f8c21ab90de7715c3a06b28f4e15d93";

    private static readonly Guid AToolId = Guid.Parse("aaaaaaaa-0000-0000-0000-00000000000a");
    private static readonly Guid AUserId = Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000b");
    private static readonly Guid APersonalToken = Guid.Parse("cccccccc-0000-0000-0000-00000000000c");

    private static Mock<IMediator> Mediator()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.Is<GetToolByApiKeyQuery>(q => q.Key == ToolKey || q.Key == LegacyToolKey),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ToolKeyPrincipal(AToolId, "production"));
        mediator.Setup(m => m.Send(It.Is<GetToolByApiKeyQuery>(q => q.Key != ToolKey && q.Key != LegacyToolKey),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ToolKeyPrincipal?)null);
        mediator.Setup(m => m.Send(It.Is<GetUserByApiTokenQuery>(q => q.ApiToken == APersonalToken),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User(AUserId, Name.From("DrMurloc"), true, null,
                new Uri("https://piuscores.arroweclip.se/avatar.png"), null));
        mediator.Setup(m => m.Send(It.Is<GetUserByApiTokenQuery>(q => q.ApiToken != APersonalToken),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        return mediator;
    }

    private static async Task<AuthenticateResult> Authenticate(string? header) => await (await Handler(header)).Handler.AuthenticateAsync();

    private static async Task<(ToolKeyAuthenticationScheme Handler, HttpContext Context)> Handler(string? header)
    {
        var services = new ServiceCollection();
        services.AddSingleton(Mediator().Object);

        var context = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
        if (header is not null) context.Request.Headers["Authorization"] = header;

        var accessor = new Mock<IHttpContextAccessor>();
        accessor.Setup(a => a.HttpContext).Returns(context);

        var options = new Mock<IOptionsMonitor<AuthenticationSchemeOptions>>();
        options.Setup(o => o.Get(It.IsAny<string>())).Returns(new AuthenticationSchemeOptions());

        var handler = new ToolKeyAuthenticationScheme(options.Object, NullLoggerFactory.Instance,
            UrlEncoder.Default, new FrozenClock(), accessor.Object);
        await handler.InitializeAsync(
            new AuthenticationScheme(ToolKeyAuthenticationScheme.SchemeName, null,
                typeof(ToolKeyAuthenticationScheme)), context);

        return (handler, context);
    }

    [Fact]
    [Trait("Verifies", "ISSUES-006")]
    public async Task AKeyThatIsTurnedAwayLeavesItsReasonForTheLogAndNotItself()
    {
        var (handler, context) = await Handler("Bearer piu_scores_live_nobodys");

        await handler.ChallengeAsync(null);

        Assert.Equal(401, context.Response.StatusCode);
        Assert.Equal("API key is not valid", WhyRefused.Of(context, 401));
    }

    private static string Basic(string user, string password)
    {
        return "Basic " + Convert.ToBase64String(
            Encoding.GetEncoding("iso-8859-1").GetBytes($"{user}:{password}"));
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-001")]
    public async Task ABearerToolKeyResolvesToTheTool()
    {
        var result = await Authenticate($"Bearer {ToolKey}");

        Assert.True(result.Succeeded);
        Assert.Equal(AToolId.ToString(),
            result.Principal!.FindFirstValue(ToolKeyAuthenticationScheme.ToolIdClaim));
        Assert.Equal("production", result.Principal.FindFirstValue(ToolKeyAuthenticationScheme.KeyNameClaim));
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-002")]
    public async Task AToolKeyInTheBasicPasswordPositionAlsoResolvesToTheTool()
    {
        var result = await Authenticate(Basic("anything", ToolKey));

        Assert.True(result.Succeeded);
        Assert.Equal(AToolId.ToString(),
            result.Principal!.FindFirstValue(ToolKeyAuthenticationScheme.ToolIdClaim));
        Assert.Equal("production", result.Principal.FindFirstValue(ToolKeyAuthenticationScheme.KeyNameClaim));
    }

    [Fact]
    public async Task AKeyOnTheOlderPrefixStillAuthenticates()
    {
        Assert.True((await Authenticate($"Bearer {LegacyToolKey}")).Succeeded);
        Assert.True((await Authenticate(Basic("x", LegacyToolKey))).Succeeded);
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-001")]
    public async Task APersonalTokenResolvesToItsUserAndNeverToATool()
    {
        var result = await Authenticate(Basic("anything", APersonalToken.ToString()));

        Assert.True(result.Succeeded);
        Assert.Null(result.Principal!.FindFirstValue(ToolKeyAuthenticationScheme.ToolIdClaim));
        Assert.Null(result.Principal.FindFirstValue(ToolKeyAuthenticationScheme.KeyNameClaim));
        Assert.True(result.Principal.HasClaim(c => c.Type == ToolKeyAuthenticationScheme.PersonalTokenClaim));
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-001")]
    public async Task AToolNeverCarriesThePersonalTokenMark()
    {
        var result = await Authenticate($"Bearer {ToolKey}");

        Assert.False(result.Principal!.HasClaim(c => c.Type == ToolKeyAuthenticationScheme.PersonalTokenClaim));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Bearer not-a-key")]
    [InlineData("Digest whatever")]
    [Trait("Verifies", "APIAUTH-002")]
    [Trait("Verifies", "APIAUTH-003")]
    public async Task NothingElseAuthenticates(string? header)
    {
        Assert.False((await Authenticate(header)).Succeeded);
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-002")]
    [Trait("Verifies", "APIAUTH-003")]
    public async Task AnUnknownPasswordIsRejectedRatherThanTreatedAsEither()
    {
        Assert.False((await Authenticate(Basic("user", "hunter2"))).Succeeded);
        Assert.False((await Authenticate(Basic("user", Guid.NewGuid().ToString()))).Succeeded);
    }

#pragma warning disable CS0618
    private sealed class FrozenClock : ISystemClock
    {
        public DateTimeOffset UtcNow => new(2026, 8, 3, 0, 0, 0, TimeSpan.Zero);
    }
#pragma warning restore CS0618
}
