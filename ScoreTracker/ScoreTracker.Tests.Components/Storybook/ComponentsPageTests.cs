using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Endpoints;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using Xunit;
using ComponentsPage = ScoreTracker.Web.Pages.Components;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class ComponentsPageTests : StorybookTestBase
{
    private static readonly User Player =
        new(Guid.NewGuid(), Name.From("PlayerOne"), true, null, new Uri("https://example.com/p.png"), null);

    private bool _notFound;

    [Fact]
    [Trait("Verifies", "STORY-001")]
    [Trait("Verifies", "STORY-002")]
    public void OnceItIsLiveAVisitorOpensAPageInAnyLetters()
    {
        Toggles.Set(FeatureToggle.ComponentLibrary, FeatureState.Live);

        Assert.Equal("Icon button", Page("iconbutton").Find("h1").TextContent);
        Assert.False(_notFound);
    }

    [Fact]
    public void UntilThenItOpensForTheOwnerAlone()
    {
        Toggles.Set(FeatureToggle.ComponentLibrary, FeatureState.SemiDark);

        SignIn(Owner);
        Assert.NotEmpty(Page(null).FindAll("h1"));
        Assert.False(_notFound);

        SignIn(Player);
        Assert.Empty(Page(null).FindAll("h1"));
        Assert.True(_notFound);
    }

    [Fact]
    [Trait("Verifies", "STORY-002")]
    public void ANameNothingHasIsNotFound()
    {
        Toggles.Set(FeatureToggle.ComponentLibrary, FeatureState.Live);

        Assert.Empty(Page("BigRedButton").FindAll("h1"));
        Assert.True(_notFound);
    }

    [Theory]
    [InlineData(FeatureState.Live, "Button", typeof(ComponentsPage), "Button")]
    [InlineData(FeatureState.Live, null, typeof(ComponentsPage), "")]
    [InlineData(FeatureState.Live, "BigRedButton", typeof(ComponentsPage), null)]
    [InlineData(FeatureState.Live, "Button", typeof(About), null)]
    [InlineData(FeatureState.SemiDark, "Button", typeof(ComponentsPage), null)]
    public void OnlyAPageOfTheStorybookThatOpensHasItsDocument(FeatureState state, string? name, Type page, string? story)
    {
        Toggles.Set(FeatureToggle.ComponentLibrary, state);
        SignIn(Player);
        var http = new DefaultHttpContext();
        http.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(new ComponentTypeMetadata(page)), null));
        http.Request.RouteValues = new RouteValueDictionary { ["Name"] = name };

        Assert.Equal(story, new StorybookAddress(Services.GetRequiredService<FeatureGate>()).StoryAt(http)?.Name);
    }

    [Theory]
    [Trait("Verifies", "STORY-001")]
    [Trait("Verifies", "WELCOME-014")]
    [InlineData(FeatureState.Live, new[] { "Source Code", "Components", "Privacy Policy" })]
    [InlineData(FeatureState.SemiDark, new[] { "Source Code", "Privacy Policy" })]
    public void AboutLeadsToItBesideTheSourceCode(FeatureState state, string[] links)
    {
        Toggles.Set(FeatureToggle.ComponentLibrary, state);

        var about = RenderComponent<About>();

        Assert.Equal(links, about.FindAll("a.mud-button").Select(a => a.TextContent.Trim()));
        Assert.All(about.FindAll("a.mud-button[href='/Components']"), a => Assert.Null(a.GetAttribute("target")));
    }

    private IRenderedFragment Page(string? name)
    {
        Services.GetRequiredService<FakeNavigationManager>().OnNotFound += (_, _) => _notFound = true;
        return RenderComponent<FeatureRouteGate>(p => p.Add(gate => gate.PageType, typeof(ComponentsPage))
            .AddChildContent<ComponentsPage>(page => page.Add(c => c.Name, name)));
    }

    private void SignIn(User user)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(user);
    }
}
