using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed partial class PumbilityProjectionSagaTests
{
    [Fact]
    public async Task AChartNobodyComparableHasPlayedGetsNoProjection()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.DoesNotContain(chart.Id, result.ExpectedScores.Keys);
        Assert.DoesNotContain(chart.Id, result.ProjectedGains.Keys);
    }

    [Fact]
    public async Task TheEstimateComesFromThePeersWhoPlayedIt()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 900_000, 940_000, 950_000, 960_000, 970_000, 980_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.True(result.ExpectedScores.ContainsKey(chart.Id));
        Assert.InRange((int)result.ExpectedScores[chart.Id], 900_000, 980_000);
    }

    [Fact]
    public async Task PeersWhoHaveOutgrownTheirScoreCountForLess()
    {
        var flat = new ProjectionContext().WithChart(out var chartA, ChartType.Single, 20);
        flat.WithPeerScores(chartA, 900_000, 905_000, 910_000, 970_000, 975_000, 980_000);
        var flatResult = await flat.Saga.Handle(new ProjectPumbilityGainsQuery(flat.UserId), CancellationToken.None);

        var grown = new ProjectionContext().WithChart(out var chartB, ChartType.Single, 20);
        grown.WithPeerScore(chartB, 900_000, levelsGrownSince: 3)
            .WithPeerScore(chartB, 905_000, levelsGrownSince: 3)
            .WithPeerScore(chartB, 910_000, levelsGrownSince: 3)
            .WithPeerScore(chartB, 970_000)
            .WithPeerScore(chartB, 975_000)
            .WithPeerScore(chartB, 980_000);
        var grownResult =
            await grown.Saga.Handle(new ProjectPumbilityGainsQuery(grown.UserId), CancellationToken.None);

        Assert.True((int)grownResult.ExpectedScores[chartB.Id] > (int)flatResult.ExpectedScores[chartA.Id],
            "discounting outgrown scores should raise the estimate");
    }

    [Fact]
    public async Task ChartsOutsideTheScoringLevelWindowAreNotProjected()
    {
        var ctx = new ProjectionContext(20)
            .WithChart(out var far, ChartType.Single, 24, 24.0);
        ctx.WithPeerScores(far, 950_000, 955_000, 960_000, 965_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.DoesNotContain(far.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    public async Task Phoenix2HasNoLevelWindow()
    {
        var ctx = new ProjectionContext(20).WithPhoenix2Pool(50, 17_500)
            .WithChart(out var far, ChartType.Single, 26, 26.0);
        for (var i = 0; i < 5; i++) ctx.WithPumbilityPeer(far, phoenix2Score: 900_000 + i * 1_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Contains(far.Id, result.ExpectedScores.Keys);
        Assert.Equal(902_000, (int)result.ExpectedScores[far.Id]);
        ctx.Mediator.Verify(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AnEnergyReadsAnotherRungOffTheSameSweep()
    {
        var ctx = new ProjectionContext(20).WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 22);
        foreach (var score in new[] { 940_000, 962_000, 975_000, 985_000, 990_000 })
            ctx.WithPumbilityPeer(chart, phoenix2Score: score);

        var good = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2, null, Energy.Good),
            CancellationToken.None);
        var great = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);
        var top = await ctx.Saga.Handle(
            new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2, null, Energy.TopOfMyGame), CancellationToken.None);

        Assert.Equal(956_500, (int)good.ExpectedScores[chart.Id]);
        Assert.Equal(975_000, (int)great.ExpectedScores[chart.Id]);
        Assert.Equal(986_250, (int)top.ExpectedScores[chart.Id]);
        Assert.True(good.ProjectedGains[chart.Id] < great.ProjectedGains[chart.Id]);
        Assert.True(great.ProjectedGains[chart.Id] < top.ProjectedGains[chart.Id]);
        ctx.Stats.Verify(s => s.GetPlayersByPoolOfType(MixEnum.Phoenix2, It.IsAny<ChartType>(), It.IsAny<double>(), It.IsAny<double>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TheSweepNamesThePeerGroupPerTypeAndTheDarkOne()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_609.59)
            .WithChart(out var single, ChartType.Single, 20)
            .WithChart(out var dbl, ChartType.Double, 20);
        for (var i = 0; i < 6; i++) ctx.WithPumbilityPeer(single, phoenix2Score: 970_000);
        ctx.WithPhoenix2DoublesPool(29);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var singles = result.Peers![ChartType.Single];
        Assert.Equal(PeerGroupKind.PumbilityPeers, singles.Kind);
        Assert.Equal(17_609.59, singles.Center);
        Assert.False(singles.PlacedByEstimate);
        Assert.Equal(6, singles.Size);
        Assert.True(singles.IsLit);
        var doubles = result.Peers[ChartType.Double];
        Assert.False(doubles.IsLit);
        Assert.Equal(29, doubles.PoolCount);
        Assert.Equal(50, doubles.PoolSize);
        Assert.DoesNotContain(dbl.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    public async Task AChartIsScopedByItsScoringLevelNotItsPrintedLevel()
    {
        var ctx = new ProjectionContext(20)
            .WithChart(out var overrated, ChartType.Single, 24, 21.0);
        ctx.WithPeerScores(overrated, 950_000, 955_000, 960_000, 965_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.Contains(overrated.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    public async Task AskingForOnePoolProjectsOnlyThatType()
    {
        var ctx = new ProjectionContext()
            .WithChart(out var single, ChartType.Single, 20)
            .WithChart(out var doubles, ChartType.Double, 20);
        ctx.WithPeerScores(single, 950_000, 955_000, 960_000, 965_000);
        ctx.WithPeerScores(doubles, 950_000, 955_000, 960_000, 965_000);

        var result = await ctx.Saga.Handle(
            new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix, ChartType.Single),
            CancellationToken.None);

        Assert.Contains(single.Id, result.ExpectedScores.Keys);
        Assert.DoesNotContain(doubles.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-020")]
    public async Task AGainIsWhatTheChartAddsOverTheChartItWouldDisplace()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 980_000, 985_000, 990_000, 995_000);
        ctx.WithFullPoolAt(950_000, ChartType.Single, 18);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false);
        var projected = result.ExpectedScores[chart.Id];
        var expected = scoring.GetScore(chart, projected,
                           ScoringConfiguration.ExpectedPlateForScore(projected), false)
                       - ctx.PoolBaseline(scoring);
        Assert.Equal(expected, result.ProjectedGains[chart.Id], 6);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-020")]
    public async Task AScoredChartOutsideThePoolIsPricedAgainstTheBarNotItsOwnValue()
    {
        var ctx = new ProjectionContext().WithChart(out var weak, ChartType.Single, 20);
        ctx.WithPeerScores(weak, 985_000, 988_000, 990_000, 995_000);
        ctx.WithPoolAndTail(inPool: 950_000, belowBar: 905_000, ChartType.Single, 20, weak);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix, false);
        var projected = result.ExpectedScores[weak.Id];
        var expected = scoring.GetScore(weak, projected,
                           ScoringConfiguration.ExpectedPlateForScore(projected), false)
                       - ctx.PoolBaseline(scoring);
        Assert.Equal(expected, result.ProjectedGains[weak.Id], 6);
    }

    [Fact]
    public async Task APeerProjectionKeepsTheBetterPlateYouHold()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 22);
        foreach (var score in new[] { 990_000, 991_000, 991_632, 993_000, 994_000 })
            ctx.WithPumbilityPeer(chart, phoenix2Score: score);
        ctx.WithOwnScore(chart, 985_708, PhoenixPlate.SuperbGame);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(991_632, (int)result.ExpectedScores[chart.Id]);
        Assert.Equal(2.45, result.ProjectedGains[chart.Id], 2);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-020")]
    public async Task APeerProjectionAtOrBelowYourScoreOffersNothing()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 22);
        foreach (var score in new[] { 990_000, 991_000, 991_632, 993_000, 994_000 })
            ctx.WithPumbilityPeer(chart, phoenix2Score: score);
        ctx.WithOwnScore(chart, 993_000, PhoenixPlate.TalentedGame);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        Assert.True(scoring.GetScore(chart, 991_632, ScoringConfiguration.ExpectedPlateForScore(991_632), false)
                    > scoring.GetScore(chart, 993_000, PhoenixPlate.TalentedGame, false),
            "the guessed plate must out-price the held record, or this asserts nothing");

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.DoesNotContain(chart.Id, result.ProjectedGains.Keys);
    }

    [Fact]
    public async Task APeerProjectionOverABrokenHoldStillPays()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 22);
        foreach (var score in new[] { 990_000, 991_000, 991_632, 993_000, 994_000 })
            ctx.WithPumbilityPeer(chart, phoenix2Score: score);
        ctx.WithOwnScore(chart, 995_000, isBroken: true);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(scoring.GetScore(chart, 991_632, ScoringConfiguration.ExpectedPlateForScore(991_632), false),
            result.ProjectedGains[chart.Id], 6);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-020")]
    public async Task AChartThatCannotClearTheBarIsNotOffered()
    {
        var ctx = new ProjectionContext(17).WithChart(out var weak, ChartType.Single, 15);
        ctx.WithPeerScores(weak, 910_000, 915_000, 920_000, 925_000);
        ctx.WithFullPoolAt(990_000, ChartType.Single, 22);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.DoesNotContain(weak.Id, result.ProjectedGains.Keys);
        Assert.DoesNotContain(weak.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-020")]
    public async Task TheAdviceStopsAtAHundredAndKeepsTheBestOnes()
    {
        var ctx = new ProjectionContext();
        var offered = new List<int>();
        for (var i = 0; i < 130; i++)
        {
            ctx.WithChart(out var single, ChartType.Single, 20);
            ctx.WithPeerScores(single, 900_000 + i * 500, 905_000 + i * 500, 910_000 + i * 500);
            offered.Add(910_000 + i * 500);
        }

        var result = await ctx.Saga.Handle(
            new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix, ChartType.Single),
            CancellationToken.None);

        Assert.Equal(100, result.ProjectedGains.Count);
        Assert.True(result.ProjectedGains.Values.Min() > 0);
        Assert.Equal(100, result.ExpectedScores.Count);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-009")]
    public async Task ARepeatVisitDoesNotSweepTheCohortAgain()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);

        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Scores.Verify(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.History.Verify(h => h.GetHistory(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-009")]
    public async Task AnImportDropsTheCachedProjection()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Cache.Evict(ctx.UserId, MixEnum.Phoenix);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Scores.Verify(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task AWipeWithNoNamedMixDropsEveryMix()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Cache.Evict(ctx.UserId, null);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Scores.Verify(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task OnePlayersImportLeavesAnotherPlayersProjectionAlone()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Cache.Evict(Guid.NewGuid(), MixEnum.Phoenix);
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        ctx.Scores.Verify(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
            It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TwoCallersArrivingTogetherShareOneSweep()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);

        var gate = new TaskCompletionSource();
        var sweeps = 0;
        ctx.Scores.Setup(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                Interlocked.Increment(ref sweeps);
                await gate.Task;
                return Array.Empty<UserPhoenixScore>().AsEnumerable();
            });

        var first = ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);
        var second = ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);
        gate.SetResult();
        await Task.WhenAll(first, second);

        Assert.Equal(1, sweeps);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-009")]
    public async Task AFailedSweepIsNotHandedToEverybodyForADay()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);

        var attempts = 0;
        ctx.Scores.Setup(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                attempts++;
                if (attempts == 1) throw new InvalidOperationException("the ledger was busy");
                return Task.FromResult(Array.Empty<UserPhoenixScore>().AsEnumerable());
            });

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None));
        await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(2, attempts);
    }

    [Fact]
    public async Task APlayerWithNoCompetitiveLevelGetsNothingRatherThanNonsense()
    {
        var ctx = new ProjectionContext(1, 1).WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScores(chart, 950_000, 955_000, 960_000, 965_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.Empty(result.ExpectedScores);
    }

    [Fact]
    public async Task APhoenix2ProjectionNeverHearsPhoenix1Evidence()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 20);
        for (var i = 0; i < 5; i++)
            ctx.WithPumbilityPeer(chart, phoenix1Score: 940_000 + i * 5_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.DoesNotContain(chart.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    public async Task APhoenix2ProjectionIsTheMedianOfFiveOrMorePumbilityPeers()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 20);
        foreach (var score in new[] { 940_000, 985_000, 962_000, 990_000, 975_000 })
            ctx.WithPumbilityPeer(chart, phoenix2Score: score);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(975_000, (int)result.ExpectedScores[chart.Id]);
    }

    [Fact]
    public async Task FourPumbilityPeersAreNotAnOpinionWhileTheBandAnswersElsewhere()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var thin, ChartType.Single, 20)
            .WithChart(out var answered, ChartType.Single, 20);
        var peers = new List<Guid>();
        foreach (var score in new[] { 985_000, 985_000, 990_000, 990_000 })
        {
            ctx.WithPumbilityPeer(out var peer, thin, phoenix2Score: score);
            peers.Add(peer);
        }

        ctx.WithPumbilityPeer(out var fifth, answered, phoenix2Score: 975_000);
        foreach (var peer in peers) ctx.WithPeerPhoenix2Score(peer, answered, 975_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.NotNull(fifth);
        Assert.Contains(answered.Id, result.ExpectedScores.Keys);
        Assert.DoesNotContain(thin.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    public async Task ABandTooThinToMeetTheFloorGetsAnAnswerRatherThanAnEmptyPage()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_500)
            .WithChart(out var chart, ChartType.Single, 20);
        foreach (var score in new[] { 985_000, 985_000, 990_000, 990_000 })
            ctx.WithPumbilityPeer(chart, phoenix2Score: score);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Contains(chart.Id, result.ExpectedScores.Keys);
        Assert.True(result.Peers![ChartType.Single].AnsweredBelowFloor);
    }

    [Fact]
    public async Task APhoenix1ProjectionNeverReachesIntoPhoenix2()
    {
        var ctx = new ProjectionContext().WithChart(out var chart, ChartType.Single, 20);
        ctx.WithPeerScore(chart, 950_000, mix: MixEnum.Phoenix2)
            .WithPeerScore(chart, 955_000, mix: MixEnum.Phoenix2)
            .WithPeerScore(chart, 960_000, mix: MixEnum.Phoenix2);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId), CancellationToken.None);

        Assert.DoesNotContain(chart.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-007")]
    public async Task AShortPoolIsPlacedByItsExtrapolatedFinishAndSaysSo()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(25, 0)
            .WithPoolOf(25, 970_000, ChartType.Single, 20)
            .WithChart(out var chart, ChartType.Single, 20);
        for (var i = 0; i < 6; i++) ctx.WithPumbilityPeer(chart, phoenix2Score: 985_000);
        var expected = ProjectionContext.PricedAt(ctx.ChartsInPool.First(), 970_000) * PeerGroup.PumbilityPoolSize;

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var group = result.Peers![ChartType.Single];
        Assert.True(group.IsLit);
        Assert.True(group.PlacedByEstimate);
        Assert.Equal(expected, group.Center, 6);
        Assert.Equal(PeerGroup.PumbilityProjectionGate, group.PoolSize);
        Assert.Equal(25, group.PoolCount);
        Assert.Contains(chart.Id, result.ExpectedScores.Keys);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-007")]
    public async Task AnUnevenShortPoolFillsItsEmptySlotsAtTheWeakestChartHeld()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(25, 0)
            .WithPoolOf(20, 995_000, ChartType.Single, 23)
            .WithPoolOf(5, 850_000, ChartType.Single, 11)
            .WithChart(out var chart, ChartType.Single, 20);
        for (var i = 0; i < 6; i++) ctx.WithPumbilityPeer(chart, phoenix2Score: 985_000);

        var strong = ProjectionContext.PricedAt(ctx.ChartsInPool[0], 995_000);
        var weak = ProjectionContext.PricedAt(ctx.ChartsInPool[20], 850_000);
        var expected = 20 * strong + 30 * weak;
        Assert.NotEqual(expected, strong * PeerGroup.PumbilityPoolSize);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var group = result.Peers![ChartType.Single];
        Assert.True(group.PlacedByEstimate);
        Assert.Equal(expected, group.Center, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBPLAY-007")]
    public async Task AShortPoolOfOneTypeIsPlacedByItsOwnFinishWhateverTheOtherTypeHolds()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(50, 17_609.59)
            .WithFullPoolAt(900_000, ChartType.Single, 15)
            .WithPoolOf(29, 960_000, ChartType.Double, 18)
            .WithChart(out var dbl, ChartType.Double, 20);
        ctx.WithPhoenix2DoublesPool(29);
        for (var i = 0; i < 6; i++) ctx.WithPumbilityPeer(dbl, phoenix2Score: 985_000);
        var held = ctx.ChartsInPool.First(c => c.Type == ChartType.Double && (int)c.Level == 18);
        var expected = ProjectionContext.PricedAt(held, 960_000) * PeerGroup.PumbilityPoolSize;

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var doubles = result.Peers![ChartType.Double];
        Assert.True(doubles.IsLit);
        Assert.True(doubles.PlacedByEstimate);
        Assert.Equal(expected, doubles.Center, 6);
        Assert.Equal(29, doubles.PoolCount);
        Assert.Equal(PeerGroup.PumbilityProjectionGate, doubles.PoolSize);
        Assert.Contains(dbl.Id, result.ExpectedScores.Keys);
        Assert.False(result.Peers[ChartType.Single].PlacedByEstimate);
    }

    [Fact]
    public async Task UnderTheGateTheChipCountsTowardTwentyRatherThanFifty()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(19, 0)
            .WithPoolOf(19, 970_000, ChartType.Single, 20)
            .WithChart(out var chart, ChartType.Single, 20);
        for (var i = 0; i < 6; i++) ctx.WithPumbilityPeer(chart, phoenix2Score: 985_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var group = result.Peers![ChartType.Single];
        Assert.False(group.IsLit);
        Assert.Equal(19, group.PoolCount);
        Assert.Equal(PeerGroup.PumbilityProjectionGate, group.PoolSize);
        Assert.Empty(result.ExpectedScores);
    }

    [Fact]
    public async Task AnAccountWithoutAFullPhoenix2PoolOfTheTypeGetsNothingForThatType()
    {
        var ctx = new ProjectionContext().WithPhoenix2Pool(29, 17_500)
            .WithChart(out var chart, ChartType.Double, 20);
        for (var i = 0; i < 6; i++) ctx.WithPumbilityPeer(chart, phoenix2Score: 970_000);

        var result = await ctx.Saga.Handle(new ProjectPumbilityGainsQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.DoesNotContain(chart.Id, result.ExpectedScores.Keys);
    }

    private sealed class ProjectionContext
    {
        private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly List<Chart> _charts = new();
        private readonly double _doubles;
        private readonly Dictionary<Guid, HashSet<MixEnum>> _peerCohortMixes = new();
        private readonly List<PlayerRatingRecord> _peerHistory = new();
        private readonly Dictionary<Guid, double> _peerLevelNow = new();
        private readonly List<(MixEnum Mix, UserPhoenixScore Score)> _peerScores = new();
        private readonly Dictionary<Guid, double> _scoringLevels = new();
        private readonly double _singles;
        private readonly List<RecordedPhoenixScore> _topScores = new();
        private double _phoenix2Total;
        private readonly Dictionary<ChartType, int> _phoenix2PoolSizes = new();
        private readonly Dictionary<Guid, int> _pumbilityPeerPools = new();
        private readonly Dictionary<Guid, double> _peerTotals = new();
        private readonly Dictionary<Guid, (string Name, bool IsPublic)> _peerIdentity = new();

        public ProjectionContext(double singlesCompetitive = 20, double doublesCompetitive = 20)
        {
            _singles = singlesCompetitive;
            _doubles = doublesCompetitive;

            Stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.Is<Guid>(g => g == UserId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum mix, Guid _, CancellationToken _) =>
                    StatsFor(UserId, _singles, _doubles, mix == MixEnum.Phoenix2 ? _phoenix2Total : 0));
            Stats.Setup(s => s.GetPlayersByPoolOfType(MixEnum.Phoenix2, It.IsAny<ChartType>(), It.IsAny<double>(), It.IsAny<double>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _pumbilityPeerPools.Keys.ToArray().AsEnumerable());
            Stats.Setup(s => s.GetStats(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum mix, IEnumerable<Guid> ids, CancellationToken _) => ids
                    .Where(id => id == UserId || KnownIn(id, mix))
                    .Select(id => id == UserId
                        ? StatsFor(UserId, _singles, _doubles, mix == MixEnum.Phoenix2 ? _phoenix2Total : 0)
                        : StatsFor(id, _peerLevelNow[id], _peerLevelNow[id], _peerTotals.GetValueOrDefault(id)))
                    .ToArray().AsEnumerable());
            Users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids
                    .Where(id => id == UserId || _peerIdentity.ContainsKey(id))
                    .Select(id => id == UserId
                        ? new UserBuilder().WithId(UserId).WithName("Viewer").WithIsPublic(true).Build()
                        : new UserBuilder().WithId(id).WithName(_peerIdentity[id].Name).WithIsPublic(_peerIdentity[id].IsPublic).Build())
                    .ToArray().AsEnumerable());
            CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
            CurrentUser.Setup(c => c.User).Returns(() => new UserBuilder().WithId(UserId).WithName("Viewer").Build());
            Scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.Is<Guid>(g => g == UserId), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _topScores.ToArray().AsEnumerable());
            Stats.Setup(s => s.GetPlayersByCompetitiveRange(It.IsAny<MixEnum>(), It.IsAny<ChartType?>(),
                    It.IsAny<double>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum mix, ChartType? _, double _, double _, CancellationToken _) =>
                    _peerLevelNow.Keys.Where(id => KnownIn(id, mix)).ToArray().AsEnumerable());

            History.Setup(h => h.GetHistory(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _peerHistory.ToArray().AsEnumerable());

            Scores.Setup(s => s.GetPlayerScoresInLevelRange(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<DifficultyLevel>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum mix, IEnumerable<Guid> userIds, ChartType type, DifficultyLevel min,
                    DifficultyLevel max, CancellationToken _) =>
                {
                    var asked = userIds.ToHashSet();
                    var real = _peerScores
                        .Where(p => p.Mix == mix && asked.Contains(p.Score.UserId))
                        .Where(p =>
                        {
                            var chart = _charts.FirstOrDefault(c => c.Id == p.Score.ChartId);
                            return chart != null && chart.Type == type
                                                 && (int)chart.Level >= (int)min && (int)chart.Level <= (int)max;
                        })
                        .Select(p => p.Score).ToArray();
                    if (mix != MixEnum.Phoenix2) return real.AsEnumerable();
                    var fillers = asked.SelectMany(id => Enumerable.Range(0,
                            Math.Max(0, Phoenix2PoolSize(id, type) - real.Count(r => r.UserId == id)))
                        .Select(i => new UserPhoenixScore(id, FillerChart(id, i), "Peer", 950_000,
                            PhoenixPlate.FairGame, false)));
                    return real.Concat(fillers).ToArray().AsEnumerable();
                });

            Scores.Setup(s => s.GetPlayerScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum mix, IEnumerable<Guid> userIds, IEnumerable<Guid> chartIds,
                    CancellationToken _) =>
                {
                    var wanted = chartIds.ToHashSet();
                    var asked = userIds.ToHashSet();
                    return _peerScores
                        .Where(p => p.Mix == mix && wanted.Contains(p.Score.ChartId) && asked.Contains(p.Score.UserId))
                        .Select(p => p.Score).ToArray().AsEnumerable();
                });

            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _charts.ToArray().AsEnumerable());
            Mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => (IDictionary<Guid, double>)new Dictionary<Guid, double>(_scoringLevels));
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IRequest<IEnumerable<RecordedPhoenixScore>> request, CancellationToken _) =>
                {
                    var query = (GetTop50ForPlayerQuery)request;
                    return _topScores.Where(t => query.ChartType == null ||
                                                 _charts.First(c => c.Id == t.ChartId).Type == query.ChartType);
                });
            Mediator.Setup(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Array.Empty<SongTierListEntry>().AsEnumerable());

            Cache = new PumbilityProjectionCache();
            Saga = new PumbilityProjectionSaga(Mediator.Object,
                new ScoreProjector(Scores.Object, Stats.Object, History.Object, Official.Object), Cache, Scores.Object, Stats.Object,
                Users.Object, CurrentUser.Object, Official.Object);
        }

        public Guid UserId { get; } = Guid.NewGuid();
        public Mock<IMediator> Mediator { get; } = new();

        public Mock<IOfficialPlacementReader> Official { get; } = NoBoard.Mock();

        private readonly List<BoardPeerReading> _boardPeers = new();
        private readonly List<BoardScoreReading> _boardScores = new();
        private readonly Dictionary<Guid, OfficialChartRanking> _rankings = new();

        public ProjectionContext WithBoardPeer(ChartType type, int boardPlayerId, string tag,
            params (Chart Chart, int Score)[] scores)
        {
            _boardPeers.Add(new BoardPeerReading(new[] { boardPlayerId }, tag, 9_000, null));
            foreach (var (chart, score) in scores)
                _boardScores.Add(new BoardScoreReading(boardPlayerId, chart.Id, chart.Level, score));
            Official.Setup(o => o.GetBoardPeers(MixEnum.Phoenix2, type, It.IsAny<double>(), It.IsAny<double>(),
                    It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new BoardPeerGroupReading(Now, _boardPeers));
            Official.Setup(o => o.GetBoardScores(MixEnum.Phoenix2, type, It.IsAny<IReadOnlyCollection<int>>(),
                    It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _boardScores);
            return this;
        }

        public ProjectionContext WithChartRanking(Chart chart, int places, int lowestScore)
        {
            _rankings[chart.Id] = new OfficialChartRanking(places, lowestScore);
            Official.Setup(o => o.GetChartRankings(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => _rankings);
            return this;
        }
        public Mock<IPlayerStatsReader> Stats { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public Mock<IPlayerHistoryRepository> History { get; } = new();
        public Mock<IUserReader> Users { get; } = new();
        public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();
        public PumbilityProjectionSaga Saga { get; }

        public PumbilityProjectionCache Cache { get; }

        public ProjectionContext WithChart(out Chart chart, ChartType type, int level, double? scoringLevel = null)
        {
            chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix,
                new Song($"Song {_charts.Count}", SongType.Arcade, new Uri("https://piu.test/i.png"),
                    TimeSpan.FromMinutes(2), "Artist", 180),
                type, level, MixEnum.Phoenix, null, null);
            _charts.Add(chart);
            _scoringLevels[chart.Id] = scoringLevel ?? level;
            return this;
        }

        public ProjectionContext WithPeerScores(Chart chart, params int[] scores)
        {
            foreach (var score in scores) WithPeerScore(chart, score);
            return this;
        }

        public ProjectionContext WithPeerScore(Chart chart, int score, double levelsGrownSince = 0,
            MixEnum mix = MixEnum.Phoenix)
        {
            var peer = Guid.NewGuid();
            var levelNow = chart.Type == ChartType.Single ? _singles : _doubles;
            _peerLevelNow[peer] = levelNow;
            _peerCohortMixes[peer] = new HashSet<MixEnum> { mix };
            var recordedAt = Now.AddDays(-100);
            _peerScores.Add((mix, new UserPhoenixScore(peer, chart.Id, "Peer", score, PhoenixPlate.MarvelousGame,
                false, true, recordedAt)));
            var then = levelNow - levelsGrownSince;
            _peerHistory.Add(new PlayerRatingRecord(peer, recordedAt.AddDays(-1), then, then, then, 0, 0));
            return this;
        }

        public ProjectionContext WithPhoenix2Pool(int poolSize, double total)
        {
            _phoenix2Total = total;
            _phoenix2PoolSizes[ChartType.Single] = poolSize;
            _phoenix2PoolSizes[ChartType.Double] = poolSize;
            return this;
        }

        public ProjectionContext WithPhoenix2DoublesPool(int poolSize)
        {
            _phoenix2PoolSizes[ChartType.Double] = poolSize;
            return this;
        }

        public ProjectionContext WithPumbilityPeer(Chart chart, int? phoenix2Score = null, int? phoenix1Score = null,
            int poolSize = 50)
        {
            return WithPumbilityPeer(out _, chart, phoenix2Score, phoenix1Score, poolSize);
        }

        public ProjectionContext WithPumbilityPeer(out Guid peer, Chart chart, int? phoenix2Score = null,
            int? phoenix1Score = null, int poolSize = 50, string? name = null, bool isPublic = true, double total = 17_500)
        {
            peer = Guid.NewGuid();
            _pumbilityPeerPools[peer] = poolSize;
            _peerLevelNow[peer] = 20;
            _peerTotals[peer] = total;
            _peerIdentity[peer] = (name ?? $"Peer {_peerIdentity.Count + 1}", isPublic);
            _peerCohortMixes[peer] = new HashSet<MixEnum> { MixEnum.Phoenix, MixEnum.Phoenix2 };
            if (phoenix2Score is { } p2)
                _peerScores.Add((MixEnum.Phoenix2, new UserPhoenixScore(peer, chart.Id, "Peer", p2,
                    PhoenixPlate.MarvelousGame, false, true, Now.AddDays(-10))));
            if (phoenix1Score is { } p1)
                _peerScores.Add((MixEnum.Phoenix, new UserPhoenixScore(peer, chart.Id, "Peer", p1,
                    PhoenixPlate.MarvelousGame, false, true, Now.AddDays(-400))));
            return this;
        }

        public ProjectionContext WithPeerPhoenix2Score(Guid peer, Chart chart, int score)
        {
            _peerScores.Add((MixEnum.Phoenix2, new UserPhoenixScore(peer, chart.Id, "Peer", score,
                PhoenixPlate.MarvelousGame, false, true, Now.AddDays(-10))));
            return this;
        }

        public ProjectionContext WithPeerPhoenix1Score(Guid peer, Chart chart, int score)
        {
            _peerScores.Add((MixEnum.Phoenix, new UserPhoenixScore(peer, chart.Id, "Peer", score,
                PhoenixPlate.MarvelousGame, false, true, Now.AddDays(-400))));
            return this;
        }

        public ProjectionContext WithOwnScore(Chart chart, int score, PhoenixPlate plate = PhoenixPlate.MarvelousGame,
            bool isBroken = false)
        {
            _topScores.Add(new RecordedPhoenixScore(chart.Id, score, isBroken ? null : plate, isBroken,
                Now.AddDays(-30)));
            return this;
        }

        private int Phoenix2PoolSize(Guid id, ChartType type)
        {
            if (id == UserId) return _phoenix2PoolSizes.GetValueOrDefault(type);
            return _pumbilityPeerPools.GetValueOrDefault(id);
        }

        private static Guid FillerChart(Guid user, int index)
        {
            var bytes = user.ToByteArray();
            bytes[0] = (byte)(index & 0xFF);
            bytes[1] = (byte)((index >> 8) & 0xFF);
            bytes[2] ^= 0x5A;
            return new Guid(bytes);
        }

        public ChartType TypeOf(Guid chartId) => _charts.First(c => c.Id == chartId).Type;

        private bool KnownIn(Guid peer, MixEnum mix)
        {
            return _peerCohortMixes.TryGetValue(peer, out var mixes) && mixes.Contains(mix);
        }

        public ProjectionContext WithPoolAndTail(int inPool, int belowBar, ChartType type, int level,
            Chart tailChart)
        {
            WithFullPoolAt(inPool, type, level);
            _topScores.Add(new RecordedPhoenixScore(tailChart.Id, belowBar, PhoenixPlate.FairGame, false,
                Now.AddDays(-300)));
            return this;
        }

        public ProjectionContext WithFullPoolAt(int score, ChartType type, int level)
        {
            return WithPoolOf(50, score, type, level);
        }

        public ProjectionContext WithPoolOf(int count, int score, ChartType type, int level)
        {
            for (var i = 0; i < count; i++)
            {
                WithChart(out var filler, type, level);
                _topScores.Add(new RecordedPhoenixScore(filler.Id, score, PhoenixPlate.MarvelousGame, false,
                    Now.AddDays(-200)));
            }

            return this;
        }

        public IReadOnlyList<Chart> ChartsInPool => _charts;

        public static double PricedAt(Chart chart, int score)
        {
            return ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false)
                .GetScore(chart, score, PhoenixPlate.MarvelousGame, false);
        }

        public double PoolBaseline(ScoringConfiguration scoring)
        {
            if (_topScores.Count < 50) return 0;
            return _topScores
                .Select(t => (int)scoring.GetScore(_charts.First(c => c.Id == t.ChartId), t.Score!.Value,
                    t.Plate ?? PhoenixPlate.RoughGame, t.IsBroken))
                .OrderByDescending(v => v).Take(50).Min();
        }

        private static PlayerStatsRecord StatsFor(Guid userId, double singles, double doubles, double total = 0)
        {
            return new PlayerStatsRecord(userId, 0, 1, 0, 0, 0,
                total, 0, 0,
                total, 0, 0,
                total, 0, 0,
                (singles + doubles) / 2,
                singles,
                doubles);
        }
    }
}
