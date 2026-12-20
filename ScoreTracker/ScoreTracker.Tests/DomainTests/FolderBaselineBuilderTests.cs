using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class FolderBaselineBuilderTests
{
    private static ChartBadgeProfile Chart(params (string Badge, decimal Coverage)[] coverage)
    {
        return new ChartBadgeProfile(Guid.NewGuid(),
            coverage.ToDictionary(c => c.Badge, c => c.Coverage, StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase), null, Array.Empty<string>());
    }

    private static IReadOnlyList<ChartFolderBaseline> Build(params ChartBadgeProfile[] charts)
    {
        return FolderBaselineBuilder.Build(MixEnum.Phoenix, ChartType.Double, 24, charts);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-004")]
    public void ABadgeMostOfTheFolderLacksCountsAsUniqueAndOneEverybodyHasDoesNot()
    {
        var charts = Enumerable.Range(0, 9).Select(_ => Chart(("mid6_doubles", 0.5m)))
            .Append(Chart(("split", 0.5m)))
            .ToArray();

        var baselines = Build(charts).ToDictionary(b => b.Badge);

        Assert.True(baselines["split"].IsUniqueInFolder);
        Assert.False(baselines["mid6_doubles"].IsUniqueInFolder);
        Assert.Equal(10, baselines["split"].AnalyzedCharts);
        Assert.Equal(1, baselines["split"].PresentCount);
    }

    [Fact]
    public void ChartsWithoutTheBadgeAreNotCoreEvenWhenTheFolderCutoffIsZero()
    {
        var carrier = Chart(("bracket", 0.5m));
        var charts = Enumerable.Range(0, 9).Select(_ => Chart(("run", 0.5m))).Append(carrier).ToArray();

        var bracket = Build(charts).Single(b => b.Badge == "bracket");

        Assert.Equal(0m, bracket.CoreCutoff);
        Assert.True(bracket.IsCore(0.5m));
        Assert.False(bracket.IsCore(0m));
        Assert.False(bracket.IsCore(0.10m));
    }

    [Fact]
    public void ACoverageMatchingTheFolderNormIsNotCore()
    {
        var charts = Enumerable.Range(0, 10).Select(_ => Chart(("run", 0.5m))).ToArray();

        var run = Build(charts).Single(b => b.Badge == "run");

        Assert.False(run.IsCore(0.5m));
        Assert.True(run.IsCore(0.6m));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-004")]
    public void TheHoldShareRowStoresTheFolderOuterDeciles()
    {
        var charts = Enumerable.Range(1, 10)
            .Select(i => Chart(("run", 0.5m)) with
            {
                Geometry = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
                    { [PiuCenterMetrics.HoldShare] = 0.1m * i }
            })
            .ToArray();

        var row = Build(charts).Single(b => b.Badge == PiuCenterMetrics.HoldShare);

        Assert.Equal(0.1m, row.CoreCutoff);
        Assert.Equal(0.9m, row.DrenchedCutoff);
        Assert.Equal(10, row.PresentCount);
    }

    [Fact]
    public void AnEmptyFolderProducesNoBaselines()
    {
        Assert.Empty(Build());
    }

    [Fact]
    [Trait("Verifies", "SKILLS-005")]
    public void WholeChartBadgesCarryNoPrevalenceBecauseTheyCarryNoCoverage()
    {
        var sustained = new ChartBadgeProfile(Guid.NewGuid(),
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["sustained"] = 1 }, null,
            Array.Empty<string>());
        var charts = Enumerable.Range(0, 9).Select(_ => Chart(("run", 0.5m))).Append(sustained).ToArray();

        var baseline = Build(charts).Single(b => b.Badge == "sustained");

        Assert.Equal(0, baseline.PresentCount);
        Assert.False(baseline.IsUniqueInFolder);
    }

    [Fact]
    public void EveryCutoffFitsTheColumnItIsStoredIn()
    {
        var pickOnly = new ChartBadgeProfile(Guid.NewGuid(),
            new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase),
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["sustained"] = 1 }, null,
            Array.Empty<string>());
        var charts = Enumerable.Range(0, 9).Select(_ => Chart(("run", 0.5m))).Append(pickOnly).ToArray();

        const decimal columnMaximum = 99_999.9999m;
        foreach (var baseline in Build(charts))
        {
            Assert.InRange(baseline.PresenceCutoff, 0m, columnMaximum);
            Assert.InRange(baseline.CoreCutoff, -columnMaximum, columnMaximum);
            Assert.InRange(baseline.DrenchedCutoff, -columnMaximum, columnMaximum);
        }

        Assert.False(Build(charts).Single(b => b.Badge == "sustained").IsPresent(0m));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-005")]
    public void ACommonTechniqueIsHarderToClaimThanARareOne()
    {
        var common = Enumerable.Range(0, 18)
            .Select(i => Chart(("bracket", 0.20m + i * 0.01m)))
            .Append(Chart(("bracket", 0.60m), ("split", 0.15m)))
            .Append(Chart(("bracket", 0.55m), ("split", 0.12m)))
            .ToArray();

        var baselines = Build(common).ToDictionary(b => b.Badge);

        Assert.True(baselines["bracket"].PresenceCutoff > 0.30m);
        Assert.False(baselines["bracket"].IsPresent(0.28m));
        Assert.True(baselines["split"].PresenceCutoff <= 0.12m);
        Assert.True(baselines["split"].IsPresent(0.12m));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-005")]
    public void ATechniqueWhoseFolderMaximumIsTinyIsStillClaimable()
    {
        var charts = Enumerable.Range(0, 19).Select(_ => Chart(("run", 0.5m)))
            .Append(Chart(("run", 0.5m), ("split", 0.167m)))
            .ToArray();

        var baseline = Build(charts).Single(b => b.Badge == "split");

        Assert.True(baseline.IsPresent(0.167m));
        Assert.True(baseline.IsUniqueInFolder);
    }
}
