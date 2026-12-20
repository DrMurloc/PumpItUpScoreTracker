using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.ChartIntelligence.Domain;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ChartSimilarityCalculatorTests
{
    private const double Tolerance = 1e-6;

    private static ChartSimilarityFeatures Features(
        Guid id,
        string song,
        int level = 20,
        IReadOnlyDictionary<string, double>? badges = null,
        double? nps = null,
        double? sustain = null,
        double? burst = null,
        double? scoringLevel = null)
    {
        return new ChartSimilarityFeatures(id, Name.From(song), level,
            badges ?? new Dictionary<string, double>(), nps, sustain, burst, scoringLevel);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void BothSignalsRideTheEdgeAndTheScoreIsTheirWeightedGeometricMean()
    {
        var a = Features(Guid.NewGuid(), "Song A",
            badges: new Dictionary<string, double> { ["twist_90"] = 0.9, ["jack"] = 0.3 }, nps: 9);
        var b = Features(Guid.NewGuid(), "Song B",
            badges: new Dictionary<string, double> { ["twist_90"] = 0.9, ["jack"] = 0.3, ["bracket"] = 0.5 },
            nps: 11);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        var edgeAb = Assert.Single(edges[a.ChartId]);
        var edgeBa = Assert.Single(edges[b.ChartId]);
        Assert.Equal(b.ChartId, edgeAb.SimilarChartId);
        Assert.Equal(a.ChartId, edgeBa.SimilarChartId);
        Assert.Equal(0.6892212663, edgeAb.Score, Tolerance);
        Assert.Equal(edgeAb.Score, edgeBa.Score, Tolerance);
        Assert.Equal(0.8780487805, edgeAb.SkillScore, Tolerance);
        Assert.Equal(0.3333333333, edgeAb.IntensityScore, Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-001")]
    public void AChartWithoutStepAnalysisGetsNoEdges()
    {
        var a = Features(Guid.NewGuid(), "Song A",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 });
        var b = Features(Guid.NewGuid(), "Song B",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 });

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        Assert.Empty(edges[a.ChartId]);
        Assert.Empty(edges[b.ChartId]);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-001")]
    public void AChartWithoutBankedBadgesGetsNoEdges()
    {
        var a = Features(Guid.NewGuid(), "Song A", nps: 10);
        var b = Features(Guid.NewGuid(), "Song B", nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        Assert.Empty(edges[a.ChartId]);
        Assert.Empty(edges[b.ChartId]);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-001")]
    public void SameSongChartsAreNeverNeighbors()
    {
        var a = Features(Guid.NewGuid(), "Same Song",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var b = Features(Guid.NewGuid(), "Same Song", level: 22,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        Assert.Empty(edges[a.ChartId]);
        Assert.Empty(edges[b.ChartId]);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void LevelsMoreThanOneApartAreNeverNeighbors()
    {
        var a = Features(Guid.NewGuid(), "Song A", level: 20,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var b = Features(Guid.NewGuid(), "Song B", level: 22,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        Assert.Empty(edges[a.ChartId]);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void LevelDistanceInsideTheWindowCostsNothing()
    {
        var anchor = Features(Guid.NewGuid(), "Anchor", level: 20,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var sameLevel = Features(Guid.NewGuid(), "Song B", level: 20,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var oneUp = Features(Guid.NewGuid(), "Song C", level: 21,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { anchor, sameLevel, oneUp });

        var anchorEdges = edges[anchor.ChartId].ToDictionary(e => e.SimilarChartId, e => e.Score);
        Assert.Equal(1.0, anchorEdges[sameLevel.ChartId], Tolerance);
        Assert.Equal(1.0, anchorEdges[oneUp.ChartId], Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void TheFolderAloneIsNotEnoughReachLimiterWhenTheScoresDisagreeWithIt()
    {
        var a = Features(Guid.NewGuid(), "Song A", level: 21, scoringLevel: 20.0,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var b = Features(Guid.NewGuid(), "Song B", level: 21, scoringLevel: 22.4,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        Assert.Empty(edges[a.ChartId]);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void AChartWithNoScoringLevelIsGatedOnTheFolderAlone()
    {
        var scored = Features(Guid.NewGuid(), "Song A", level: 21, scoringLevel: 20.0,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var unscored = Features(Guid.NewGuid(), "Song B", level: 21,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { scored, unscored });

        Assert.Single(edges[scored.ChartId]);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void ScoringLevelInsideItsWindowCostsNothingEither()
    {
        var anchor = Features(Guid.NewGuid(), "Anchor", level: 21, scoringLevel: 21.0,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var close = Features(Guid.NewGuid(), "Song B", level: 21, scoringLevel: 21.0,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var edge = Features(Guid.NewGuid(), "Song C", level: 21, scoringLevel: 22.2,
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { anchor, close, edge });

        var anchorEdges = edges[anchor.ChartId].ToDictionary(e => e.SimilarChartId, e => e.Score);
        Assert.Equal(1.0, anchorEdges[close.ChartId], Tolerance);
        Assert.Equal(1.0, anchorEdges[edge.ChartId], Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void APoorPairIsStoredRatherThanDropped()
    {
        var a = Features(Guid.NewGuid(), "Song A",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var b = Features(Guid.NewGuid(), "Song B",
            badges: new Dictionary<string, double> { ["bracket"] = 0.6, ["run"] = 0.8 }, nps: 10);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        var edge = Assert.Single(edges[a.ChartId]);
        Assert.Equal(0.4647580015, edge.Score, Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-003")]
    public void OnlyTheTopTwentyNeighborsSurvive()
    {
        var anchor = Features(Guid.NewGuid(), "Anchor",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 10);
        var neighbors = Enumerable.Range(1, 21).Select(i => Features(Guid.NewGuid(), $"Song {i}",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 - i * 0.01 }, nps: 10)).ToArray();

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { anchor }.Concat(neighbors).ToArray());

        var anchorEdges = edges[anchor.ChartId];
        Assert.Equal(20, anchorEdges.Count);
        Assert.DoesNotContain(anchorEdges, e => e.SimilarChartId == neighbors[20].ChartId);
        Assert.Equal(anchorEdges.OrderByDescending(e => e.Score).Select(e => e.SimilarChartId),
            anchorEdges.Select(e => e.SimilarChartId));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void TheSharedBadgesAreTheOverlapBestFirstAndReadAsRawCoverage()
    {
        var a = Features(Guid.NewGuid(), "Song A", nps: 10,
            badges: new Dictionary<string, double>
                { ["bracket"] = 0.50, ["anchor_run"] = 0.90, ["drill"] = 0.40 });
        var b = Features(Guid.NewGuid(), "Song B", nps: 10,
            badges: new Dictionary<string, double>
                { ["bracket"] = 0.80, ["anchor_run"] = 0.25, ["jack"] = 0.60 });

        var edge = Assert.Single(ChartSimilarityCalculator.BuildEdges(new[] { a, b })[a.ChartId]);

        Assert.Equal(new[] { "bracket", "anchor_run" }, edge.SharedBadges.Select(s => s.Badge).ToArray());
        Assert.Equal(0.50, edge.SharedBadges[0].Coverage, Tolerance);
        Assert.Equal(0.25, edge.SharedBadges[1].Coverage, Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void OnlyTheTopFiveSharedBadgesRideTheEdge()
    {
        var badges = new Dictionary<string, double>
        {
            ["bracket"] = 0.9, ["anchor_run"] = 0.8, ["drill"] = 0.7, ["jack"] = 0.6,
            ["jump"] = 0.5, ["run"] = 0.4, ["twist_90"] = 0.3
        };
        var a = Features(Guid.NewGuid(), "Song A", badges: badges, nps: 10);
        var b = Features(Guid.NewGuid(), "Song B", badges: badges, nps: 10);

        var edge = Assert.Single(ChartSimilarityCalculator.BuildEdges(new[] { a, b })[a.ChartId]);

        Assert.Equal(new[] { "bracket", "anchor_run", "drill", "jack", "jump" },
            edge.SharedBadges.Select(s => s.Badge).ToArray());
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void AMatchingNpsAndSustainCannotRescueAMismatchedBurstProfile()
    {
        var badges = new Dictionary<string, double> { ["bracket"] = 1.0 };
        var cluster = Enumerable.Range(1, 8).Select(i => Features(Guid.NewGuid(), $"Song {i}", level: 21,
            badges: badges, nps: 10, sustain: 0.10, burst: 0.10)).ToArray();
        var outlier = Features(Guid.NewGuid(), "Horang-like", level: 21,
            badges: badges, nps: 10, sustain: 0.10, burst: 0.50);

        var edges = ChartSimilarityCalculator.BuildEdges(cluster.Append(outlier).ToArray());

        var anchor = edges[cluster[0].ChartId];
        var toOutlier = Assert.Single(anchor, e => e.SimilarChartId == outlier.ChartId);
        Assert.Equal(0.1584893192, toOutlier.IntensityScore, Tolerance);
        Assert.Equal(0.6309573445, toOutlier.Score, Tolerance);
        Assert.All(anchor.Where(e => e.SimilarChartId != outlier.ChartId),
            e => Assert.Equal(1.0, e.IntensityScore, Tolerance));
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void IntensityRenormalizesOverTheDimensionsThePairActuallyHas()
    {
        var a = Features(Guid.NewGuid(), "Song A",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 8);
        var b = Features(Guid.NewGuid(), "Song B",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 12);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        var edge = Assert.Single(edges[a.ChartId]);
        Assert.Equal(0.3333333333, edge.IntensityScore, Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void IntensityZScoresEachScalarWithinTheLevelCohort()
    {
        var a = Features(Guid.NewGuid(), "Song A",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 8);
        var b = Features(Guid.NewGuid(), "Song B",
            badges: new Dictionary<string, double> { ["bracket"] = 1.0 }, nps: 12);

        var edges = ChartSimilarityCalculator.BuildEdges(new[] { a, b });

        var edge = Assert.Single(edges[a.ChartId]);
        Assert.Equal(0.3333333333, edge.IntensityScore, Tolerance);
        Assert.Equal(0.7598356857, edge.Score, Tolerance);
    }

    private static double Skill(IReadOnlyDictionary<string, double> a, IReadOnlyDictionary<string, double> b)
    {
        return ChartSimilarityCalculator.SkillSimilarity(
            Features(Guid.NewGuid(), "Song A", badges: a),
            Features(Guid.NewGuid(), "Song B", badges: b))!.Score;
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void ATraceOfABadgeIsFarFromAChartBuiltOnIt()
    {
        Assert.Equal(0.0219178082,
            Skill(new Dictionary<string, double> { ["bracket"] = 0.10 },
                new Dictionary<string, double> { ["bracket"] = 0.95 }), Tolerance);
    }

    [Fact]
    [Trait("Verifies", "SIMILAR-002")]
    public void ABadgeOneChartNeverCarriesCostsItsWholeMagnitude()
    {
        Assert.Equal(0.6666666667,
            Skill(new Dictionary<string, double> { ["twist_90"] = 0.9 },
                new Dictionary<string, double> { ["twist_90"] = 0.9, ["bracket"] = 0.9 }), Tolerance);
    }

    [Fact]
    public void SharedBaselineCoverageBarelyArguesForAPair()
    {
        var tail = new Dictionary<string, double>
            { ["jump"] = 0.25, ["jack"] = 0.25, ["run"] = 0.25, ["drill"] = 0.25 };

        Assert.Equal(0.4385964912,
            Skill(new Dictionary<string, double>(tail) { ["bracket"] = 0.8 },
                new Dictionary<string, double>(tail)), Tolerance);
    }

    [Fact]
    public void AgreeingOnTheBaselineLosesToDifferingOnWhatDefinesEachChart()
    {
        Assert.Equal(0.1,
            Skill(new Dictionary<string, double> { ["jack"] = 0.3, ["bracket"] = 0.9 },
                new Dictionary<string, double> { ["jack"] = 0.3, ["twist_90"] = 0.9 }), Tolerance);
    }
}
