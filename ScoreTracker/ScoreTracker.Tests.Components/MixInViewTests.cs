using MediatR;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MixInViewTests
{
    private static readonly Guid PlayerId = Guid.NewGuid();

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly ShellContext _shell = new();

    public MixInViewTests()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetAllTournamentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<TournamentRecord>());
    }

    private void SignIn(string? savedMix)
    {
        IDictionary<string, string> settings = new Dictionary<string, string>();
        if (savedMix != null) settings[IUiSettingsAccessor.MixSettingKey] = savedMix;
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User)
            .Returns(new User(PlayerId, "PlayerOne", true, null, new Uri("https://example.com/avatar.png"), null));
        _mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(settings);
    }

    private Task<ShellViewModel> LoadAPage(string? pickedInTheBrowser)
    {
        var http = new DefaultHttpContext();
        if (pickedInTheBrowser != null)
            http.Request.Headers.Cookie = $"{ShellModelFactory.MixCookieName}={pickedInTheBrowser}";
        return new ShellModelFactory(_mediator.Object, _currentUser.Object, new MemoryCache(new MemoryCacheOptions()),
            _shell).BuildAsync(http);
    }

    private Task<MixEnum> WhatThePageReads(ShellContext? shell = null)
    {
        return new UiSettingsAccessor(_mediator.Object, _currentUser.Object,
            new ProtectedLocalStorage(Mock.Of<IJSRuntime>(), new EphemeralDataProtectionProvider()),
            shell ?? _shell).GetSelectedMix();
    }

    [Theory]
    [InlineData(null, MixEnum.Phoenix2)]
    [InlineData("NoSuchMix", MixEnum.Phoenix2)]
    [InlineData("Phoenix", MixEnum.Phoenix)]
    [InlineData("Prime", MixEnum.Prime)]
    [Trait("Verifies", "CURMIX-005")]
    public async Task ASignedOutVisitorSeesTheBrowsersPickOrPhoenix2(string? pickedInTheBrowser, MixEnum seen)
    {
        var shell = await LoadAPage(pickedInTheBrowser);

        Assert.Equal(seen, shell.CurrentMix);
        Assert.Equal(seen, shell.ThemeMix);
        Assert.Equal(seen, _shell.ThemeMix);
        Assert.Equal(seen, await WhatThePageReads());
    }

    [Theory]
    [InlineData(null, null, MixEnum.Phoenix2)]
    [InlineData(null, "Phoenix", MixEnum.Phoenix)]
    [InlineData(null, "Prime", MixEnum.Prime)]
    [InlineData("Phoenix", null, MixEnum.Phoenix)]
    [InlineData("Phoenix", "Phoenix2", MixEnum.Phoenix)]
    [InlineData("Phoenix2", "XX", MixEnum.Phoenix2)]
    [Trait("Verifies", "CURMIX-005")]
    public async Task APlayerSeesTheAccountsPickThenTheBrowsersThenPhoenix2(string? saved,
        string? pickedInTheBrowser, MixEnum seen)
    {
        SignIn(saved);

        var shell = await LoadAPage(pickedInTheBrowser);

        Assert.Equal(seen, shell.CurrentMix);
        Assert.Equal(seen, await WhatThePageReads());
    }

    [Theory]
    [InlineData(null, MixEnum.Phoenix2)]
    [InlineData("Phoenix", MixEnum.Phoenix)]
    [InlineData("XX", MixEnum.XX)]
    [Trait("Verifies", "CURMIX-005")]
    public async Task WhereNoPageWasBuiltAPlayersSavedMixStillStands(string? saved, MixEnum seen)
    {
        SignIn(saved);

        Assert.Equal(seen, await WhatThePageReads());
    }

    [Fact]
    [Trait("Verifies", "CURMIX-005")]
    [Trait("Verifies", "CURMIX-007")]
    public async Task TheLivePageReadsTheMixOfTheBrowserThatItsFirstAnswerWasBuiltOn()
    {
        var shell = await LoadAPage("XX");
        var live = new ShellContext();
        using var circuit = new Bunit.TestContext();
        circuit.Services.AddSingleton(live).AddSingleton(Mock.Of<IStringLocalizer<App>>());

        circuit.RenderComponent<ShellMixSeed>(p => p.Add(seed => seed.CurrentMix, shell.CurrentMix));

        Assert.Equal(MixEnum.XX, await WhatThePageReads(live));
    }

    [Fact]
    [Trait("Verifies", "CURMIX-005")]
    public async Task WhereNoPageWasBuiltAVisitorSeesPhoenix2()
    {
        Assert.Equal(MixEnum.Phoenix2, await WhatThePageReads());
        Assert.Equal(MixEnum.Phoenix2, _shell.ThemeMix);
    }
}
