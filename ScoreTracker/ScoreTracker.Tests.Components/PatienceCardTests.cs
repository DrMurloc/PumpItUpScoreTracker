using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PatienceCardTests : ComponentTestBase
{
    private readonly Mock<IRandomNumberGenerator> _random = new();

    public PatienceCardTests()
    {
        Services.AddSingleton(_random.Object);
    }

    [Fact]
    public void TheCardSaysWhatIsHappeningAndKeepsTheFlavourSeparate()
    {
        var cut = Render("Working out your projections.");

        Assert.Equal("Working out your projections.", cut.Find(".patience-sub").TextContent.Trim());
        Assert.False(string.IsNullOrWhiteSpace(cut.Find(".patience-line").TextContent));
    }

    [Fact]
    public void ThePadHasFivePanelsBecauseThatIsWhatAPadHas()
    {
        var cut = Render("Anything.");

        Assert.Equal(5, cut.FindAll(".patience-panel").Count);
    }

    [Fact]
    public void ThePhraseComesFromTheSeamRatherThanFromAmbientRandomness()
    {
        _random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
        var first = Render("Anything.").Find(".patience-line").TextContent;

        _random.Setup(r => r.Next(It.IsAny<int>())).Returns(1);
        var second = Render("Anything.").Find(".patience-line").TextContent;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void ThePadStartsOnOneOfTheRealStepPatterns()
    {
        _random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
        var pad = Render("Anything.").Find(".patience-pad");

        Assert.Contains("patience-mrun", pad.ClassList);
    }

    [Fact]
    public void TheStartingPatternComesFromTheSameSeamAsThePhrase()
    {
        _random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
        var first = Render("Anything.").Find(".patience-pad").ClassName;

        _random.Setup(r => r.Next(It.IsAny<int>())).Returns(2);
        var second = Render("Anything.").Find(".patience-pad").ClassName;

        Assert.NotEqual(first, second);
    }

    private IRenderedComponent<PatienceCard> Render(string explanation)
    {
        return RenderComponent<PatienceCard>(p => p.Add(x => x.Explanation, explanation));
    }
}
