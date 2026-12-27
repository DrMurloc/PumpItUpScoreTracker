using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NightSkyTests : ComponentTestBase
{
    private const double Line = 32;

    private static readonly Regex Block = new(@"M(?<x>[\d.]+) (?<y>[\d.]+)h4v(?<high>-?[\d.]+)h-4z", RegexOptions.None, TimeSpan.FromSeconds(1));

    [Fact]
    [Trait("Verifies", "GAMELIB-024")]
    public void UpToEightEveryBlockIsAsHighAsInAnyOtherSession()
    {
        var (small, large) = (Blocks(Draw((ChartType.Single, 1, 0), (ChartType.Double, 5, 0))), Blocks(Draw((ChartType.Single, 8, 0), (ChartType.Double, 0, 0))));

        Assert.Equal((6, 8), (small.Count, large.Count));
        Assert.Equal(5, small.Count(block => block.X > 0));
        Assert.All(small.Concat(large), block => Assert.Equal(3, block.High, 2));
        Assert.Equal((Line - 20, 0), (small.Min(block => block.Top), large.Min(block => block.Top)));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-024")]
    [InlineData(12, 12)]
    [InlineData(83, 1)]
    public void ALargerNightLowersAllOfItsBlocksAndFillsItsCardAndNoMore(int fresh, int blocks)
    {
        var night = Blocks(Draw((ChartType.Single, fresh, 0), (ChartType.Double, 4, 0)));

        Assert.Equal(blocks, night.Count(block => block.X < 1));
        Assert.InRange(night.Min(block => block.Top), 0, .5);
        Assert.InRange(night.Where(block => block.X > 0).Min(block => block.Top), Line - Math.Max(2, 4 * Line / fresh) - .01, Line);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-024")]
    public void BetterScoresHangUnderTheLineAndNeverLeaveTheCard()
    {
        var night = Draw((ChartType.Single, 2, 3), (ChartType.Double, 0, 40));
        var under = Blocks(night, "[data-better]");

        Assert.All(under, block => Assert.InRange(block.Top, Line, Line + 13));
        Assert.InRange(under.Max(block => block.Top + block.High), Line + 10, 45);
        Assert.Equal("0 0 14 45", night.Find("svg").GetAttribute("viewBox"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-024")]
    public void EachTowerHasItsColumnInItsColorAlsoWithNothingInIt()
    {
        var night = Draw((ChartType.Single, 1, 0), (ChartType.Single, 0, 0), (ChartType.Double, 1, 0), (ChartType.CoOp, 1, 0));

        Assert.Equal([0, 15, 20], Blocks(night).Select(block => block.X));
        Assert.Equal(["--c:var(--type-singles)", "--c:var(--type-doubles)", "--c:var(--type-coop)"], night.FindAll("path:not(.ground)").Select(path => path.GetAttribute("style")));
        Assert.Equal("true", night.Find("svg").GetAttribute("aria-hidden"));
    }

    private IRenderedComponent<NightSky> Draw(params (ChartType Type, int New, int Better)[] columns) => RenderComponent<NightSky>(p => p.Add(s => s.Columns, columns.Select(column => new NightColumn(column.Type, column.New, column.Better)).ToArray()));

    private static List<(double X, double Top, double High)> Blocks(IRenderedComponent<NightSky> night, string which = ":not([data-better], .ground)") => night.FindAll($"path{which}").SelectMany(path => Block.Matches(path.GetAttribute("d")!))
        .Select(block => (Number(block, "x"), Number(block, "y") + Math.Min(0, Number(block, "high")), Math.Abs(Number(block, "high")))).ToList();

    private static double Number(Match block, string what) => double.Parse(block.Groups[what].Value, CultureInfo.InvariantCulture);
}
