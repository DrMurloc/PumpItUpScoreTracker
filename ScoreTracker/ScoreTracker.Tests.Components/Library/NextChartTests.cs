using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NextChartTests : ComponentTestBase
{
    private static readonly Song Odin = SampleCharts.Odin.Song;

    [Theory]
    [InlineData(ChartWay.Next, "Next J Odin", "J")]
    [InlineData(ChartWay.Previous, "Previous K Odin", "K")]
    [InlineData(ChartWay.Back, "Back to Odin", null)]
    public async Task ItShowsWhereItLeadsAndThePageHearsThePress(ChartWay way, string words, string? key)
    {
        var pressed = 0;
        var button = RenderComponent<NextChart>(p => p.Add(n => n.Song, Odin).Add(n => n.Way, way).Add(n => n.OnClick, EventCallback.Factory.Create(this, () => pressed++))).Find("button");

        Assert.Equal(Odin.ImagePath.ToString(), button.QuerySelector("img")!.GetAttribute("src"));
        Assert.Equal(words, string.Join(' ', button.QuerySelectorAll("small, kbd, b").Select(part => string.Concat(part.ChildNodes.Where(node => node.NodeType == AngleSharp.Dom.NodeType.Text).Select(node => node.TextContent)).Trim())));
        Assert.Equal(key, button.GetAttribute("aria-keyshortcuts"));

        await button.ClickAsync(new MouseEventArgs());

        Assert.Equal(1, pressed);
    }

    [Fact]
    public void AtTheEndOfTheListItIsOffAndKeepsItsPlace()
    {
        var button = RenderComponent<NextChart>(p => p.Add(n => n.Song, null)).Find("button");

        Assert.True(button.HasAttribute("disabled"));
        Assert.Empty(button.QuerySelectorAll("img"));
        Assert.NotNull(button.QuerySelector(".pic > .piu-icon"));
    }
}
