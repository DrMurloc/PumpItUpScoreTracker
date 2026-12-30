using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartVideoTests : ComponentTestBase
{
    private const string Address = "https://www.youtube.com/embed/abc";

    private static readonly Song Odin = SampleCharts.Odin.Song;

    [Fact]
    [Trait("Verifies", "CHARTKIT-001")]
    public void WithAVideoThePictureIsAButtonAndNothingOnThePageLoadsTheVideo()
    {
        var video = Draw(p => p.Add(v => v.Source, Address));

        Assert.Equal(Odin.ImagePath.ToString(), video.Find("img").GetAttribute("src"));
        Assert.Equal("Watch Odin", video.Find("button.start").GetAttribute("aria-label"));
        Assert.Empty(video.FindAll("iframe, video, link, script"));
        Assert.DoesNotContain(video.FindAll("[src], [href]"), each => (each.GetAttribute("src") ?? each.GetAttribute("href"))!.Contains("youtube", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-001")]
    public void WithoutAVideoItIsOnlyThePicture()
    {
        var video = Draw(p => p.Add(v => v.Source, null));

        Assert.Single(video.FindAll("img"));
        Assert.Empty(video.FindAll("button, [role=status]"));
    }

    [Theory]
    [InlineData(VideoSide.Left, "This chart is on the left side of the video", "▲S17*", "S22▲")]
    [InlineData(VideoSide.Right, "This chart is on the right side of the video", "▲S22", "S17▲*")]
    [Trait("Verifies", "CHARTKIT-001")]
    public void UnderAVideoTwoChartsShareEachHalfNamesItsChart(VideoSide half, string read, string left, string right)
    {
        var strip = Draw(p => p.Add(v => v.Source, Address).Add(v => v.Half, half).Add(v => v.OwnLabel, "S17").Add(v => v.PartnerLabel, "S22")).Find(".halves");

        Assert.Equal(read, strip.QuerySelector(".piu-hide")!.TextContent);
        Assert.Equal([left, right], strip.QuerySelectorAll("[aria-hidden] > span").Select(side => side.TextContent + (side.HasAttribute("data-own") ? "*" : "")));
    }

    [Fact]
    public void NobodyKnowsTheOtherChartThenItsHalfStaysEmpty()
    {
        var strip = Draw(p => p.Add(v => v.Source, Address).Add(v => v.Half, VideoSide.Right).Add(v => v.OwnLabel, "S22")).Find(".halves");

        Assert.Equal(["", "S22▲"], strip.QuerySelectorAll("[aria-hidden] > span").Select(side => side.TextContent));
        Assert.Empty(Draw(p => p.Add(v => v.Source, Address)).FindAll(".halves"));
    }

    private IRenderedComponent<ChartVideo> Draw(Action<ComponentParameterCollectionBuilder<ChartVideo>> more) => RenderComponent<ChartVideo>(p =>
    {
        p.Add(v => v.Song, Odin);
        more(p);
    });
}
