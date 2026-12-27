using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ClimbTests : ComponentTestBase
{
    private static readonly BarMark[] Tiers = [new("20%", 20), new("40%", 40), new("60%", 60), new("80%", 80), new("100%", 100)];

    [Fact]
    [Trait("Verifies", "GAMELIB-025")]
    public void EachSessionIsAColumnFromWhereItBeganAndTheLastOneIsLitAndPassesTheLine()
    {
        var climb = Climb(SampleSessions.ToATitle, SampleSessions.TheTitle, SampleSessions.LevelNine, 17_725, label: "[D] ADVANCED LV.10, session by session since 2 October");

        var columns = climb.FindAll(".cols > i");
        Assert.Equal(20, columns.Count);
        Assert.Equal([columns[^1]], columns.Where(column => column.HasAttribute("data-now")));
        Assert.Equal("--a:0.0064;--b:0.016", columns[0].GetAttribute("style"));
        Assert.Equal("--a:0.9008;--b:1", columns[^1].GetAttribute("style"));
        var line = Assert.Single(climb.FindAll("b"));
        Assert.Equal(("--at:0.96", "LV.10, 17,700", true), (line.GetAttribute("style"), line.TextContent, line.HasAttribute("data-now")));
        var picture = climb.Find(".piu-climb");
        Assert.Equal(("img", "[D] ADVANCED LV.10, session by session since 2 October"), (picture.GetAttribute("role"), picture.GetAttribute("aria-label")));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-025")]
    [InlineData(20)]
    [InlineData(36)]
    public void TheFirstSessionIsOneBarOnItsWayToTheNextMarkWhereverThePictureEnds(double ends)
    {
        var climb = Climb([new(0, 11.4)], Tiers, 0, ends);

        Assert.Empty(climb.FindAll(".cols"));
        Assert.Contains("--b:0.57;", climb.Find(".piu-climb[data-one]").GetAttribute("style"));
        Assert.Equal("20%", Assert.Single(climb.FindAll("b")).TextContent);
        Assert.Single(climb.FindAll("i[data-now]"));
    }

    [Fact]
    public void AFirstSessionThatWentPastEveryMarkFillsItsBar()
    {
        Assert.Contains("--b:1;", Climb([new(0, 24)], [new("20%", 20)], 0, 25).Find("[data-one]").GetAttribute("style"));
    }

    [Theory]
    [InlineData(2, Size.Medium, true)]
    [InlineData(4, Size.Large, true)]
    [InlineData(5, Size.Medium, false)]
    [InlineData(4, Size.Small, false)]
    public void WithFewerThanFiveTheColumnsStayNarrow(int sessions, Size size, bool isShort)
    {
        Assert.Equal(isShort, Climb(Steps(sessions), size: size).Find(".piu-climb").HasAttribute("data-few"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-025")]
    [InlineData(70, 8, Size.Medium, "80%")]
    [InlineData(45, 8, Size.Medium, "60%")]
    [InlineData(70, 3, Size.Medium, "40%, 80%")]
    [InlineData(100, 8, Size.Medium, "100%")]
    [InlineData(70, 8, Size.Large, "20%, 40%, 60%, 80%, 100%")]
    public void EveryMarkHasItsLineAndTheNearestOnesHaveTheirWords(double reached, int sessions, Size size, string named)
    {
        var climb = Climb(Steps(sessions, reached), Tiers, size: size);

        Assert.Equal(Tiers.Length, climb.FindAll("b").Count);
        Assert.Equal(named, string.Join(", ", climb.FindAll("b > span").Select(words => words.TextContent)));
    }

    [Fact]
    public void WithMoreThanSixMarksOnlyThoseWithWordsKeepTheirLineAndASheetKeepsThemAll()
    {
        BarMark[] levels = [.. Enumerable.Range(1, 9).Select(level => new BarMark($"LV.{level}", level * 10))];

        Assert.Equal(["LV.8"], Climb(Steps(6, 75), levels).FindAll("b").Select(line => line.TextContent));
        Assert.Equal(9, Climb(Steps(6, 75), levels, size: Size.Large).FindAll("b").Count);
    }

    [Fact]
    public void AMarkIsLitOnlyByTheSessionThatPassedIt()
    {
        var climb = Climb([new(0, 10), new(10, 25), new(25, 30), new(30, 35), new(35, 60)], Tiers);

        Assert.Equal([false, true, true, false, false], climb.FindAll("b").Select(line => line.HasAttribute("data-now")));
    }

    [Fact]
    public void AStripUnderANumberHasNoMarksAndWhatIsNotCountedYetIsNotLit()
    {
        var climb = Climb(Steps(8), Tiers, size: Size.Small, unlit: true);

        Assert.Equal("small", climb.Find(".piu-climb").GetAttribute("data-size"));
        Assert.Equal(8, climb.FindAll("i").Count);
        Assert.Empty(climb.FindAll("b, [data-now]"));
    }

    [Fact]
    public void WithoutASessionThereIsNothing()
    {
        Assert.Empty(Climb([]).Markup.Trim());
    }

    private static ClimbStep[] Steps(int many, double reached = 70) => [.. Enumerable.Range(0, many).Select(at => new ClimbStep(reached * at / many, reached * (at + 1) / many))];

    private IRenderedComponent<Climb> Climb(IReadOnlyList<ClimbStep> steps, IReadOnlyList<BarMark>? marks = null, double low = 0, double high = 100, Size size = Size.Medium, bool unlit = false, string label = "Double 23") =>
        RenderComponent<Climb>(p => p.Add(c => c.Steps, steps).Add(c => c.Marks, marks ?? []).Add(c => c.Low, low).Add(c => c.High, high).Add(c => c.Size, size).Add(c => c.Unlit, unlit).Add(c => c.Label, label));
}
