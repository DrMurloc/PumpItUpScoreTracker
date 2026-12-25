using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ValueTagTests : ComponentTestBase
{
    [Theory]
    [InlineData("364", null)]
    [InlineData("+4.9", "ok")]
    public void OneThatBeginsWithAPlusIsAGain(string value, string? tone)
    {
        Assert.Equal(tone, RenderComponent<ValueTag>(p => p.Add(v => v.Value, value)).Find(".piu-value").GetAttribute("data-tone"));
    }

    [Fact]
    public void AHollowOneSaysWhyToWhoCannotSeeItAndAUnitStandsBehind()
    {
        var tag = RenderComponent<ValueTag>(p => p.Add(v => v.Value, "341").Add(v => v.Unit, "pts").Add(v => v.Hollow, true).Add(v => v.Size, Size.Small));

        Assert.Equal(("341 pts, not in your top 50", "pts", "small"), (tag.Find("[data-hollow]").TextContent, tag.Find(".unit").TextContent, tag.Find(".piu-value").GetAttribute("data-size")));
    }
}
