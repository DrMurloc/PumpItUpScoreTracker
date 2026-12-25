using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PlaystyleTagTests : ComponentTestBase
{
    [Theory]
    [InlineData(RecapPlayerType.PassPusher, "Pass Pusher", "PP", 1)]
    [InlineData(RecapPlayerType.PassRefiner, "Pass Refiner", "PR", 2)]
    [InlineData(RecapPlayerType.BalancedPlayer, "Balanced Player", "BP", 3)]
    [InlineData(RecapPlayerType.Competitive, "Competitive", "CP", 4)]
    [InlineData(RecapPlayerType.Perfectionist, "Perfectionist", "PF", 5)]
    public void ItIsReadInFullAlsoWhenItShowsTwoLetters(RecapPlayerType style, string words, string letters, int color)
    {
        var tag = RenderComponent<PlaystyleTag>(p => p.Add(t => t.Playstyle, style).Add(t => t.Short, true));

        Assert.Equal((words, letters, "true"), (tag.Find(".long").TextContent, tag.Find(".short").TextContent, tag.Find(".short").GetAttribute("aria-hidden")));
        Assert.Equal(($"--tag:var(--ptype-{color})", true), (tag.Find("span.piu-playstyle").GetAttribute("style"), tag.Find(".piu-playstyle").HasAttribute("data-short")));
    }

    [Fact]
    public void WithTooFewScoresToTellThereIsNothingAndWithAnAddressItIsALink()
    {
        Assert.Equal("", RenderComponent<PlaystyleTag>(p => p.Add(t => t.Playstyle, null)).Markup.Trim());
        Assert.NotNull(RenderComponent<PlaystyleTag>(p => p.Add(t => t.Playstyle, RecapPlayerType.PassPusher).Add(t => t.Href, "/Players")).Find("a.piu-playstyle[href='/Players'] > svg"));
    }
}
