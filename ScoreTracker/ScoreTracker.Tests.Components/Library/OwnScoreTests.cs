using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class OwnScoreTests : ComponentTestBase
{
    private static readonly PeerStanding NinthOf94 = new(95, 93, 8, [new(PeerGroup.Rivals, "Rivals", 4, 3, 1), new(PeerGroup.Community, "NorCal Pump", 12, 12, 0) { FromOfficialBoards = 9 }, new(PeerGroup.Country, "Chile", 5, 0, 0)]) { Broke = 1 };

    public OwnScoreTests()
    {
        this.RenderStatic();
    }

    [Theory]
    [InlineData(0, "prism")]
    [InlineData(4, "sapphire")]
    [InlineData(10, "gold")]
    [InlineData(35, "emerald")]
    [InlineData(52, "silver")]
    [InlineData(89, "common")]
    [Trait("Verifies", "GAMELIB-009")]
    public void ItsColorIsItsPlaceAmongYourPeers(int ahead, string color)
    {
        var score = Score(new PeerStanding(93, 93, ahead, []));

        Assert.Equal($"--score:var(--rarity-{color})", score.Find(".piu-score").GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-009")]
    public void APressSaysThePlaceInWordsAndTheBoxIsThereWithoutAConnection()
    {
        var score = Score(NinthOf94);
        var box = score.Find($"#{score.Find("button.piu-score").GetAttribute("popovertarget")}");

        Assert.Equal("Your peers on Odin D23", box.GetAttribute("aria-label"));
        Assert.Equal("#9 of 94 peers", box.QuerySelector(".where")!.TextContent);
        Assert.Equal("2,724 to", box.QuerySelector(".next > span")!.TextContent);
        Assert.Equal(["#2 of 4", "#1 of 13", "No passes yet"], box.QuerySelectorAll(".row > b").Select(place => place.TextContent));
        Assert.Equal(["Rivals1 hasn’t passed it", "NorCal Pump9 from the official boards", "Chile5 haven’t passed it"], box.QuerySelectorAll(".row > .what").Select(group => group.TextContent));
        Assert.Equal("2 more haven’t passed it, 1 of them broke", box.QuerySelector(".foot > span")!.TextContent);
    }

    [Fact]
    public async Task OnALivePageTheBoxIsDrawnAtThePress()
    {
        this.RenderInteractive();
        var score = Score(NinthOf94);
        Assert.Empty(score.FindAll("[popover]"));

        await score.Find("button.piu-score").ClickAsync(new MouseEventArgs());

        Assert.Equal(score.Find("button.piu-score").GetAttribute("popovertarget"), score.Find("[popover]").Id);
    }

    [Fact]
    public async Task ALineHandsOverItsGroup()
    {
        PeerBoard? opened = null;
        var score = RenderComponent<OwnScore>(p => p.Add(s => s.Chart, SampleCharts.Odin).Add(s => s.Score, new ScoreEntry(982_276, PhoenixPlate.TalentedGame)).Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Standing, NinthOf94)
            .Add(s => s.OnOpenBoard, EventCallback.Factory.Create<PeerBoard>(this, board => opened = board)));

        Assert.All(score.FindAll(".groups > .row"), row => Assert.True(row.HasAttribute("data-shut")));
        await score.FindAll(".groups > .row")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(NinthOf94.Boards[1], opened);
    }

    [Fact]
    public void WithoutPeersItIsPlainAndTheBoxSaysHowToPickThem()
    {
        var score = Score(null);

        Assert.Null(score.Find(".piu-score").GetAttribute("style"));
        Assert.Equal(("You have no peer groups selected.", "/Account?tab=peers"), (score.Find(".where").TextContent, score.Find(".pick > a").GetAttribute("href")));
    }

    [Fact]
    public void ABrokenScoreHasNoPlaceAndNoColor()
    {
        var score = RenderComponent<OwnScore>(p => p.Add(s => s.Chart, SampleCharts.Odin).Add(s => s.Score, new ScoreEntry(888_180, ScoreResult.Broken)).Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Standing, NinthOf94).Add(s => s.ShowPlace, true));

        Assert.Equal((null, null), (score.Find(".piu-score").GetAttribute("style"), score.Find(".piu-score").GetAttribute("data-glow")));
        Assert.Empty(score.FindAll(".place, .next"));
        Assert.Equal("93 of your peers have passed it", score.Find(".where").TextContent);
        Assert.Equal(["3 passed", "12 passed", "0 passed"], score.FindAll(".row > b").Select(group => group.TextContent));
    }

    [Fact]
    public void WhoIsFirstWithOthersWithAPerfectGameShares()
    {
        var score = RenderComponent<OwnScore>(p => p.Add(s => s.Chart, SampleCharts.Odin).Add(s => s.Score, new ScoreEntry(1_000_000, PhoenixPlate.PerfectGame)).Add(s => s.Mix, MixEnum.Phoenix2)
            .Add(s => s.Standing, new PeerStanding(88, 88, 0, []) { PerfectGames = 12 }).Add(s => s.ShowPlace, true));

        Assert.Equal("12 of 88 have it too", score.Find(".place").TextContent);
        Assert.EndsWith("12 of 88 peers have it too", score.Find(".where").TextContent);
        Assert.True(score.Find(".piu-score").HasAttribute("data-glow"));
    }

    [Fact]
    public void PlainKeepsTheColorAndHasNothingToPress()
    {
        var score = RenderComponent<OwnScore>(p => p.Add(s => s.Chart, SampleCharts.Odin).Add(s => s.Score, new ScoreEntry(982_276, PhoenixPlate.TalentedGame)).Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Standing, NinthOf94).Add(s => s.Plain, true));

        Assert.StartsWith("--score:", score.Find("span.piu-score").GetAttribute("style"));
        Assert.Empty(score.FindAll("button, [popover]"));
    }

    [Fact]
    public void ThePageHandsDownThePlayersOwnColorsAndASettingTriedOutWins()
    {
        var quiet = new ScoreColors(ScoreColorSystem.None, GlowRule.Off, 0);
        var theirs = RenderComponent<CascadingValue<ScoreColors>>(p => p.Add(v => v.Value, quiet).AddChildContent<OwnScore>(s => s.Add(x => x.Chart, SampleCharts.Odin).Add(x => x.Score, new ScoreEntry(982_276)).Add(x => x.Mix, MixEnum.Phoenix2).Add(x => x.Standing, NinthOf94)));
        var tried = RenderComponent<CascadingValue<ScoreColors>>(p => p.Add(v => v.Value, quiet)
            .AddChildContent<OwnScore>(s => s.Add(x => x.Chart, SampleCharts.Odin).Add(x => x.Score, new ScoreEntry(982_276)).Add(x => x.Mix, MixEnum.Phoenix2).Add(x => x.Standing, NinthOf94).Add(x => x.Colors, ScoreColors.Usual)));

        Assert.Null(theirs.Find(".piu-score").GetAttribute("style"));
        Assert.StartsWith("--score:", tried.Find(".piu-score").GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "LIB-010")]
    public void WhileItIsBeingCountedTheBoxShowsShapesAndNoPlace()
    {
        var score = Score(PeerStanding.OnItsWay);

        Assert.Equal("true", score.Find("[popover]").GetAttribute("aria-busy"));
        Assert.DoesNotMatch("peers have passed|no peer groups|None of your", score.Find("[popover]").TextContent);
    }

    private IRenderedComponent<OwnScore> Score(PeerStanding? standing) => RenderComponent<OwnScore>(p => p.Add(s => s.Chart, SampleCharts.Odin).Add(s => s.Score, new ScoreEntry(982_276, PhoenixPlate.TalentedGame)).Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Standing, standing));
}
