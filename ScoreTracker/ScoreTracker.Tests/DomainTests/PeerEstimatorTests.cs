using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Services;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PeerEstimatorTests
{
    private static PeerScore Peer(int score, double growth = 0) => new(score, 20.0, 20.0 - growth);

    [Fact]
    [Trait("Verifies", "PERSTL-009")]
    public void NoPeersMeansNoOpinion()
    {
        Assert.Null(PeerEstimator.Estimate(Array.Empty<PeerScore>()));
    }

    [Fact]
    [Trait("Verifies", "PERSTL-012")]
    public void ASinglePeerIsTheEstimateAtEveryQuantile()
    {
        var one = new[] { Peer(950_000) };
        Assert.Equal(950_000, PeerEstimator.Estimate(one, quantile: 0.0));
        Assert.Equal(950_000, PeerEstimator.Estimate(one, quantile: 0.65));
        Assert.Equal(950_000, PeerEstimator.Estimate(one, quantile: 1.0));
    }

    [Fact]
    public void AQuantileSitsAboveTheMeanOnALeftSkewedGroup()
    {
        var peers = new[]
        {
            Peer(600_000), Peer(720_000), Peer(910_000), Peer(945_000), Peer(960_000),
            Peer(965_000), Peer(970_000), Peer(975_000), Peer(980_000), Peer(985_000)
        };
        var mean = peers.Average(p => p.Score);
        var median = PeerEstimator.Estimate(peers, quantile: PeerEstimator.Median)!.Value;
        var byDefault = PeerEstimator.Estimate(peers)!.Value;

        Assert.True(median >= 960_000, $"expected the median inside the cluster, got {median:N0}");
        Assert.True(byDefault > mean,
            $"expected the default read ({byDefault:N0}) above the mean ({mean:N0}) on a left-skewed group");
    }

    [Fact]
    [Trait("Verifies", "PERSTL-012")]
    public void TheDefaultReadIsTheMedian()
    {
        Assert.Equal(PeerEstimator.Median, PeerEstimator.DefaultQuantile);
        var peers = new[] { Peer(940_000), Peer(962_000), Peer(975_000), Peer(985_000), Peer(990_000) };

        Assert.Equal(975_000, PeerEstimator.Estimate(peers, growthDecayLevels: 0));
        Assert.Equal(956_500, PeerEstimator.Estimate(peers, growthDecayLevels: 0, quantile: PeerEstimator.LowerQuartile));
        Assert.Equal(PeerEstimator.Estimate(peers, quantile: PeerEstimator.DefaultQuantile),
            PeerEstimator.Estimate(peers));
    }

    [Fact]
    [Trait("Verifies", "PERSTL-012")]
    public void ALadderReadsEveryRungOverTheSameVoicesAndInterpolatesBetweenThem()
    {
        var peers = new[] { Peer(940_000), Peer(962_000), Peer(975_000), Peer(985_000), Peer(990_000) };
        var rungs = new[] { 0.25, 0.5, 0.75 };

        var ladder = PeerEstimator.Ladder(peers, rungs, 0)!;

        Assert.Equal(5, ladder.PeerCount);
        Assert.Equal(956_500, (int)ladder.At(0.25));
        Assert.Equal(975_000, (int)ladder.At(0.5));
        Assert.Equal(986_250, (int)ladder.At(0.75));
        foreach (var q in rungs)
            Assert.Equal(PeerEstimator.Estimate(peers, 0, q), (int)ladder.At(q));
        Assert.Equal(965_750, (int)ladder.At(0.375));
        Assert.Equal(956_500, (int)ladder.At(0.05));
        Assert.Equal(986_250, (int)ladder.At(0.95));
    }

    [Fact]
    public void ALadderHoldsNoOpinionUnderTheFloorExactlyAsTheEstimateDoes()
    {
        var four = Enumerable.Range(0, 4).Select(i => Peer(970_000 + i * 1_000)).ToArray();

        Assert.Null(PeerEstimator.Ladder(four, new[] { 0.5 }, 0, PeerEstimator.Phoenix2MinimumPeers));
        Assert.Null(PeerEstimator.Ladder(Array.Empty<PeerScore>(), new[] { 0.5 }));
        Assert.NotNull(PeerEstimator.Ladder(four, new[] { 0.5 }, 0));
    }

    [Fact]
    public void RaisingTheQuantileRaisesTheEstimateMonotonically()
    {
        var peers = Enumerable.Range(0, 20).Select(i => Peer(900_000 + i * 5_000)).ToArray();
        var previous = int.MinValue;
        foreach (var q in new[] { 0.1, 0.3, 0.5, 0.65, 0.8, 0.95 })
        {
            var estimate = PeerEstimator.Estimate(peers, quantile: q)!.Value;
            Assert.True(estimate >= previous, $"q={q} produced {estimate:N0} below the previous {previous:N0}");
            previous = estimate;
        }
    }

    [Fact]
    [Trait("Verifies", "PERSTL-010")]
    public void APlayerWhoNeverLevelledCountsAtFullVoice()
    {
        Assert.Equal(1.0, PeerEstimator.GrowthWeight(0), 6);
    }

    [Fact]
    [Trait("Verifies", "PERSTL-010")]
    public void GrowthWeightFallsAsTheOwnerOutgrowsTheScore()
    {
        var flat = PeerEstimator.GrowthWeight(0);
        var oneLevel = PeerEstimator.GrowthWeight(1);
        var twoLevels = PeerEstimator.GrowthWeight(2);

        Assert.True(oneLevel < flat);
        Assert.True(twoLevels < oneLevel);
        Assert.Equal(Math.Exp(-1), oneLevel, 6);
    }

    [Fact]
    [Trait("Verifies", "PERSTL-010")]
    public void ALevelDropDoesNotDiscountAScore()
    {
        Assert.Equal(1.0, PeerEstimator.GrowthWeight(-3), 6);
        Assert.Equal(PeerEstimator.Estimate(new[] { new PeerScore(950_000, 18.0, 22.0) }),
            PeerEstimator.Estimate(new[] { new PeerScore(950_000, 22.0, 22.0) }));
    }

    [Fact]
    [Trait("Verifies", "PERSTL-010")]
    public void GrownPeersPullTheEstimateTowardTheCurrentOnes()
    {
        var stale = Enumerable.Range(0, 6).Select(i => new PeerScore(900_000 + i * 1_000, 22.0, 19.0));
        var current = Enumerable.Range(0, 6).Select(i => new PeerScore(970_000 + i * 1_000, 22.0, 22.0));
        var peers = stale.Concat(current).ToArray();

        var weighted = PeerEstimator.Estimate(peers)!.Value;
        var unweighted = PeerEstimator.Estimate(peers, growthDecayLevels: 0)!.Value;

        Assert.True(weighted > unweighted,
            $"growth weighting should favour current scores: {weighted:N0} vs {unweighted:N0}");
    }

    [Fact]
    public void AStableGroupIsUnaffectedByGrowthWeighting()
    {
        var peers = Enumerable.Range(0, 12).Select(i => Peer(930_000 + i * 4_000)).ToArray();

        Assert.Equal(PeerEstimator.Estimate(peers, growthDecayLevels: 0),
            PeerEstimator.Estimate(peers));
    }

    [Fact]
    public void TheWeightingCountsVoicesNotHeads()
    {
        var voices = new[] { 0.0, 3.0, 3.0 }.Sum(g => PeerEstimator.GrowthWeight(g));

        Assert.True(voices < 1.2, $"three peers, two badly outgrown, should be worth ~1 voice; got {voices:N2}");
    }

    [Fact]
    [Trait("Verifies", "PERSTL-012")]
    public void TheEstimateNeverLeavesTheObservedRange()
    {
        var peers = new[] { Peer(880_000), Peer(915_000, growth: 2), Peer(1_000_000, growth: 0.5) };

        var estimate = PeerEstimator.Estimate(peers)!.Value;

        Assert.InRange(estimate, 880_000, 1_000_000);
    }

    [Fact]
    [Trait("Verifies", "PERSTL-009")]
    public void FewerPeersThanTheFloorIsNoOpinion()
    {
        var four = Enumerable.Range(0, 4).Select(i => Peer(970_000 + i * 1_000)).ToArray();
        var five = four.Append(Peer(974_000)).ToArray();

        Assert.Null(PeerEstimator.Estimate(four, minimumPeers: PeerEstimator.Phoenix2MinimumPeers));
        Assert.NotNull(PeerEstimator.Estimate(five, minimumPeers: PeerEstimator.Phoenix2MinimumPeers));
    }

    [Fact]
    [Trait("Verifies", "PERSTL-009")]
    public void TheDefaultFloorIsOnePeerSoPhoenixOneIsUnchanged()
    {
        Assert.Equal(950_000, PeerEstimator.Estimate(new[] { Peer(950_000) }));
        Assert.Null(PeerEstimator.Estimate(Array.Empty<PeerScore>(), minimumPeers: 0));
    }

    [Fact]
    [Trait("Verifies", "PERSTL-012")]
    public void TheMedianOfAnOddPeerCountIsTheMiddleScore()
    {
        var peers = new[] { Peer(940_000), Peer(985_000), Peer(962_000), Peer(990_000), Peer(975_000) };

        Assert.Equal(975_000, PeerEstimator.Estimate(peers, growthDecayLevels: 0,
            quantile: PeerEstimator.Median, minimumPeers: PeerEstimator.Phoenix2MinimumPeers));
    }

    [Fact]
    public void GrowthWeightingOffMeansEveryScoreIsAFullVoice()
    {
        Assert.Equal(1.0, PeerEstimator.GrowthWeight(3.0, decayLevels: 0), 6);
        Assert.Equal(
            PeerEstimator.Estimate(new[] { new PeerScore(950_000, 22.0, 19.0), Peer(980_000) }, growthDecayLevels: 0),
            PeerEstimator.Estimate(new[] { Peer(950_000), Peer(980_000) }, growthDecayLevels: 0));
    }
}
