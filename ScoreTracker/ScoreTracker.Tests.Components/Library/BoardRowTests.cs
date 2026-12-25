using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class BoardRowTests : ComponentTestBase
{
    private static readonly Column<SampleEntry>[] Four =
    [
        new("Playstyle", entry => builder =>
        {
            builder.OpenComponent<PlaystyleTag>(0);
            builder.AddComponentParameter(1, nameof(PlaystyleTag.Playstyle), entry.Playstyle);
            builder.CloseComponent();
        }) { Drop = 1 },
        new("Singles", entry => entry.Singles.ToString("N2")) { Drop = 2, Quiet = true }, new("Doubles", entry => entry.Doubles.ToString("N2")) { Drop = 3, Quiet = true }, new("PUMBILITY", entry => entry.Pumbility.ToString("N2"))
    ];

    [Fact]
    public void ByItselfItStandsInABoardOfItsOwnWithItsLineUnderTheName()
    {
        var row = RenderComponent<BoardRow<SampleEntry>>(p => p.Add(r => r.Entry, SampleRanking.Nightjar with { Mark = PlayerMark.You }).Add(r => r.Columns, Four[3..]).Add(r => r.Under, "2.35 to #753"));

        Assert.Equal(("754", "2.35 to #753", "you"), (row.Find(".piu-boardbox > ol.piu-board > .row > .place").TextContent.Trim(), row.Find(".under").TextContent.Trim(), row.Find(".row").GetAttribute("data-mark")));
        Assert.Empty(row.FindAll(".open, .more"));
    }

    [Fact]
    public void AColumnSaysTheStepAtWhichItLeavesAndWhatLeftIsInTheOpenedRow()
    {
        var row = RenderComponent<BoardRow<SampleEntry>>(p => p.Add(r => r.Entry, SampleRanking.Of(SamplePlayers.Twistr)).Add(r => r.Columns, Four).Add(r => r.Open, true).Add(r => r.OnOpen, () => { }).Add(r => r.Under, "<b>more</b>"));

        Assert.Equal(["1", "m", "2", null], row.FindAll(".cell").Select(cell => cell.GetAttribute("data-drop")));
        Assert.Equal(["Playstyle", "Singles", "Doubles"], row.FindAll(".more dt").Select(name => name.TextContent));
        Assert.Equal(["1", "2", "3"], row.FindAll(".more dl > div").Select(fact => fact.GetAttribute("data-in")));
        Assert.Contains("Singles ", row.FindAll(".cell")[1].TextContent);
    }

    [Fact]
    public void WithTwoStepsTheSecondLeavesAtTheLast()
    {
        var row = RenderComponent<BoardRow<SampleNight>>(p => p.Add(r => r.Entry, SampleNight.Fall[0]).Add(r => r.Columns,
        [
            new("Charts", night => night.Charts) { Drop = 2, Brief = "{0} charts" }, new("Avg lvl", night => night.Level.ToString("N2")) { Drop = 2, Brief = "{0} lvl" }, new("Downtime", night => night.Downtime) { Drop = 1, Brief = "{0} rest" }, new("Points", night => night.Points)
        ]));

        Assert.Equal(["2", "2", "1", null], row.FindAll(".cell").Select(cell => cell.GetAttribute("data-drop")));
        Assert.Equal("35 charts · 22.91 lvl · 23:12 rest", row.Find(".under.brief").TextContent);
        Assert.Equal(["3", "3", "3", "3", "1"], row.FindAll(".under.brief > .brief").Select(part => part.GetAttribute("data-in")));
    }

    [Fact]
    public async Task ThePressIsThePagesAndTheNameKeepsItsOwnLink()
    {
        var presses = 0;
        var row = RenderComponent<BoardRow<SampleEntry>>(p => p.Add(r => r.Entry, SampleRanking.Of(SamplePlayers.Neonpad)).Add(r => r.Columns, Four[3..]).Add(r => r.OnOpen, EventCallback.Factory.Create(this, () => presses++)));

        await row.Find(".open").ClickAsync(new MouseEventArgs());

        Assert.Equal((1, "More about NEONPAD", "#"), (presses, row.Find(".open").GetAttribute("aria-label"), row.Find("a.piu-player").GetAttribute("href")));
        Assert.True(row.Find(".row").HasAttribute("data-press"));
    }

    [Theory]
    [InlineData(754, 809, "Up 55 places")]
    [InlineData(3, 2, "Down 1 place")]
    [InlineData(5, 5, "No change")]
    [InlineData(11, null, "New")]
    public void ItsMoveIsFromThePlaceBefore(int place, int? was, string says)
    {
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, [SampleRanking.Of(SamplePlayers.Mateo) with { Place = place, Was = was }, SampleRanking.Of(SamplePlayers.Haneul)]).Add(b => b.Columns, Four[3..]).Add(b => b.Count, 2));
        var change = board.Find(".change > .piu-delta");

        Assert.Equal(says, change.GetAttribute("aria-label") ?? change.TextContent);
    }

    [Fact]
    public void AWeeksScoreSaysWhereItIsFrom()
    {
        SampleEntry[] rows = [SampleEntry.With(SamplePlayers.Zeromiss, 1, 998_494) with { Proof = ScoreProof.Imported }, SampleEntry.With(SamplePlayers.Kaiju7, 2, 993_886) with { Proof = new ScoreProof("https://example.com/photo") }, SampleEntry.With(SamplePlayers.Mateo, 3, 968_687)];
        var board = RenderComponent<Board<SampleEntry>>(p => p.Add(b => b.Rows, rows).Add(b => b.Columns, [new Column<SampleEntry>("Score", entry => entry.Score)]).Add(b => b.Count, 3));

        Assert.Equal("Imported", board.FindAll(".proof")[0].QuerySelector("svg")!.GetAttribute("aria-label"));
        Assert.Equal(("https://example.com/photo", "The photo of KAIJU7, opens a new tab"), (board.Find(".proof > a").GetAttribute("href"), board.Find(".proof > a").GetAttribute("aria-label")));
        Assert.Equal("", board.FindAll(".proof")[2].TextContent);
        Assert.Equal(["Imported", "Photo proof"], board.FindAll(".piu-marks > span").Select(sign => sign.TextContent));
    }
}
