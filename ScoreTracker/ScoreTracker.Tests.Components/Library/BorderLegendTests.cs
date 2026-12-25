using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class BorderLegendTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    public void ItNamesOnlyWhatIsInTheListInTheOrderThatWins()
    {
        var key = Key(ChartState.Passed, ChartState.None, ChartState.ToDo);

        Assert.Equal([("todo", "To Do"), ("passed", "Passed")], key.FindAll("li").Select(line => (line.QuerySelector(".piu-swatch")!.GetAttribute("data-state"), line.TextContent)));
    }

    [Theory]
    [InlineData(ChartState.Top50, "All of these are in your top 50")]
    [InlineData(ChartState.ToDo, "All of these are on your To Do list")]
    [InlineData(ChartState.Passed, "You’ve passed all of these")]
    [Trait("Verifies", "GAMELIB-004")]
    public void WhatEveryChartWouldHaveIsSaidInWords(ChartState state, string words)
    {
        var key = Key(state);

        Assert.Equal(words, key.Find("li").TextContent);
        Assert.Empty(key.FindAll(".piu-swatch"));
    }

    [Fact]
    public void UnderRowsItHasTheirShapesAndItCanSayWhatTheColorsMean()
    {
        var key = RenderComponent<BorderLegend>(p => p.Add(k => k.Shown, new HashSet<ChartState> { ChartState.None, ChartState.Top50 }).Add(k => k.AsMarks, true).Add(k => k.PeerColors, true).Add(k => k.Href, "/Account?tab=peers"));

        Assert.Equal("top", key.Find("li:first-child > .piu-mark").GetAttribute("data-is"));
        Assert.Equal(6, key.FindAll(".peers > .ramp > i").Count);
        Assert.Equal(("Change my colors", "/Account?tab=peers"), (key.Find("a").TextContent, key.Find("a").GetAttribute("href")));
    }

    private IRenderedComponent<BorderLegend> Key(params ChartState[] shown) => RenderComponent<BorderLegend>(p => p.Add(k => k.Shown, shown.ToHashSet()));
}
