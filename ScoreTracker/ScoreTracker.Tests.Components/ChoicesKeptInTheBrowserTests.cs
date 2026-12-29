using MediatR;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.JSInterop;
using Microsoft.JSInterop.Infrastructure;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChoicesKeptInTheBrowserTests
{
    private const string Density = "Density__Charts";

    private readonly Mock<IJSRuntime> _browser = new();
    private string? _kept;

    public ChoicesKeptInTheBrowserTests()
    {
        _browser.Setup(b => b.InvokeAsync<string?>("localStorage.getItem", It.IsAny<object?[]?>()))
            .Returns(() => ValueTask.FromResult(_kept));
        _browser.Setup(b => b.InvokeAsync<IJSVoidResult>("localStorage.setItem", It.IsAny<object?[]?>()))
            .Callback((string _, object?[]? what) => _kept = (string?)what![1])
            .Returns(() => ValueTask.FromResult(Mock.Of<IJSVoidResult>()));
    }

    private UiSettingsAccessor AVisitorOnANewServer()
    {
        return new UiSettingsAccessor(Mock.Of<IMediator>(), Mock.Of<ICurrentUserAccessor>(),
            new ProtectedLocalStorage(_browser.Object, new EphemeralDataProtectionProvider()), new ShellContext());
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-014")]
    public async Task OneTheSiteCannotReadAnyMoreCountsAsNeverMade()
    {
        var before = AVisitorOnANewServer();
        await before.SetSetting(Density, "Compact");
        Assert.Equal("Compact", await before.GetSetting(Density));

        var after = AVisitorOnANewServer();
        Assert.Null(await after.GetSetting(Density));

        await after.SetSetting(Density, "Table");
        Assert.Equal("Table", await after.GetSetting(Density));
    }
}
