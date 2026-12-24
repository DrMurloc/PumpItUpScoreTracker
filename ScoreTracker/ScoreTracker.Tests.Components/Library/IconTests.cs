using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class IconTests : ComponentTestBase
{
    [Fact]
    public void EveryIdeaHasAPicture()
    {
        Assert.All(Enum.GetValues<IconName>(), name =>
            Assert.NotEmpty(RenderComponent<Icon>(p => p.Add(i => i.Name, name)).Find("svg").Children));
    }

    [Fact]
    public void BesideWordsItIsLeftOutForAScreenReader()
    {
        var icon = RenderComponent<Icon>(p => p.Add(i => i.Name, IconName.Copy)).Find("svg");

        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Null(icon.GetAttribute("role"));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void AloneItSaysItsLabel()
    {
        var icon = RenderComponent<Icon>(p => p.Add(i => i.Name, IconName.Photo).Add(i => i.Label, "Photo proof")).Find("svg");

        Assert.Equal(("img", "Photo proof"), (icon.GetAttribute("role"), icon.GetAttribute("aria-label")));
        Assert.Null(icon.GetAttribute("aria-hidden"));
    }
}
