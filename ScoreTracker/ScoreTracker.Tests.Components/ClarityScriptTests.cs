using Bunit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ClarityScriptTests : ComponentTestBase
{
    [Theory]
    [Trait("Verifies", "PAGE-018")]
    [Trait("Verifies", "WELCOME-012")]
    [InlineData("Production", true)]
    [InlineData("Development", false)]
    [InlineData("Storybook", false)]
    public void OnlyTheLiveSiteLoadsClarity(string environment, bool loads)
    {
        Services.AddSingleton(Mock.Of<IWebHostEnvironment>(e => e.EnvironmentName == environment));

        var markup = RenderComponent<ClarityScript>().Markup;

        Assert.Equal(loads, markup.Contains("https://www.clarity.ms/tag/"));
        Assert.Equal(loads, markup.Contains("d2n3fzq6v8"));
    }
}
