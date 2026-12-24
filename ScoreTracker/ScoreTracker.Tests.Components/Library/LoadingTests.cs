using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LoadingTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "LIB-004")]
    public void TheFirstTimeItDrawsShapesAndSaysOnceWhatIsComing()
    {
        var loading = RenderComponent<Loading>(p => p.Add(l => l.Label, "Loading the board").AddChildContent("<p>Rows</p>"));

        Assert.Equal("true", loading.Find(".piu-loading").GetAttribute("aria-busy"));
        Assert.Equal("Loading the board", loading.Find("[role=status]").TextContent);
        Assert.Equal("true", loading.Find(".shapes").GetAttribute("aria-hidden"));
        Assert.Empty(loading.FindAll("p"));
    }

    [Theory]
    [Trait("Verifies", "LIB-004")]
    [InlineData(Load.Refreshing, true, false)]
    [InlineData(Load.Replacing, true, true)]
    [InlineData(Load.Ready, false, false)]
    public void WhatWasThereStaysAndTakesPressesUnlessItIsNotWhatWasAskedFor(Load load, bool busy, bool dead)
    {
        var loading = RenderComponent<Loading>(p => p.Add(l => l.Load, load).AddChildContent("<p>S21</p>"));
        var box = loading.Find(".piu-loading");

        Assert.Equal("S21", loading.Find("p").TextContent);
        Assert.Empty(loading.FindAll(".shapes"));
        Assert.Equal((load.ToString().ToLowerInvariant(), busy, dead), (box.GetAttribute("data-load"), box.HasAttribute("aria-busy"), box.HasAttribute("inert")));
        Assert.Equal(busy ? 1 : 0, loading.FindAll("[role=status]").Count);
    }

    [Theory]
    [InlineData(SkeletonShape.Card, ".piu-chart", 6)]
    [InlineData(SkeletonShape.Tile, ".piu-tile", 6)]
    [InlineData(SkeletonShape.ChartRow, ".piu-chartrow", 6)]
    [InlineData(SkeletonShape.BoardRow, ".piu-board > .row", 6)]
    [InlineData(SkeletonShape.Text, ".lines > .piu-skel", 3)]
    [InlineData(SkeletonShape.Number, ".piu-stat", 1)]
    [InlineData(SkeletonShape.Block, ".blocks > .piu-skel", 1)]
    public void EachShapeComesAsManyTimesAsItIsTold(SkeletonShape shape, string part, int unless)
    {
        Assert.Equal(unless, RenderComponent<Loading>(p => p.Add(l => l.Skeleton, shape)).FindAll(part).Count);
        Assert.Equal(4, RenderComponent<Loading>(p => p.Add(l => l.Skeleton, shape).Add(l => l.Count, 4)).FindAll(part).Count);
    }

    [Theory]
    [InlineData(Size.Small, "height:10rem")]
    [InlineData(Size.Medium, "height:15rem")]
    [InlineData(Size.Large, "height:20rem")]
    public void ABlockIsAsHighAsTheGraphThatComes(Size size, string height)
    {
        var block = RenderComponent<Loading>(p => p.Add(l => l.Skeleton, SkeletonShape.Block).Add(l => l.Size, size));

        Assert.Contains(height, block.Find(".piu-skel").GetAttribute("style"));
    }

    [Fact]
    public void WhatStandsInForALongWaitIsThereFromTheStart()
    {
        Assert.Equal("Working out your tier list", RenderComponent<Loading>(p => p.Add(l => l.Long, "<b>Working out your tier list</b>")).Find(".shapes + .long").TextContent);
    }
}
