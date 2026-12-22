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

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "HOME-009")]
    public void EveryWidgetIsAvailableOnThePhoenixAndTheRiseMixes(MixEnum mix)
    {
        Assert.All(WidgetRegistry.All, d => Assert.Contains(mix, d.SupportedMixes));
    }

    [Theory]
    [InlineData("competitive-level")]
    [InlineData("folder-levels")]
    [InlineData("suggested-charts")]
    [Trait("Verifies", "HOME-009")]
    public void TheLevelAndSuggestionWidgetsRunOnNoOtherMix(string typeId)
    {
        Assert.Equal(new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade },
            WidgetRegistry.TryGet(typeId)!.SupportedMixes.ToArray());
    }

    [Theory]
    [InlineData("weekly-challenge")]
    [InlineData("daily-step")]
    [Trait("Verifies", "HOME-009")]
    public void TheBoardWidgetsRunOnEveryMixThatRunsABoard(string typeId)
    {
        Assert.Equal(new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade },
            WidgetRegistry.TryGet(typeId)!.SupportedMixes.ToArray());
    }

    [Fact]
    [Trait("Verifies", "HOME-009")]
    public void CompeteOnRiseArcadeHoldsTheBoardsAndTheHighlightsFeed()
    {
        var compete = WidgetRegistry.All
            .Where(d => d.Category == WidgetCategory.Compete && d.SupportedMixes.Contains(MixEnum.RiseArcade))
            .Select(d => d.TypeId).ToArray();

        Assert.Equal(new[] { "weekly-challenge", "community-highlights", "daily-step" }, compete);
    }

    [Fact]
    [Trait("Verifies", "HOME-009")]
    [Trait("Verifies", "COMPWID-002")]
    public void TheHighlightsFeedRunsOnBothPhoenixMixesAndBothRiseMixes()
    {
        var mixes = new[] { MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade };
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "community-highlights", null, 0, "2x2", "{}", 1);

        var panel = RenderComponent<CommunityHighlightsConfigPanel>(p => p.Add(c => c.Widget, widget));

        Assert.Equal(mixes, WidgetRegistry.TryGet("community-highlights")!.SupportedMixes.ToArray());
        Assert.Equal(new MixEnum?[] { null }.Concat(mixes.Select(m => (MixEnum?)m)),
            panel.FindComponents<MudBlazor.MudSelectItem<MixEnum?>>().Select(i => i.Instance.Value));
    }

    [Theory]
    [InlineData("weekly-challenge")]
    [InlineData("daily-step")]
    [Trait("Verifies", "COMPWID-002")]
    public void TheBoardWidgetsMixSettingOffersFollowAndTheFourBoardMixes(string typeId)
    {
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), typeId, null, 0, "1x1", "{}", 1);
        IRenderedFragment panel = typeId == "weekly-challenge"
            ? RenderComponent<WeeklyConfigPanel>(p => p.Add(c => c.Widget, widget))
            : RenderComponent<DailyStepConfigPanel>(p => p.Add(c => c.Widget, widget));

        Assert.Equal(new MixEnum?[] { null, MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade },
            panel.FindComponents<MudBlazor.MudSelectItem<MixEnum?>>().Select(i => i.Instance.Value).ToArray());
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
