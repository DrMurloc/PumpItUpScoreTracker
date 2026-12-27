using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LineGraphTests : ComponentTestBase
{
    private static readonly Axis Levels = new(20, 24) { Name = "Level", Read = "Level {0}" };

    public LineGraphTests()
    {
        this.RenderStatic();
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void TheLineStopsBeforeThreeWeeksNobodyReadAndStartsAgainAfterThem()
    {
        var weeks = new Axis { Days = Enumerable.Range(0, 7).Select(week => new DateOnly(2026, 9, 2).AddDays(week * 7)).ToArray() };
        var graph = Graph(weeks, new Axis(0, 100), new GraphLine("PUMBILITY", [0, 50, null, double.NaN, null, 50, 100]));

        Assert.Equal(["M0 100L16.667 50", "M83.333 50L100 0"], graph.FindAll("path.line").Select(line => line.GetAttribute("d")));
        Assert.Equal((7, 4), (graph.FindAll("[data-stop]").Count, graph.FindAll(".dot").Count));
    }

    [Theory]
    [InlineData(LineLook.Line, "M0 100L50 50L100 0", null)]
    [InlineData(LineLook.Step, "M0 100H50V50H100V0", null)]
    [InlineData(LineLook.Dashed, "M0 100L50 50L100 0", "1")]
    public void ItsLooksAreDrawnOnTheServer(LineLook look, string way, string? dash)
    {
        var line = Graph(new Axis(20, 22), new Axis(0, 100), new GraphLine("Middle", [0, 50, 100], look, "chart-singles")).Find("path.line");

        Assert.Equal((way, dash, "--c:var(--chart-singles)"), (line.GetAttribute("d"), line.GetAttribute("data-dash"), line.GetAttribute("style")));
    }

    [Fact]
    public void AnAreaReachesDownToZeroAndABandFromItsLowerToItsUpper()
    {
        var graph = Graph(new Axis(20, 22), new Axis(0, 100), new GraphLine("Life", [0, 50, 100], LineLook.Area), new GraphLine("Middle half", [0, 20, 10, 40, 30, 100], LineLook.Band));

        Assert.Equal("M0 100L50 50L100 0L100 100L0 100Z", graph.Find("path.area").GetAttribute("d"));
        Assert.Equal("M0 80L50 60L100 0L100 70L50 90L0 100Z", graph.Find("path.band").GetAttribute("d"));
        Assert.Equal(["band", "area", "line"], graph.FindAll("svg > path").Select(shape => shape.ClassName));
    }

    [Fact]
    public void UpIsBetterWhereTheScaleIsTurnedOver()
    {
        var graph = Graph(new Axis(20, 21), new Axis(740, 820) { Write = Written.Place, Flip = true }, new GraphLine("Place", [820, 740]));

        Assert.Equal("M0 100L100 0", graph.Find("path.line").GetAttribute("d"));
        Assert.Equal([("#740", "--y:0%"), ("#760", "--y:25%"), ("#780", "--y:50%"), ("#800", "--y:75%"), ("#820", "--y:100%")], graph.FindAll(".y > span").Select(mark => (mark.TextContent, mark.GetAttribute("style"))));
    }

    [Theory]
    [InlineData(17340.12, 17737.55, "17,200 17,400 17,600 17,800")]
    [InlineData(21.66, 21.8, "21.65 21.70 21.75 21.80")]
    [InlineData(17737.55, 17737.55, "16,000 17,000 18,000 19,000")]
    [InlineData(-12, 9, "-20 -10 0 10")]
    [InlineData(5, 5, "4 5 6")]
    [InlineData(0, 0, "0 1")]
    public void WithoutAScaleOfItsOwnItTakesTheRoundNumbersAroundIt(double low, double high, string marks)
    {
        var graph = Graph(new Axis(20, 21), new Axis { Write = Written.Cents }, new GraphLine("PUMBILITY", [low, high]));

        Assert.Equal(marks, string.Join(' ', graph.FindAll(".y > span").Select(mark => mark.TextContent)));
    }

    [Fact]
    public void TheOnlyPointIsADotWithALineAcross()
    {
        var graph = Graph(new Axis { Days = [new(2026, 10, 21)] }, new Axis(0, 100), new GraphLine("PUMBILITY", [75]));

        Assert.Equal("--y:25%;--c:var(--mix-primary)", graph.Find(".flat").GetAttribute("style"));
        Assert.Equal(("--x:50%", true), (graph.Find(".stop").GetAttribute("style"), graph.Find(".dot").HasAttribute("data-alone")));
    }

    [Fact]
    public void WhatHasToBePassedStandsAcrossYourPointAndTheChartsOwnLevelStandInIt()
    {
        var graph = RenderComponent<LineGraph>(p => p.Add(g => g.Label, "Scores").Add(g => g.Series, [new GraphLine("Middle", [10, 20, 30, 40, 50])]).Add(g => g.XAxis, Levels).Add(g => g.YAxis, new Axis(0, 100))
            .Add(g => g.Threshold, new GraphMark(80, "To get past")).Add(g => g.You, new GraphPoint(22.5, 90)).Add(g => g.Marker, new GraphMark(23, "D23")));

        Assert.Equal(("--y:20%", "To get past: 80"), (graph.Find(".across").GetAttribute("style"), graph.Find(".across").TextContent));
        Assert.Equal(("--x:62.5%;--y:10%", "You"), (graph.Find(".you").GetAttribute("style"), graph.Find(".youtag").TextContent));
        Assert.Equal(("--x:75%", "D23"), (graph.Find(".upright").GetAttribute("style"), graph.Find(".upright").TextContent));
    }

    [Fact]
    public void AloneItIsAPictureWithANameAndInACardEachPointIsRead()
    {
        var alone = Graph(Levels, new Axis(0, 100), new GraphLine("Middle", [10, 20, 30, 40, 50]));
        var plot = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Scores").AddChildContent<LineGraph>(g => g.Add(x => x.Label, "Scores, by level").Add(x => x.Series, [new GraphLine("Middle", [10, 20, 30, 40, 50])]).Add(x => x.XAxis, Levels).Add(x => x.YAxis, new Axis(0, 100)))).Find(".plot");

        Assert.Equal(("img", "Scores"), (alone.Find(".plot").GetAttribute("role"), alone.Find(".plot").GetAttribute("aria-label")));
        Assert.Equal(("slider", "0", "1", "5", "5", "Level 24, 50"), (plot.GetAttribute("role"), plot.GetAttribute("tabindex"), plot.GetAttribute("aria-valuemin"), plot.GetAttribute("aria-valuemax"), plot.GetAttribute("aria-valuenow"), plot.GetAttribute("aria-valuetext")));
    }

    [Fact]
    public void WordsUnderItLeaveInHalvesAndBothEndsStay()
    {
        var words = Graph(new Axis { Days = Enumerable.Range(0, 13).Select(week => new DateOnly(2026, 7, 29).AddDays(week * 7)).ToArray() }, new Axis(0, 100), new GraphLine("PUMBILITY", new double?[13])).FindAll(".x > span");

        Assert.Equal(("29 Jul", "first", "21 Oct", "last"), (words[0].TextContent, words[0].GetAttribute("data-end"), words[^1].TextContent, words[^1].GetAttribute("data-end")));
        Assert.Equal([".0833", ".1667", ".0833", ".3333"], words.Skip(1).Take(4).Select(word => word.GetAttribute("style")!.Split("--gap:0")[1].Split(';')[0]));
    }

    [Fact]
    public void OnlyTheStepsThatAreMarkedHaveWordsUnderThem()
    {
        var graph = Graph(new Axis(0, 80) { Marks = [0, 20, 40, 60, 80] }, new Axis(0, 100), new GraphLine("Life", new double?[81]));

        Assert.Equal(["0", "20", "40", "60", "80"], graph.FindAll(".x > span").Select(word => word.TextContent));
    }

    [Fact]
    public void TinyIsOnlyTheLineAndEndsAtTheLastPointThereIs()
    {
        var tiny = RenderComponent<LineGraph>(p => p.Add(g => g.Tiny, true).Add(g => g.Label, "OTTERPOP, 4 of the last 8 weeks").Add(g => g.Series, [new GraphLine("PUMBILITY", [0, 100, null, null, 50, null, null, 100, null])]).Add(g => g.XAxis, new Axis()).Add(g => g.YAxis, new Axis()));

        Assert.Equal(("img", "OTTERPOP, 4 of the last 8 weeks"), (tiny.Find("svg").GetAttribute("role"), tiny.Find("svg").GetAttribute("aria-label")));
        Assert.Equal(["M2 18L10.5 2", "M36 10", "M61.5 2"], tiny.FindAll("path").Select(line => line.GetAttribute("d")));
        Assert.Equal(("61.5", "2"), (tiny.Find("circle").GetAttribute("cx"), tiny.Find("circle").GetAttribute("cy")));

        tiny.SetParametersAndRender(p => p.Add(g => g.Series, [new GraphLine("PUMBILITY", [null, null])]));
        Assert.Equal("", tiny.Markup.Trim());
    }

    private IRenderedComponent<LineGraph> Graph(Axis along, Axis up, params GraphLine[] lines) => RenderComponent<LineGraph>(p => p.Add(g => g.Label, "Scores").Add(g => g.Series, lines).Add(g => g.XAxis, along).Add(g => g.YAxis, up));
}
