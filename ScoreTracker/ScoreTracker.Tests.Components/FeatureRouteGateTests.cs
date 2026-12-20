using System;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FeatureRouteGateTests : ComponentTestBase
{
    private static readonly User Player = new(Guid.NewGuid(), Name.From("PlayerOne"), true, null,
        new Uri("https://example.com/p.png"), null);

    [BehindToggle(FeatureToggle.Seasons)]
    private sealed class HiddenPage : ComponentBase;

    private sealed class OpenPage : ComponentBase;

    private bool _notFound;

    private IRenderedComponent<FeatureRouteGate> RenderGate(Type page)
    {
        Services.GetRequiredService<FakeNavigationManager>().OnNotFound += (_, _) => _notFound = true;
        return RenderComponent<FeatureRouteGate>(p => p
            .Add(g => g.PageType, page)
            .AddChildContent("<p id=\"page\">the page</p>"));
    }

    private void SignIn(User? user)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(user != null);
        if (user != null) CurrentUser.SetupGet(c => c.User).Returns(user);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-002")]
    public void APlayerGetsNotFoundForAHiddenPage()
    {
        Toggles.Set(FeatureToggle.Seasons, FeatureState.SemiDark);
        SignIn(Player);

        var gate = RenderGate(typeof(HiddenPage));

        Assert.Empty(gate.FindAll("#page"));
        Assert.True(_notFound);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-002")]
    public void TheOwnerGetsTheSamePage()
    {
        Toggles.Set(FeatureToggle.Seasons, FeatureState.SemiDark);
        SignIn(Owner);

        var gate = RenderGate(typeof(HiddenPage));

        Assert.Single(gate.FindAll("#page"));
        Assert.False(_notFound);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-002")]
    public void APageWithNoToggleOpensForAVisitor()
    {
        SignIn(null);

        var gate = RenderGate(typeof(OpenPage));

        Assert.Single(gate.FindAll("#page"));
        Assert.False(_notFound);
    }
}
