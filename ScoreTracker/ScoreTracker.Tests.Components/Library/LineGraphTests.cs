using System.Globalization;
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

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void DaysStandAsFarApartAsTheyAre()
    {
        DateOnly[] days = [new(2026, 1, 1), new(2026, 1, 8), new(2026, 1, 15), new(2026, 10, 20)];
        var line = new GraphLine("Singles level", [21, 21.5, 21.5, 22]);
        var graph = Graph(new Axis { Days = days }, new Axis(21, 22), line);

        Assert.Equal(["--x:0%", "--x:2.397%", "--x:4.795%", "--x:100%"], graph.FindAll(".stop").Select(stop => stop.GetAttribute("style")));
        Assert.Equal("M0 100L2.397 50L4.795 50L100 0", graph.Find("path.line").GetAttribute("d"));
        Assert.Equal([("1 Jan", "--x:0%"), ("8 Jan", "--x:2.397%"), ("15 Jan", "--x:4.795%"), ("20 Oct", "--x:100%")], graph.FindAll(".x > span").Select(word => (word.TextContent, word.GetAttribute("style")!.Split(';')[0])));
        Assert.Equal(["first", null, null, "last"], graph.FindAll(".x > span").Select(word => word.GetAttribute("data-end")));

        var tiny = RenderComponent<LineGraph>(p => p.Add(g => g.Tiny, true).Add(g => g.Label, "Singles level").Add(g => g.Series, [line]).Add(g => g.XAxis, new Axis { Days = days }).Add(g => g.YAxis, new Axis()));
        Assert.Equal("M2 18L3.6 10L5.3 10L70 2", tiny.Find("path").GetAttribute("d"));
    }

    [Theory]
    [InlineData("2025-10-21", "21 Oct", "20 Oct")]
    [InlineData("2025-10-20", "20 Oct 2025", "20 Oct 2026")]
    [Trait("Verifies", "LIB-024")]
    public void DaysThatCoverAYearAreWrittenWithIt(string from, string first, string last)
    {
        var graph = Graph(new Axis { Days = [DateOnly.Parse(from, CultureInfo.InvariantCulture), new(2026, 10, 20)] }, new Axis(21, 22), new GraphLine("Singles level", [21, 22]));

        Assert.Equal([first, last], graph.FindAll(".x > span").Select(word => word.TextContent));
    }

    [Fact]
    public void TwoNumbersOfOneDayStandOverEachOther()
    {
        var graph = Graph(new Axis { Days = [new(2026, 1, 1), new(2026, 1, 5), new(2026, 1, 5), new(2026, 1, 9)] }, new Axis(0, 100), new GraphLine("Singles level", [0, 25, 75, 100]));
        var oneDay = Graph(new Axis { Days = [new(2026, 1, 5), new(2026, 1, 5)] }, new Axis(0, 100), new GraphLine("Singles level", [25, 75]));

        Assert.Equal("M0 100L50 75L50 25L100 0", graph.Find("path.line").GetAttribute("d"));
        Assert.Equal("M50 75L50 25", oneDay.Find("path.line").GetAttribute("d"));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void PointsThatDoNotFitTheirStepsAreAnErrorAndNotAGuess()
    {
        Axis weeks = new() { Days = [new(2026, 10, 7), new(2026, 10, 14), new(2026, 10, 21)] };
        void Refuses(string words, Axis along, params GraphLine[] lines) => Assert.Contains(words, Assert.Throws<InvalidOperationException>(() => Graph(along, new Axis(0, 100), lines)).Message);

        Refuses("“PUMBILITY” has 2 points for the 3 steps", weeks, new GraphLine("PUMBILITY", [50, 60]));
        Refuses("“Middle half” has 5 points for the 3 steps", weeks, new GraphLine("Middle half", [40, 60, 45, 65, 50], LineLook.Band));
        Refuses("“TWISTR” has 1 points for the 2 steps", new Axis(), new GraphLine("You", [50, 60]), new GraphLine("TWISTR", [50]));
        Refuses("aren’t in their order", new Axis { Days = [new(2026, 10, 14), new(2026, 10, 7)] }, new GraphLine("PUMBILITY", [50, 60]));

        Assert.Empty(Graph(weeks, new Axis(0, 100), new GraphLine("Nobody read it yet", [])).FindAll("path"));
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

    [Theory]
    [InlineData(27.4, 27, "100", false)]
    [InlineData(19.5, 19, "100", false)]
    [InlineData(22.5, 23, "150", true)]
    [InlineData(20, 24, "150", true)]
    [Trait("Verifies", "LIB-024")]
    public void WhatIsPastTheEndsOfItsLevelsIsLeftOutAndYourKeyWithIt(double yours, double level, string top, bool areThere)
    {
        var card = RenderComponent<GraphCard>(p => p.Add(c => c.Title, "Scores").Add(c => c.Keys, [new(Mark.You, "You")]).AddChildContent<LineGraph>(g => g.Add(x => x.Label, "Scores, by level").Add(x => x.Series, [new GraphLine("Middle", [10, 20, 30, 40, 50])])
            .Add(x => x.XAxis, Levels).Add(x => x.YAxis, new Axis(0, 100)).Add(x => x.You, new GraphPoint(yours, 140)).Add(x => x.Marker, new GraphMark(level, "The chart"))));

        Assert.All([".you", ".youtag", ".upright", ".keys > *"], each => Assert.Equal(areThere ? 1 : 0, card.FindAll(each).Count));
        Assert.Equal(top, card.FindAll(".y > span").Last().TextContent);
    }

    [Theory]
    [InlineData(0d, 100d, 10, 104, null, "0 50 100 150")]
    [InlineData(0d, 100d, 10, 90, 120d, "0 50 100 150")]
    [InlineData(900_000d, 1_000_000d, 874_312, 990_000, null, "850,000 900,000 950,000 1,000,000")]
    [InlineData(900_000d, null, 910_000, 990_000, null, "900,000 925,000 950,000 975,000 1,000,000")]
    [Trait("Verifies", "LIB-024")]
    public void AnEndThatANumberIsPastMovesToTheRoundNumberBehindIt(double? from, double? to, double low, double high, double? toGetPast, string marks)
    {
        var graph = RenderComponent<LineGraph>(p => p.Add(g => g.Label, "Scores").Add(g => g.Series, [new GraphLine("Average", [low, high])]).Add(g => g.XAxis, new Axis(20, 21)).Add(g => g.YAxis, new Axis(from, to)).Add(g => g.Threshold, toGetPast is { } at ? new GraphMark(at, "To get past") : null));

        Assert.Equal(marks, string.Join(' ', graph.FindAll(".y > span").Select(mark => mark.TextContent)));
        Assert.All(graph.FindAll(".y > span, .dot, .across"), each => Assert.InRange(Percent.Of(each, "--y"), 0, 100));
    }

    [Fact]
    [Trait("Verifies", "LIB-024")]
    public void TheNumbersYouPutBesideItAreOnItToo()
    {
        var graph = Graph(new Axis(20, 21), new Axis { Marks = [0, 50, 100] }, new GraphLine("Average", [20, 73]));

        Assert.Equal([("0", 100d), ("50", 50d), ("100", 0d)], graph.FindAll(".y > span").Select(mark => (mark.TextContent, Percent.Of(mark, "--y"))));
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
