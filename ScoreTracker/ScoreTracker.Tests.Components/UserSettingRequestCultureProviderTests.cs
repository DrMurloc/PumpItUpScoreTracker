using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Web.Services.Localization;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class UserSettingRequestCultureProviderTests
{
    private readonly Mock<IMediator> _mediator = new();

    private HttpContext Context(ClaimsPrincipal? user, IDictionary<string, string>? settings = null)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(settings ?? new Dictionary<string, string>());

        var services = new ServiceCollection();
        services.AddMemoryCache();
        services.AddLogging();
        services.AddSingleton(_mediator.Object);

        return new DefaultHttpContext
        {
            User = user ?? new ClaimsPrincipal(new ClaimsIdentity()),
            RequestServices = services.BuildServiceProvider()
        };
    }

    private static ClaimsPrincipal SignedIn(Guid userId)
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }, "TestAuth"));
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task AnswersWithTheLanguageTheAccountSaved()
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Culture"] = "en-US" });

        var result = await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context);

        Assert.Equal("en-US", Assert.Single(result!.UICultures).Value);
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task OutranksTheBrowserForASignedInPlayer()
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Culture"] = "en-US" });
        context.Request.Headers.AcceptLanguage = "es-ES,es;q=0.9";

        var result = await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context);

        Assert.Equal("en-US", Assert.Single(result!.Cultures).Value);
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task DeclinesForAnAnonymousVisitor()
    {
        var context = Context(null, new Dictionary<string, string> { ["Culture"] = "en-US" });

        Assert.Null(await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context));
        _mediator.Verify(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task DeclinesWhenThePlayerHasNeverChosenALanguage()
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Universal__CurrentMix"] = "Phoenix2" });

        Assert.Null(await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context));
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task DeclinesOnAnUnsupportedStoredCode()
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Culture"] = "zz-ZZ" });

        Assert.Null(await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context));
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task NormalizesStoredCasingToTheCanonicalCode()
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Culture"] = "ES-es" });

        var result = await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context);

        Assert.Equal("es-ES", Assert.Single(result!.UICultures).Value);
    }

    [Theory]
    [InlineData("es", "es-ES")]
    [InlineData(" es-ES ", "es-ES")]
    [InlineData("pt-PT", "pt-BR")]
    [Trait("Verifies", "LANG-004")]
    public async Task PlacesALegacyOrUnlistedStoredCode(string stored, string expected)
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Culture"] = stored });

        var result = await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context);

        Assert.Equal(expected, Assert.Single(result!.UICultures).Value);
    }

    [Fact]
    public async Task ReadsTheSettingsOnceAndServesTheCacheAfterwards()
    {
        var context = Context(SignedIn(Guid.NewGuid()),
            new Dictionary<string, string> { ["Culture"] = "ja-JP" });
        var provider = new UserSettingRequestCultureProvider();

        await provider.DetermineProviderCultureResult(context);
        await provider.DetermineProviderCultureResult(context);

        _mediator.Verify(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "LANG-004")]
    public async Task DeclinesRatherThanThrowingWhenTheSettingsCannotBeRead()
    {
        var context = Context(SignedIn(Guid.NewGuid()));
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("database is having a day"));

        Assert.Null(await new UserSettingRequestCultureProvider().DetermineProviderCultureResult(context));
    }
}
