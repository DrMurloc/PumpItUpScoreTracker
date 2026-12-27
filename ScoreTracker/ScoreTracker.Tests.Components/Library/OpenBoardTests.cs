using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class OpenBoardTests : ComponentTestBase
{
    private static readonly Column<WeekEntry>[] Columns =
    [
        new("When", entry => builder =>
        {
            if (entry.Player == SamplePlayers.Padawan) return;
            builder.OpenComponent<Time>(0);
            builder.AddComponentParameter(1, nameof(Time.At), entry.At);
            builder.AddComponentParameter(2, nameof(Time.As), TimeStyle.InWeek);
            builder.CloseComponent();
        }) { Drop = 2, Brief = "set {0}", Quiet = true },
        new("Score", entry => $"{entry.Score.Number:N0}")
    ];

    public OpenBoardTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public void AChartsPictureLightsItAndItsNameLeadsToTheChart()
    {
        var board = Draw(SampleOpenBoard.Chart, p => p.Add(b => b.Eyebrow, "12 players").Add(b => b.Story, "<b>TWISTR</b>").Add(b => b.Actions, "<i>Record</i>").Add(b => b.ChildContent, "<ol></ol>").Add(b => b.Foot, "<hr>"));

        var name = board.Find("h2 > a.name");
        Assert.Equal(($"/Chart/{SampleOpenBoard.Chart.Id}", "Digitalis, Single 21, about this chart"), (name.GetAttribute("href"), name.TextContent));
        Assert.Equal("Digitalis, Single 21", board.Find("article").GetAttribute("aria-label"));
        Assert.Equal([.. Enumerable.Repeat(SampleOpenBoard.Chart.Song.ImagePath.ToString(), 2)], board.FindAll("img.light, .stage > img.art").Select(picture => picture.GetAttribute("src")));
        Assert.Equal(["light", "stage", "story", "", "after"], board.Find("article").Children.Select(part => part.ClassName ?? ""));
        Assert.Equal(("12 players", "Record"), (board.Find(".piu-eyebrow").TextContent, board.Find(".stage > .acts").TextContent));
    }

    [Fact]
    public void WithoutAChartItHasATitleYourPlaceAndUpToEightPicturesSideBySide()
    {
        var charts = SampleWeek.Keys.Take(11).Select(key => key.Chart).ToArray();
        var board = Draw(null, p => p.Add(b => b.Title, "Combined").Add(b => b.Pictures, charts).Add(b => b.Lead, "#6<small>of 164</small>"));

        Assert.Equal(("Combined", "Combined", "#6of 164"), (board.Find("h2").TextContent, board.Find("article").GetAttribute("aria-label"), board.Find(".lead").TextContent));
        Assert.Empty(board.FindAll("a, .piu-bubble"));
        Assert.Equal(charts.Take(8).Select(chart => chart.Song.ImagePath.ToString()), board.FindAll(".art[data-many] img").Select(picture => picture.GetAttribute("src")));
        Assert.Equal(charts[0].Song.ImagePath.ToString(), board.Find("img.light").GetAttribute("src"));
    }

    [Theory]
    [InlineData("1950", null)]
    [InlineData("Star Command 12", null)]
    [InlineData("Star Command 123", "some")]
    [InlineData("PARADOXX - SHORT CUT - 1", "some")]
    [InlineData("PARADOXX - SHORT CUT - 12", "more")]
    public void ALongerNameSaysThatItIs(string title, string? isLong)
    {
        Assert.Equal(isLong, Draw(null, p => p.Add(b => b.Title, title)).Find("h2").GetAttribute("data-long"));
    }

    [Fact]
    public void ABoardInItHasNeitherHeadNorKeyAndAChartsFirstPlaceIsLarger()
    {
        var (inside, alone) = (Holding(SampleOpenBoard.Chart), RenderComponent<Board<WeekEntry>>(p => p.Add(b => b.Rows, SampleOpenBoard.Week).Add(b => b.Columns, Columns).Add(b => b.Count, 12)));

        Assert.Empty(inside.FindAll(".head, .piu-marks, .foot"));
        Assert.Equal("1", inside.Find(".row.first > .place").TextContent);
        Assert.Single(alone.FindAll(".head"));
        Assert.Single(alone.FindAll(".piu-marks"));
        Assert.Empty(alone.FindAll(".first"));
        Assert.Empty(Holding(null).FindAll(".first, .head, .piu-marks"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-007")]
    [InlineData(6, true)]
    [InlineData(5, false)]
    public void YourOwnRowIsHeldInItHoweverShortTheBoardIs(int rows, bool holds)
    {
        Assert.Equal(holds, Holding(SampleOpenBoard.Chart, SampleOpenBoard.Week.Take(rows)).Find(".piu-board").HasAttribute("data-holds"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public void WhatTheNextPlaceTakesIsUnderYourOwnNameOnTheBoardAndHeld()
    {
        var on = Holding(SampleOpenBoard.Chart, SampleOpenBoard.Week, p => p.Add(b => b.UnderYou, "<b>3,311</b> to #5"));
        Assert.Equal("<b>3,311</b> to #5", Assert.Single(on.FindAll(".under:not(.brief) > span")).InnerHtml);
        Assert.Equal("you", on.Find(".row:has(.under:not(.brief))").GetAttribute("data-mark"));

        var you = SampleOpenBoard.Week.Single(entry => entry.Mark == PlayerMark.You) with { Place = null };
        var off = Holding(SampleOpenBoard.Chart, SampleOpenBoard.Week.Take(1), p => p.Add(b => b.UnderYou, "You’re not on it yet").Add(b => b.Gap, "990,807 gets you on it").Add(b => b.You, you));
        Assert.Equal(("–", "You’re not on it yet"), (off.Find(".pinned > .place").TextContent, off.Find(".pinned .under:not(.brief)").TextContent.Trim()));
    }

    [Fact]
    public void WhereTheTimesHaveNoColumnTheyStandUnderTheNameAndAnEntryWithoutATimeHasNoLine()
    {
        var rows = Holding(SampleOpenBoard.Chart).FindAll(".row");
        var without = rows.Single(row => row.QuerySelector(".name")!.TextContent == SamplePlayers.Padawan.Name);

        Assert.Equal(rows.Count - 1, rows.Count(row => row.QuerySelector(".under.brief time[data-as=in-week]") != null));
        Assert.StartsWith("set ", rows[0].QuerySelector(".under.brief")!.TextContent);
        Assert.Null(without.QuerySelector(".under.brief"));
    }

    private IRenderedFragment Holding(Chart? chart, IEnumerable<WeekEntry>? rows = null, Action<ComponentParameterCollectionBuilder<Board<WeekEntry>>>? more = null)
    {
        var shown = (rows ?? SampleOpenBoard.Week).ToArray();
        return Draw(chart, p => p.Add(b => b.Title, "Combined").Add<Board<WeekEntry>>(b => b.ChildContent!, board =>
        {
            board.Add(b => b.Rows, shown).Add(b => b.Columns, Columns).Add(b => b.Count, shown.Length);
            more?.Invoke(board);
        }));
    }

    private IRenderedComponent<OpenBoard> Draw(Chart? chart, Action<ComponentParameterCollectionBuilder<OpenBoard>> more) => RenderComponent<OpenBoard>(p =>
    {
        p.Add(b => b.Chart, chart);
        more(p);
    });
}
