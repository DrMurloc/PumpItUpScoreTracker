using AngleSharp.Html.Dom;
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

    [Fact]
    [Trait("Verifies", "WEEKPAGE-013")]
    public void WhereEverybodyIsInYourCommunitiesTheirSignStaysOnlyWhenThePageHasGroupsToPick()
    {
        var rows = SampleOpenBoard.Week.Where(entry => entry.Mark is PlayerMark.You or PlayerMark.Community or PlayerMark.Both).ToArray();

        Assert.Equal(["rival", "you", null], MarksOn(Holding(SampleOpenBoard.Chart, rows)));
        Assert.Equal(["both", "you", "community"], MarksOn(Holding(SampleOpenBoard.Chart, rows, groups: Groups("everyone"))));
    }

    [Theory]
    [InlineData("everyone", "12 players", 12, "--cols:3;--d2:1")]
    [InlineData("owls", "3 of 12 players", 3, "--cols:4;--d2:2")]
    public void OneGroupOfThoseInThePageShowsAndWhatTheOthersHaveIsHidden(string picked, string line, int rows, string tracks)
    {
        var board = Draw(SampleOpenBoard.Chart, p => p.Add(b => b.Groups, Groups(picked)).Add(b => b.Eyebrow, "12 players").Add(b => b.EyebrowIn, new Dictionary<string, string> { ["owls"] = "3 of 12 players" })
            .Add<Board<WeekEntry>>(b => b.ChildContent!, each => each.Add(b => b.Rows, InTheOwls()).Add(b => b.Columns, [new("Overall", entry => $"#{entry.Place}") { Drop = 2, Brief = "{0} overall", InAGroup = true }, .. Columns]).Add(b => b.Count, 12)));

        Assert.Equal(line, board.Find(".piu-eyebrow:not([hidden])").TextContent);
        Assert.Equal(rows, board.FindAll(".row:not([hidden])").Count);
        Assert.Equal(Enumerable.Range(1, rows).Select(place => $"{place}"), board.FindAll(".row:not([hidden]) > .place:not([hidden])").Select(place => place.TextContent));
        Assert.Equal(tracks, board.Find(".piu-board").GetAttribute("style"));
        Assert.Equal(picked == "owls" ? 3 : 0, board.FindAll(".row:not([hidden]) > .brief:not([hidden])").Count(under => under.TextContent.Contains("overall", StringComparison.Ordinal)));
    }

    [Fact]
    public void TheOthersWaitInTheOrderTheyCameInAndSayWhoHasThemOnceAllAreOut()
    {
        var board = Holding(SampleOpenBoard.Chart, InTheOwls(), p => p.Add(b => b.Top, 3), Groups("everyone"));

        Assert.Equal([("1", "everyone", null), ("2", "everyone", null), ("3", "everyone", null), ("5", "owls", "everyone owls"), ("6", null, null), ("7", "owls", "everyone owls")],
            board.FindAll(".piu-board > .row").Select(row => (row.QuerySelector(".place")!.TextContent, row.GetAttribute("data-whose"), row.GetAttribute("data-else"))));
        Assert.Equal(("Weekly Charts: 2 more", "everyone", ""), (board.Find(".piu-board > .gap").TextContent, board.Find(".piu-board > .gap").GetAttribute("data-whose"), board.Find(".piu-board > .gap").GetAttribute("data-else")));
        Assert.Equal("you", board.Find(".piu-board > .gap + .row").GetAttribute("data-mark"));
        var waiting = ((IHtmlTemplateElement)board.Find(".piu-boardbox > template")).Content.QuerySelectorAll(".row");
        Assert.Equal([("4", "3"), ("8", "6"), ("9", "6"), ("10", "6"), ("11", "6"), ("12", "6")], waiting.Select(row => (row.QuerySelector(".place")!.TextContent, row.GetAttribute("data-after")!)));
        Assert.All(waiting, row => Assert.Equal(("", "everyone", true), (row.GetAttribute("data-whose"), row.GetAttribute("data-else"), row.HasAttribute("hidden"))));
        Assert.Empty(Holding(SampleOpenBoard.Chart, InTheOwls(), groups: Groups("everyone")).FindAll("template, [data-else], [data-narrowed]"));
    }

    [Fact]
    public void AGroupWithOthersInFrontHasPicturesOfItsOwn()
    {
        var charts = SampleWeek.Keys.Take(3).Select(key => key.Chart).ToArray();
        var board = Draw(null, p => p.Add(b => b.Title, "Combined").Add(b => b.Groups, Groups("owls")).Add(b => b.Pictures, charts[..2]).Add(b => b.PicturesIn, new Dictionary<string, IReadOnlyList<Chart>> { ["owls"] = charts[2..] }));

        Assert.Equal([charts[2].Song.ImagePath.ToString()], board.FindAll(".art[data-many]:not([hidden]) img").Select(picture => picture.GetAttribute("src")));
        Assert.Equal(charts[2].Song.ImagePath.ToString(), board.Find("img.light:not([hidden])").GetAttribute("src"));
        Assert.Equal(2, board.FindAll(".art[data-many][hidden] img").Count);
    }

    private static WeekEntry[] InTheOwls() => SampleOpenBoard.Week.Select(entry => entry.Place is 5 or 6 or 7 ? entry with { In = [new PlaceIn("owls", entry.Place.Value - 4)] } : entry).ToArray();

    private static PlayerGroups Groups(string picked) => new([new PlayerGroup("everyone", "Everyone"), new PlayerGroup("owls", "Example Crew")], picked);

    private static IEnumerable<string?> MarksOn(IRenderedFragment board) => board.FindAll(".row").Select(row => row.GetAttribute("data-mark"));

    private IRenderedFragment Holding(Chart? chart, IEnumerable<WeekEntry>? rows = null, Action<ComponentParameterCollectionBuilder<Board<WeekEntry>>>? more = null, PlayerGroups? groups = null)
    {
        var shown = (rows ?? SampleOpenBoard.Week).ToArray();
        return Draw(chart, p => p.Add(b => b.Title, "Combined").Add(b => b.Groups, groups).Add<Board<WeekEntry>>(b => b.ChildContent!, board =>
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
