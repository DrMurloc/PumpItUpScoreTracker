using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartTileTests : ComponentTestBase
{
    private static readonly ChartItem FourNt = SampleScores.On("4NT S22", MixEnum.Phoenix2);

    [Fact]
    public void WhatHasNoRoomOnItIsInItsTipAndSaidAloud()
    {
        var tile = Tile(FourNt with { Note = "#3 in your top 50", Yours = [ChartState.ToDo, ChartState.Top50] }).Find("a.piu-tile");

        Assert.Equal("4NT · 977,427 · #3 in your top 50", tile.GetAttribute("data-tip"));
        Assert.Equal("4NT, Single 22, 977,427, To Do, #3 in your top 50, 360", tile.QuerySelector(".piu-hide")!.TextContent);
        Assert.Equal("4NT", tile.GetAttribute("data-name"));
    }

    [Fact]
    public void ItsGradeAndItsNumberAreAllItShows()
    {
        var tile = Tile(FourNt);

        Assert.Single(tile.FindAll(".grade > img"));
        Assert.Equal("360", tile.Find(".piu-value").TextContent.Trim());
        Assert.Empty(tile.FindAll(".piu-plate, .piu-score"));
        Assert.Empty(Tile(SampleScores.On("Big Daddy D23", MixEnum.Phoenix2)).FindAll(".grade, .piu-value"));
    }

    [Theory]
    [InlineData(PassColor.Grade)]
    [InlineData(PassColor.Plate)]
    public void OnAPictureToKeepAPassCanHaveTheColorOfItsGradeOrItsPlate(PassColor color)
    {
        var passed = FourNt with { Yours = [ChartState.Passed] };

        Assert.NotNull(RenderComponent<ChartTile>(p => p.Add(t => t.Item, passed).Add(t => t.PassColor, color)).Find(".piu-tile").GetAttribute("style"));
        Assert.Null(RenderComponent<ChartTile>(p => p.Add(t => t.Item, FourNt).Add(t => t.PassColor, color)).Find(".piu-tile").GetAttribute("style"));
        Assert.Null(Tile(passed).Find(".piu-tile").GetAttribute("style"));
    }

    private IRenderedComponent<ChartTile> Tile(ChartItem item) => RenderComponent<ChartTile>(p => p.Add(t => t.Item, item));
}
