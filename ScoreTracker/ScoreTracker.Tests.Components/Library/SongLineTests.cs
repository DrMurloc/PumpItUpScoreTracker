using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SongLineTests : ComponentTestBase
{
    private static readonly SongBar[] Four = [new(.25), new(.5) { How = Hardness.Hard }, new(1) { How = Hardness.Hardest }, new(0)];

    private static readonly HardestPart Spike = new(60, 90) { Skill = "Bracket Runs" };

    [Fact]
    [Trait("Verifies", "CHARTKIT-002")]
    public void EveryPieceIsABarAndEachRunThatEndedHasItsMark()
    {
        var line = Draw(p => p.Add(l => l.Runs, [new(30), new(75) { Yours = true }]));

        Assert.Equal([("25", "75", null), ("50", "50", "hard"), ("100", "0", "hardest"), ("0", "100", null)], line.FindAll("rect").Select(bar => (bar.GetAttribute("height"), bar.GetAttribute("y"), bar.GetAttribute("data-how"))));
        Assert.Equal(["left:25%", "left:62.5%*"], line.FindAll(".run").Select(run => run.GetAttribute("style") + (run.HasAttribute("data-mine") ? "*" : "")));
        Assert.Equal("left:50%;width:25%", line.Find(".most").GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-002")]
    public void WithoutAVideoItSaysTheSameAndNothingCanBePressedOrReachedByTab()
    {
        var with = Draw(p => p.Add(l => l.Video, "film").Add(l => l.OftenEndAt, 45));
        var without = Draw(p => p.Add(l => l.OftenEndAt, 45));

        Assert.Equal((2, "slider"), (with.FindAll("button").Count, with.Find("[tabindex='0']").GetAttribute("role")));
        Assert.Empty(without.FindAll("button, [tabindex], [role], [data-video]"));
        Assert.Equal(Words(with), Words(without));
        Assert.Equal(with.FindAll("rect").Count, without.FindAll("rect").Count);
    }

    [Fact]
    public async Task ANamedTimePlaysThreeSecondsBeforeItAndThePageHearsWhichOne()
    {
        var heard = new List<double>();
        var spots = Draw(p => p.Add(l => l.Video, "film").Add(l => l.StartsAt, 12.4).Add(l => l.OftenEndAt, 2).Add(l => l.OnSpot, EventCallback.Factory.Create<double>(this, heard.Add))).FindAll("button.spot");

        Assert.Equal([("film", "69.4"), ("film", "12.4")], spots.Select(spot => (spot.GetAttribute("data-video"), spot.GetAttribute("data-plays-from"))));

        await spots[0].ClickAsync(new MouseEventArgs());

        Assert.Equal([60d], heard);
    }

    [Theory]
    [InlineData(3, null, "Hardest 1:00 Bracket Runs|3 of 4 stage breaks here|2:00")]
    [InlineData(3, 45d, "Hardest 1:00 Bracket Runs|3 of 4 stage breaks here|2:00")]
    [InlineData(null, 45d, "Hardest 1:00 Bracket Runs|Runs often end 0:45|2:00")]
    [InlineData(null, null, "Hardest 1:00 Bracket Runs|3 runs ended early|2:00")]
    public void TheWordsSayTheStrongestThingAboutTheRuns(int? here, double? often, string words)
    {
        Assert.Equal(words, Words(Draw(p => p.Add(l => l.Runs, [new(10), new(62), new(70), new(80) { Yours = true }]).Add(l => l.EndHere, here).Add(l => l.OftenEndAt, often))));
    }

    [Fact]
    public void OneRunTheReadersOwnAndNoneAtAllReadDifferently()
    {
        Assert.Equal("Hardest 1:00 Bracket Runs|1 run ended early|2:00", Words(Draw(p => p.Add(l => l.Runs, [new(10)]))));
        Assert.Equal("Hardest 1:00 Bracket Runs|You 1:20|2:00", Words(Draw(p => p.Add(l => l.Runs, [new(80) { Yours = true }]).Add(l => l.YouEndedAt, 80))));
        Assert.Equal("2:00", Words(RenderComponent<SongLine>(p => p.Add(l => l.Bars, Four).Add(l => l.Length, 120))));
    }

    private static string Words(IRenderedFragment line) => string.Join('|', line.Find(".spots").Children.Select(part => string.Join(' ', part.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))));

    private IRenderedComponent<SongLine> Draw(Action<ComponentParameterCollectionBuilder<SongLine>> more) => RenderComponent<SongLine>(p =>
    {
        p.Add(l => l.Bars, Four).Add(l => l.Length, 120).Add(l => l.Hardest, Spike);
        more(p);
    });
}
