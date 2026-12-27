using System.Text.Json;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SkylineTests : ComponentTestBase
{
    private static readonly FolderTower Double23 = Tower("Double 23", ChartType.Double, 23, [.. Enumerable.Repeat(0, 20), .. Enumerable.Repeat(1, 5), .. Enumerable.Repeat(2, 4), 3]);

    [Theory]
    [Trait("Verifies", "GAMELIB-022")]
    [InlineData(2, "Double 23: 29 passed, 4 new")]
    [InlineData(3, "Double 23: 30 passed, 1 new")]
    [InlineData(4, "Double 23: 30 passed")]
    public void ATowerSaysHowManyItHoldsAndHowManyAreNew(int at, string says)
    {
        Assert.Equal(says, Draw([new SkylineStreet("Doubles", [Double23])], at).Find(".tower > .piu-hide").TextContent);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-022")]
    public void TheBrowserGetsEverySessionAtOnceAndEveryLightThatShines()
    {
        var tower = Double23 with { Lights = [new TowerLight(4, 0), new TowerLight(1, 0) { Better = [2, 4] }, new TowerLight(1, 1)] };

        var drawn = Draw([new SkylineStreet("Doubles", [tower])], 4, p => p.Add(s => s.Live, true)).Find(".tower");

        Assert.Equal("[[1,2],[4,1]]", drawn.GetAttribute("data-lights"));
        Assert.Equal("[[2,0],[4,0]]", drawn.GetAttribute("data-better"));
        Assert.Equal("[0,1,0]", drawn.GetAttribute("data-turns"));
        Assert.Empty(drawn.QuerySelector(".plot")!.ChildNodes);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-022")]
    public void EachStreetIsNamedAndEachTowerHasItsBubbleOrItsWords()
    {
        var sky = Draw([new SkylineStreet("Singles", [Tower("Singles up to 12", ChartType.Single, null, [0]) with { Sign = "to 12" }, Tower("Single 13", ChartType.SinglePerformance, 13, [])]), new SkylineStreet("Doubles", [Double23, Tower("Doubles", ChartType.Double, null, [0]), Tower("Co-op", ChartType.CoOp, null, [0]) with { Sign = "Co-op" }])]);

        Assert.Equal(["Singles", "Doubles"], sky.FindAll(".street").Select(street => street.GetAttribute("aria-label")));
        Assert.Equal(["to 12", "D", "Co-op"], sky.FindAll(".sign > b").Select(sign => sign.TextContent));
        Assert.Equal([false, true, false], sky.FindAll(".sign > b").Select(sign => sign.HasAttribute("data-type")));
        Assert.Equal(2, sky.FindAll(".sign > img").Count);
        Assert.Equal(["singles", "singles", "doubles", "doubles", "coop"], sky.FindAll(".tower").Select(tower => tower.GetAttribute("style")!.Split("--type-")[1].Split(')')[0]));
        Assert.Equal([true, false, false, true, true], sky.FindAll(".tower").Select(tower => tower.HasAttribute("data-shared")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-022")]
    public void TheTowersAreOneStopForTheTabKey()
    {
        var sky = Draw([new SkylineStreet("Singles", [Tower("Single 13", ChartType.Single, 13, [])]), new SkylineStreet("Doubles", [Double23])]);

        Assert.Equal(["0", "-1"], sky.FindAll(".tower").Select(tower => tower.GetAttribute("tabindex")));
    }

    [Fact]
    public async Task APressTellsThePageWhichTower()
    {
        var heard = new List<FolderTower>();
        var sky = Draw([new SkylineStreet("Doubles", [Tower("Double 22", ChartType.Double, 22, []), Double23])], more: p => p.Add(s => s.OnPick, EventCallback.Factory.Create<FolderTower>(this, heard.Add)));

        await sky.FindAll(".tower")[1].ClickAsync(new());

        Assert.Equal([Double23], heard);
        Assert.Equal("dialog", sky.Find(".tower").GetAttribute("aria-haspopup"));
        Assert.False(sky.Find(".piu-skyline").HasAttribute("data-local"));
        Assert.True(Draw([]).Find(".piu-skyline").HasAttribute("data-local"));
    }

    [Fact]
    public void BeforeAnybodyHasASessionItIsAShapeInTheDark()
    {
        var sky = Draw([], more: p => p.Add(s => s.Load, Load.First).Add(s => s.Busy, true)).Find(".piu-skyline");

        Assert.Equal(("true", true), (sky.GetAttribute("aria-hidden"), sky.HasAttribute("data-busy")));
        Assert.Equal(28, sky.QuerySelectorAll(".tower").Length);
        Assert.Empty(sky.QuerySelectorAll("button"));
        Assert.All(sky.QuerySelectorAll(".tower"), tower => Assert.InRange(JsonSerializer.Deserialize<int[][]>(tower.GetAttribute("data-lights")!)!.Single()[1], 1, 27));
    }

    private static FolderTower Tower(string name, ChartType type, int? level, int[] sessions) => new(name, type, sessions.Select((session, at) => new TowerLight(session, at)).ToArray()) { Level = level };

    private IRenderedComponent<Skyline> Draw(SkylineStreet[] streets, int at = 0, Action<ComponentParameterCollectionBuilder<Skyline>>? more = null) => RenderComponent<Skyline>(p =>
    {
        p.Add(s => s.Streets, streets).Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Label, "Charts passed").Add(s => s.At, at);
        more?.Invoke(p);
    });
}
