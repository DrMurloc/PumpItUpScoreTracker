using System;
using System.Linq;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class WidgetMixSupportTests : ComponentTestBase
{
    public WidgetMixSupportTests()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User)
            .Returns(new User(Guid.NewGuid(), "Me", true, null, new Uri("https://piu.test/me.png"), null));
        Services.AddSingleton(Mock.Of<IUiNotificationHub>());
    }

    [Theory]
    [InlineData("quick-record")]
    [InlineData("import-scores")]
    [InlineData("by-level-breakdown")]
    [Trait("Verifies", "BYLEVEL-001")]
    [Trait("Verifies", "HOME-009")]
    [Trait("Verifies", "QUICKREC-001")]
    public void TheEveryMixWidgetsSupportLegacyMixes(string typeId)
    {
        var descriptor = WidgetRegistry.TryGet(typeId);

        Assert.NotNull(descriptor);
        Assert.Contains(MixEnum.Prime2, descriptor!.SupportedMixes);
        Assert.Contains(MixEnum.XX, descriptor.SupportedMixes);
        Assert.Contains(MixEnum.FirstDanceFloor, descriptor.SupportedMixes);
    }

    [Fact]
    [Trait("Verifies", "HOME-009")]
    public void EveryWidgetIsAvailableOnPhoenix()
    {
        Assert.All(WidgetRegistry.All, d => Assert.Contains(MixEnum.Phoenix, d.SupportedMixes));
    }

    [Fact]
    [Trait("Verifies", "HOME-012")]
    public void AnUnsupportedWidgetKeepsItsSlotAndSaysWhyItIsEmpty()
    {
        var cut = RenderHost("pumbility", MixEnum.Prime2);

        Assert.Contains("Not available on Prime 2.", cut.Markup);
        Assert.Single(cut.FindAll(".dash-widget"));
    }

    [Fact]
    [Trait("Verifies", "HOME-012")]
    public void AnUnsupportedWidgetIsNeverConstructed()
    {
        Assert.Throws<InvalidOperationException>(() => RenderHost("daily-step", MixEnum.Phoenix));

        var cut = RenderHost("pumbility", MixEnum.Prime2);

        Assert.Contains("Not available on", cut.Markup);
    }

    private IRenderedComponent<WidgetHost> RenderHost(string typeId, MixEnum mix) =>
        RenderComponent<WidgetHost>(p => p
            .Add(h => h.Widget, new HomePageWidgetRecord(Guid.NewGuid(), typeId, null, 0, "1x1", "{}", 1))
            .Add(h => h.EffectiveMix, mix));
}
