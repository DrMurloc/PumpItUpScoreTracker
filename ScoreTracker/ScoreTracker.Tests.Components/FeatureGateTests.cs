using System;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Domain.Models;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FeatureGateTests : ComponentTestBase
{
    private IRenderedFragment RenderMenu()
    {
        var features = Services.GetRequiredService<FeatureGate>();
        return Render(builder =>
        {
            builder.AddMarkupContent(0, "<a id=\"tier-lists\">Tier Lists</a>");
            if (features.IsOn(FeatureToggle.Seasons)) builder.AddMarkupContent(1, "<a id=\"seasons\">Seasons</a>");
        });
    }

    [Theory]
    [InlineData(FeatureState.Dark, false)]
    [InlineData(FeatureState.SemiDark, true)]
    [InlineData(FeatureState.Live, true)]
    [Trait("Verifies", "TOGGLE-003")]
    public void TheOwnersMenuHoldsTheEntryUnlessItIsDark(FeatureState state, bool shown)
    {
        Toggles.Set(FeatureToggle.Seasons, state);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);

        Assert.Equal(shown, RenderMenu().FindAll("#seasons").Count == 1);
    }

    [Theory]
    [InlineData(FeatureState.SemiDark, false)]
    [InlineData(FeatureState.Live, true)]
    [Trait("Verifies", "TOGGLE-003")]
    public void AVisitorsMenuHoldsTheEntryOnlyOnceItIsLive(FeatureState state, bool shown)
    {
        Toggles.Set(FeatureToggle.Seasons, state);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(false);

        var menu = RenderMenu();

        Assert.Equal(shown, menu.FindAll("#seasons").Count == 1);
        Assert.Single(menu.FindAll("#tier-lists"));
    }
}
