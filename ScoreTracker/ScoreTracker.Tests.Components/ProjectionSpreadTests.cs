using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ProjectionSpreadTests : ComponentTestBase
{
    private static readonly int[] Projections =
        { 913_500, 928_700, 935_200, 944_100, 951_600, 962_400, 971_200, 984_900 };

    [Fact]
    [Trait("Verifies", "PERSBRK-010")]
    public void TheBandsAreCutWhereTheTierListCutsThem()
    {
        var values = Projections.Select(p => (double)p).ToArray();
        var mean = values.Average();
        var sd = TierListProcessor.StdDev(values, false);
        var low = values.Min() - (values.Max() - values.Min()) * 0.06;
        var high = values.Max() + (values.Max() - values.Min()) * 0.06;
        var expected = (mean - sd / 2 - low) / (high - low) * 100.0;

        var cut = RenderWith(Projections.Select(p => (p, (PhoenixScore?)null)).ToArray());

        var edges = Regex.Matches(cut.Markup, @"spread-edge[^>]*left:([0-9.]+)%")
            .Select(m => double.Parse(m.Groups[1].Value))
            .ToArray();
        Assert.Contains(edges, e => Math.Abs(e - expected) < 0.01);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public void AnUnplayedChartKeepsItsPositionAndLosesOnlyItsFill()
    {
        var cut = RenderWith(new[]
        {
            (913_500, (PhoenixScore?)null), (951_600, (PhoenixScore?)962_400),
            (984_900, (PhoenixScore?)979_200)
        });

        Assert.Single(Regex.Matches(cut.Markup, @"spread-shape spread-unplayed"));
        Assert.Equal(2, Regex.Matches(cut.Markup, @"spread-mine").Count);
    }

    [Fact]
    public void EveryChartGetsARowAndAPositionInsideTheTrack()
    {
        var cut = RenderWith(Projections.Select(p => (p, (PhoenixScore?)null)).ToArray());

        Assert.Equal(Projections.Length, Regex.Matches(cut.Markup, @"class=""spread-row""").Count);
        foreach (Match m in Regex.Matches(cut.Markup, @"spread-marker[^>]*left:([0-9.]+)%"))
        {
            var pct = double.Parse(m.Groups[1].Value);
            Assert.InRange(pct, 0, 100);
        }
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-010")]
    public void AScoreBelowTheFolderIsPinnedToTheEdgeRatherThanStretchingTheAxis()
    {
        var withDisaster = RenderWith(new[]
        {
            (913_500, (PhoenixScore?)812_300), (951_600, (PhoenixScore?)948_000),
            (984_900, (PhoenixScore?)979_200)
        });
        var withoutIt = RenderWith(new[]
        {
            (913_500, (PhoenixScore?)910_000), (951_600, (PhoenixScore?)948_000),
            (984_900, (PhoenixScore?)979_200)
        });

        Assert.Single(Regex.Matches(withDisaster.Markup, @"spread-off-left"));
        Assert.Empty(Regex.Matches(withoutIt.Markup, @"spread-off"));
        Assert.Equal(EdgesOf(withoutIt.Markup), EdgesOf(withDisaster.Markup));
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public async Task TheNumbersLiveOnTheMarkersRatherThanInAColumn()
    {
        var cut = RenderWithPopovers(new[]
        {
            (913_500, (PhoenixScore?)902_100), (951_600, (PhoenixScore?)948_000),
            (984_900, (PhoenixScore?)979_200)
        });

        Assert.DoesNotContain("spread-value", cut.Markup);
        Assert.DoesNotContain("spread-readout", cut.Markup);

        var markers = cut.FindAll(".spread-marker");
        Assert.Equal(6, markers.Count);

        await markers[0].TriggerEventAsync("onpointerenter", new PointerEventArgs());

        Assert.Contains("spread-readout", cut.Markup);
        Assert.Contains("913,500", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public async Task ATapHoldsAReadoutOpenUntilSomethingElseIsTapped()
    {
        var cut = RenderWithPopovers(new[]
        {
            (913_500, (PhoenixScore?)902_100), (984_900, (PhoenixScore?)979_200)
        });

        await Fire(cut, 0, "onpointerenter");
        await Fire(cut, 0, "onpointerup");
        await Fire(cut, 0, "onpointerleave");

        Assert.Contains("913,500", cut.Markup);

        await Fire(cut, 2, "onpointerup");
        Assert.DoesNotContain("913,500", cut.Markup);
        Assert.Contains("984,900", cut.Markup);

        await cut.FindAll(".spread-clickaway")[0].ClickAsync(new MouseEventArgs());
        Assert.DoesNotContain("spread-readout", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public async Task AReadoutNamesItsSongAndDoesNotStealThePagesScrollbar()
    {
        var cut = RenderWithPopovers(new[] { (913_500, (PhoenixScore?)902_100) });

        await Fire(cut, 0, "onpointerup");

        Assert.Contains("spread-pop-title", cut.Markup);
        Assert.Contains("Chart 0", cut.FindAll(".spread-pop-title")[0].TextContent);

        var locks = JSInterop.Invocations
            .Where(i => i.Identifier.Contains("lockScroll", StringComparison.OrdinalIgnoreCase))
            .Select(i => $"{i.Identifier}({string.Join(", ", i.Arguments)})")
            .ToArray();
        Assert.True(locks.Length == 0, "something locked the body scroll: " + string.Join(" | ", locks));
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public async Task HoveringAwayClosesAReadoutThatWasNeverPinned()
    {
        var cut = RenderWithPopovers(new[] { (913_500, (PhoenixScore?)902_100) });

        await Fire(cut, 0, "onpointerenter");
        Assert.Contains("spread-readout", cut.Markup);

        await Fire(cut, 0, "onpointerleave");
        Assert.DoesNotContain("spread-readout", cut.Markup);
        Assert.Empty(cut.FindAll(".spread-clickaway"));
    }

    private static Task Fire(IRenderedFragment cut, int marker, string eventName)
    {
        return cut.FindAll(".spread-marker")[marker].TriggerEventAsync(eventName, new PointerEventArgs());
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-010")]
    public void OneLowOutlierCannotHandTheOuterBandHalfTheTrack()
    {
        var tightWithAnOutlier = new[]
        {
            812_000, 905_000, 912_000, 918_000, 921_000, 924_000,
            927_000, 930_000, 933_000, 936_000, 941_000, 947_000
        };

        var cut = RenderWith(tightWithAnOutlier.Select(p => (p, (PhoenixScore?)null)).ToArray());

        var widths = Regex.Matches(cut.Markup, @"spread-region""[^>]*width:([0-9.]+)%")
            .Select(m => double.Parse(m.Groups[1].Value))
            .ToArray();
        Assert.NotEmpty(widths);
        Assert.All(widths, w => Assert.True(w <= 33.4,
            $"a band took {w:N1}% of the track — the axis is being stretched by an outlier again"));

        Assert.Single(Regex.Matches(cut.Markup, "spread-off-left"));
    }

    [Fact]
    public void TheMarkerIsOurOwnElementRatherThanAFrameworkRoot()
    {
        var cut = RenderWithPopovers(new[] { (913_500, (PhoenixScore?)902_100) });

        var markers = cut.FindAll(".spread-marker");
        Assert.NotEmpty(markers);
        foreach (var marker in markers)
        {
            Assert.DoesNotContain("mud-", marker.ClassName ?? "");
        }
    }

    [Fact]
    public void CssNumbersUseADotWhateverTheReadersCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            var cut = RenderWith(Projections.Select(p => (p, (PhoenixScore?)null)).ToArray());

            Assert.DoesNotContain(",", Regex.Matches(cut.Markup, @"style=""[^""]*""")
                .Select(m => m.Value)
                .Where(v => v.Contains("left:") || v.Contains("width:"))
                .DefaultIfEmpty("")
                .Aggregate((a, b) => a + b));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-010")]
    public void AFolderWhosePeersAllScoredTheSameGetsOneBandRatherThanNone()
    {
        var cut = RenderWith(new[]
        {
            (950_000, (PhoenixScore?)null), (950_000, (PhoenixScore?)null), (950_000, (PhoenixScore?)null)
        });

        Assert.Single(Regex.Matches(cut.Markup, @"class=""spread-region"""));
        foreach (Match m in Regex.Matches(cut.Markup, @"spread-marker[^>]*left:([0-9.]+)%"))
            Assert.Equal(50, double.Parse(m.Groups[1].Value), 1);
    }

    [Fact]
    public async Task TheSpreadRisesAboveTheClickAwayLayerWhilePinned()
    {
        var cut = RenderWithPopovers(new[]
        {
            (913_500, (PhoenixScore?)902_100), (984_900, (PhoenixScore?)979_200)
        });
        Assert.DoesNotContain("spread-pinned", cut.Markup);

        await Fire(cut, 0, "onpointerup");

        Assert.Contains("spread-pinned", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public void TheFirstMarkerToReachAGradeCarriesItsBadge()
    {
        var cut = RenderWith(new[]
        {
            (913_500, (PhoenixScore?)null),
            (918_000, (PhoenixScore?)null),
            (928_700, (PhoenixScore?)null),
            (935_200, (PhoenixScore?)null),
            (951_600, (PhoenixScore?)null),
            (984_900, (PhoenixScore?)null)
        });

        Assert.Equal(4, cut.FindAll(".spread-rail").Count);
        Assert.Empty(cut.FindAll(".spread-mine .spread-rail"));
    }

    [Fact]
    [Trait("Verifies", "PERSBRK-011")]
    public void TheRailFollowsWhicheverFieldTheListIsSortedBy()
    {
        var rows = new[]
        {
            (913_500, (PhoenixScore?)902_100), (951_600, (PhoenixScore?)955_000),
            (984_900, (PhoenixScore?)null)
        };

        var byProjection = RenderWith(rows);
        Assert.Empty(byProjection.FindAll(".spread-mine .spread-rail"));
        Assert.NotEmpty(byProjection.FindAll(".spread-rail"));

        this.RenderInteractive();
        var byScores = RenderComponent<ProjectionSpread>(p => p
            .Add(x => x.Rows, Build(rows))
            .Add(x => x.Mix, MixEnum.Phoenix)
            .Add(x => x.RailBy, ProjectionSpread.SpreadRail.Mine));

        Assert.Equal(byScores.FindAll(".spread-rail").Count,
            byScores.FindAll(".spread-mine .spread-rail").Count);
        Assert.Equal(2, byScores.FindAll(".spread-rail").Count);
    }

    [Fact]
    public void NothingRendersWithoutRows()
    {
        var cut = RenderComponent<ProjectionSpread>(p => p
            .Add(x => x.Rows, Array.Empty<ProjectionSpread.SpreadRow>()));

        Assert.DoesNotContain("spread-row", cut.Markup);
    }

    private static double[] EdgesOf(string markup)
    {
        return Regex.Matches(markup, @"spread-edge[^>]*left:([0-9.]+)%")
            .Select(m => double.Parse(m.Groups[1].Value))
            .ToArray();
    }

    private IRenderedComponent<ProjectionSpread> RenderWith((int Projected, PhoenixScore? Mine)[] rows)
    {
        this.RenderInteractive();
        return RenderComponent<ProjectionSpread>(p => p
            .Add(x => x.Rows, Build(rows))
            .Add(x => x.Mix, MixEnum.Phoenix));
    }

    private IRenderedFragment RenderWithPopovers((int Projected, PhoenixScore? Mine)[] rows)
    {
        this.RenderInteractive();
        var built = Build(rows);
        return Render(builder =>
        {
            builder.OpenComponent<MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ProjectionSpread>(1);
            builder.AddAttribute(2, nameof(ProjectionSpread.Rows), built);
            builder.AddAttribute(3, nameof(ProjectionSpread.Mix), MixEnum.Phoenix);
            builder.CloseComponent();
        });
    }

    private static ProjectionSpread.SpreadRow[] Build((int Projected, PhoenixScore? Mine)[] rows)
    {
        return rows
            .Select((r, i) => new ProjectionSpread.SpreadRow(ChartNamed($"Chart {i}"), r.Projected, r.Mine))
            .ToArray();
    }

    private static Chart ChartNamed(string name)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix,
            new Song(name, SongType.Arcade, new Uri("https://piu.test/art.png"),
                TimeSpan.FromSeconds(125), "BanYa", Bpm.From(160, 160)),
            ScoreTracker.SharedKernel.Enums.ChartType.Double, 18, MixEnum.Phoenix, "SUNNY", 700);
    }
}
