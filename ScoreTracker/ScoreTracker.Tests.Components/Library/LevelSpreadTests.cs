using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LevelSpreadTests : ComponentTestBase
{
    private static readonly Folder S18 = new(ChartType.Single, 18);

    private static readonly Dictionary<Folder, int> Charts = new() { [S18] = 12, [new Folder(ChartType.Single, 20)] = 6, [new Folder(ChartType.Double, 22)] = 3 };

    [Fact]
    [Trait("Verifies", "MIXKIT-004")]
    public void ABarIsAsHighAsItsChartsAreManySinglesUpAndDoublesDown()
    {
        var spread = RenderComponent<LevelSpread>(p => p.Add(s => s.Charts, Charts).Add(s => s.FolderHref, folder => $"/Charts?Filter={folder}"));

        Assert.Equal([("s", "--h:1", "/Charts?Filter=S18", "Single 18: 12 charts"), ("s", "--h:0.5", "/Charts?Filter=S20", "Single 20: 6 charts"), ("d", "--h:0.25", "/Charts?Filter=D22", "Double 22: 3 charts")],
            spread.FindAll("a").Select(bar => (bar.ClassName!, bar.GetAttribute("style")!, bar.GetAttribute("href")!, bar.GetAttribute("aria-label")!)));
        Assert.Equal(28, spread.FindAll(".in > div").Count);
        Assert.Empty(spread.FindAll("[data-numbers], em"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-004")]
    public async Task APressHandsThePageItsFolder()
    {
        Folder? picked = null;
        var spread = RenderComponent<LevelSpread>(p => p.Add(s => s.Charts, Charts).Add(s => s.OnPick, EventCallback.Factory.Create<Folder>(this, folder => picked = folder)));

        await spread.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal(S18, picked);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-004")]
    public void ACoOpHasNoBarAndAPerformanceOrAHalfDoubleCountsWithItsSide()
    {
        var spread = RenderComponent<LevelSpread>(p => p.Add(s => s.Charts, new Dictionary<Folder, int>
        {
            [new Folder(ChartType.CoOp, 2)] = 40, [new Folder(ChartType.SinglePerformance, 5)] = 1, [new Folder(ChartType.HalfDouble, 29)] = 2, [new Folder(ChartType.Double, 29)] = 1
        }));

        Assert.Equal(["Single 5: 1 chart", "Double 29: 3 charts"], spread.FindAll("[role=img]").Select(bar => bar.GetAttribute("aria-label")));
        Assert.Equal(29, spread.FindAll(".in > div").Count);
        Assert.Empty(spread.FindAll("a, button"));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-004")]
    public void OverAListOfOneFolderEachBarHasItsNumberTheOpenOneIsMarkedAndTheyBeginAndEndWhereThereAreCharts()
    {
        var spread = RenderComponent<LevelSpread>(p => p.Add(s => s.Charts, Charts).Add(s => s.FolderHref, folder => $"#{folder}").Add(s => s.Open, S18));

        Assert.Equal([("#S18", "12", "true"), ("#S20", "6", null), ("#D22", "3", null)], spread.FindAll("a").Select(bar => (bar.GetAttribute("href"), bar.TextContent, bar.GetAttribute("aria-current"))));
        Assert.Equal(["18", "19", "20", "21", "22"], spread.FindAll(".in > div > [aria-hidden]").Select(level => level.TextContent));
    }
}
