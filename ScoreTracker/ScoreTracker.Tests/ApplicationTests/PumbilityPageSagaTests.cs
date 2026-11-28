using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PumbilityPageSagaTests
{
    [Fact]
    public async Task TheBarIsWhatTheFiftiethChartIsWorth()
    {
        var ctx = new PageContext().WithPool(60, ChartType.Single, 20);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(50, page.Pool.Count);
        Assert.Equal(page.Pool[^1].Value, page.Bar);
        Assert.Equal(page.Pool[^1].ChartId, page.BarChartId);
    }

    [Fact]
    public async Task AnUnfilledPoolHasNoBarBecauseNothingIsBeingDisplaced()
    {
        var ctx = new PageContext().WithPool(12, ChartType.Single, 20);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        Assert.Null(page.Bar);
        Assert.Null(page.BarChartId);
        Assert.Equal(12, page.Pool.Count);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-016")]
    public async Task TheWaitingRoomIsWhatHasToCrossTheLine()
    {
        var ctx = new PageContext().WithPool(60, ChartType.Single, 20);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(6, page.WaitingRoom.Count);
        Assert.Equal(51, page.WaitingRoom[0].Place);
        Assert.True(page.WaitingRoom.All(w => w.Value <= page.Bar),
            "nothing in the waiting room may out-rank the bar");
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-016")]
    public async Task ThePoolReportsHowFlatItIs()
    {
        var ctx = new PageContext().WithPool(55, ChartType.Single, 20);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        Assert.True(page.PoolTop >= page.PoolBottom);
        Assert.InRange(page.PoolSpread, 0, 1);
        Assert.Equal(page.Pool.Sum(p => p.Value), page.Total);
    }

    [Fact]
    public async Task ATargetKnowsWhetherYouAlreadyHoldTheChart()
    {
        var ctx = new PageContext().WithPool(55, ChartType.Single, 20);
        ctx.WithTarget(out var upgrade, gain: 400, projected: 985_000, current: 930_000)
            .WithTarget(out var fresh, gain: 300, projected: 960_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        var upgradeRow = page.Targets.Single(t => t.ChartId == upgrade);
        var freshRow = page.Targets.Single(t => t.ChartId == fresh);
        Assert.NotNull(upgradeRow.Current);
        Assert.Null(freshRow.Current);
    }

    [Fact]
    public async Task TargetsComeBackBestGainFirst()
    {
        var ctx = new PageContext().WithPool(55, ChartType.Single, 20);
        ctx.WithTarget(out _, gain: 120, projected: 950_000)
            .WithTarget(out var biggest, gain: 900, projected: 990_000)
            .WithTarget(out _, gain: 400, projected: 970_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(biggest, page.Targets[0].ChartId);
        Assert.True(page.Targets.Select(t => t.Gain).SequenceEqual(
            page.Targets.Select(t => t.Gain).OrderByDescending(g => g)));
    }

    [Fact]
    public async Task TheEnergyIsHandedToTheProjectionAndDefaultsToGreat()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 20);

        await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, null, Energy.TopOfMyGame),
            CancellationToken.None);
        await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2), CancellationToken.None);

        ctx.Mediator.Verify(m => m.Send(It.Is<ProjectPumbilityGainsQuery>(q => q.Energy == Energy.TopOfMyGame),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(It.Is<ProjectPumbilityGainsQuery>(q => q.Energy == Energy.Great),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-010")]
    public async Task InPhoenix2YourOwnPhoenix1ScoresBecomeTargets()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.NotEmpty(page.Targets);
        Assert.All(page.Targets, t => Assert.Equal(TargetSource.Phoenix1, t.Source));
    }

    [Fact]
    [Trait("Verifies", "PMBP1-011")]
    public async Task AScoreYouAlreadyHitBeatsAnEstimateOfWhatYouMight()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000);
        var contested = ctx.FirstPhoenixChart();
        ctx.WithPeerProjection(contested, projected: 910_000, gain: 999);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == contested);
        Assert.Equal(TargetSource.Phoenix1, row.Source);
        Assert.Equal(985_000, (int)row.Projected);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-010")]
    public async Task CarryoverSuggestionsReachPastTheFiftiethScore()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 120, 985_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.True(page.Targets.Count > 50,
            $"only {page.Targets.Count} suggestions — the pool cap is still in the way");
        Assert.All(page.Targets, t => Assert.Equal(TargetSource.Phoenix1, t.Source));
    }

    [Fact]
    [Trait("Verifies", "PMBP1-003")]
    public async Task ThePoolFiguresStillMeanTheTopFiftyAfterReadingDeeper()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 120, 985_000);

        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId),
            CancellationToken.None);

        Assert.Equal(50, carry.Entries.Count);
        Assert.Equal(50, carry.SinglesInPool + carry.DoublesInPool);
        Assert.NotEmpty(carry.Candidates);
        Assert.All(carry.Candidates, c => Assert.True(c.Place > 50));
    }

    [Fact]
    public async Task TheListIsOneRankedHundredAcrossBothSources()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 160, 985_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Equal(100, page.Targets.Count);
        Assert.True(page.Targets.Select(t => t.Gain).SequenceEqual(
            page.Targets.Select(t => t.Gain).OrderByDescending(g => g)));
    }

    [Fact]
    [Trait("Verifies", "PMBP1-011")]
    public async Task AChartBothSourcesNameSpendsOneSlotNotTwo()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000);
        var contested = ctx.FirstPhoenixChart();
        ctx.WithPeerProjection(contested, projected: 910_000, gain: 999);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.Single(page.Targets, t => t.ChartId == contested);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-010")]
    public async Task OnPhoenix1NothingClaimsToBeCarriedOver()
    {
        var ctx = new PageContext().WithPool(55, ChartType.Single, 20);
        ctx.WithTarget(out _, gain: 400, projected: 985_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId), CancellationToken.None);

        Assert.All(page.Targets, t => Assert.Equal(TargetSource.Peers, t.Source));
    }

    [Fact]
    [Trait("Verifies", "PMBP1-004")]
    public async Task TheCarryoverShowsWhichPoolPhoenix2WouldGiveYou()
    {
        var ctx = new PageContext()
            .WithPhoenixScores(ChartType.Single, 22, 30, 985_000)
            .WithPhoenixScores(ChartType.Double, 23, 30, 985_000);

        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(50, carry.SinglesInPool + carry.DoublesInPool);
        Assert.Equal(50, carry.Phoenix1SinglesInPool + carry.Phoenix1DoublesInPool);
        Assert.True(carry.Projected > 0);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-003")]
    [Trait("Verifies", "PMBP1-010")]
    public async Task AChartWithNoPhoenix2AppearanceIsNeverATarget()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000, availableInPhoenix2: false);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);
        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId), CancellationToken.None);

        Assert.All(carry.Entries, e => Assert.False(e.AvailableInPhoenix2));
        Assert.Empty(page.Targets);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-003")]
    public async Task ARepricedScoreIsPricedAtThePhoenix2LevelNotThePhoenix1One()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 23, 55, 985_000);
        var downrated = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Level(downrated, 22);

        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId), CancellationToken.None);

        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var row = carry.Entries.Concat(carry.Candidates).Single(e => e.ChartId == downrated);
        var here = scoring.GetScore(ChartType.Single, 22, row.Phoenix1Score, PhoenixPlate.MarvelousGame);
        var there = scoring.GetScore(ChartType.Single, 23, row.Phoenix1Score, PhoenixPlate.MarvelousGame);

        Assert.True(here < there, "the two levels must disagree or this asserts nothing");
        Assert.Equal(here, row.Phoenix2Value, 2);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-006")]
    public async Task TheCarryoverSaysWhereTheRecordWouldLandOnAllThreeLadders()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 24, 55, 995_000);

        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(3, carry.ProjectedTitles.Count);
        var singles = carry.ProjectedTitles.Single(t => t.Pool == PumbilityPool.Singles);
        Assert.Equal(carry.Projected, singles.Value, 2);
        Assert.NotNull(singles.Title);
        Assert.Null(carry.ProjectedTitles.Single(t => t.Pool == PumbilityPool.Doubles).Title);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-010")]
    public async Task AChartYouDidBetterOnInPhoenix1IsATargetPricedAtTheDifference()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000);
        var contested = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(contested, 900_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == contested);
        Assert.Equal(TargetSource.Phoenix1, row.Source);
        Assert.True(row.Gain > 0);
        Assert.True(row.Gain < page.Targets.Max(t => t.Gain),
            "the gain was not reduced by what the chart already contributes");
    }

    [Fact]
    [Trait("Verifies", "PMBP1-010")]
    public async Task ACarriedScoreKeepsTheBetterPlateYouHoldHere()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 1, 991_632);
        var chart = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(chart, 985_708, plate: PhoenixPlate.SuperbGame);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == chart);
        Assert.Equal(TargetSource.Phoenix1, row.Source);
        Assert.Equal(991_632, (int)row.Projected);
        Assert.Equal(2.45, row.Gain, 2);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-010")]
    public async Task ACarriedPlateYouHitInPhoenix1IsPricedAtYourScoreHere()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 1, 982_000,
            plate: PhoenixPlate.SuperbGame);
        var chart = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(chart, 988_000, plate: PhoenixPlate.MarvelousGame);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var held = scoring.GetScore(ChartType.Single, 22, 988_000, PhoenixPlate.MarvelousGame);
        Assert.True(scoring.GetScore(ChartType.Single, 22, 982_000, PhoenixPlate.SuperbGame) < held,
            "the Phoenix 1 record alone must be worth less than what is held, or this asserts nothing");

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == chart);
        Assert.Equal(982_000, (int)row.Projected);
        Assert.Equal(scoring.GetScore(ChartType.Single, 22, 988_000, PhoenixPlate.SuperbGame) - held,
            row.Gain, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-004")]
    public async Task TheProjectedAverageUsesTheSamePlateRuleAsTheGains()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 1, 991_632,
            plate: PhoenixPlate.SuperbGame);
        var chart = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(chart, 985_708, plate: PhoenixPlate.MarvelousGame);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);
        var row = page.Targets.Single(t => t.ChartId == chart);
        var held = scoring.GetScore(ChartType.Single, 22, 985_708, PhoenixPlate.MarvelousGame);
        Assert.NotNull(rail.ProjectedAverage);
        Assert.Equal(held + row.Gain, rail.ProjectedAverage!.Value * 50, 6);
        Assert.Equal(scoring.GetScore(ChartType.Single, 22, 991_632, PhoenixPlate.SuperbGame),
            rail.ProjectedAverage.Value * 50, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-011")]
    public async Task APlateOnlyCarriedRowLeavesALargerPeerEstimateStanding()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 1, 982_000,
            plate: PhoenixPlate.SuperbGame);
        var chart = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(chart, 988_000, plate: PhoenixPlate.MarvelousGame);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var held = scoring.GetScore(ChartType.Single, 22, 988_000, PhoenixPlate.MarvelousGame);
        var peerValue = scoring.GetScore(ChartType.Single, 22, 993_000, PhoenixPlate.MarvelousGame);
        ctx.WithPeerProjection(chart, 993_000, peerValue - held);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == chart);
        Assert.Equal(TargetSource.Peers, row.Source);
        Assert.Equal(993_000, (int)row.Projected);
        Assert.Equal(2.45, row.Gain, 2);
        var rail = Assert.Single(page.Rails!);
        Assert.Equal(366.52, rail.ProjectedAverage!.Value * 50, 2);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-011")]
    public async Task APlateOnlyCarriedRowOutweighsASmallerPeerEstimate()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 1, 982_000,
            plate: PhoenixPlate.SuperbGame);
        var chart = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(chart, 988_000, plate: PhoenixPlate.MarvelousGame)
            .WithPeerProjection(chart, 988_500, 0.1);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var merged = scoring.GetScore(ChartType.Single, 22, 988_000, PhoenixPlate.SuperbGame);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == chart);
        Assert.Equal(TargetSource.Phoenix1, row.Source);
        Assert.Equal(0.49, row.Gain, 2);
        var rail = Assert.Single(page.Rails!);
        Assert.Equal(merged, rail.ProjectedAverage!.Value * 50, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-011")]
    public async Task ACarriedScoreAboveTheOneHeldReplacesEvenABiggerEstimate()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 1, 991_632);
        var chart = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(chart, 985_708, plate: PhoenixPlate.SuperbGame)
            .WithPeerProjection(chart, 995_000, 999);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        var row = page.Targets.Single(t => t.ChartId == chart);
        Assert.Equal(TargetSource.Phoenix1, row.Source);
        Assert.Equal(991_632, (int)row.Projected);
    }

    [Theory]
    [InlineData(PhoenixPlate.SuperbGame, 367.01)]
    [InlineData(PhoenixPlate.TalentedGame, 366.52)]
    public async Task TheProjectedAverageMergesAPeerEstimateWithThePlateHeld(PhoenixPlate heldPlate,
        double expected)
    {
        var ctx = new PageContext().WithPhoenix2Chart(out var chart, ChartType.Single, 22)
            .WithPhoenix2Score(chart, 985_708, plate: heldPlate);
        ctx.WithPeerProjection(chart, 991_632, 2);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        Assert.Equal(TargetSource.Peers, page.Targets.Single(t => t.ChartId == chart).Source);
        var rail = Assert.Single(page.Rails!);
        Assert.Equal(expected, rail.ProjectedAverage!.Value * 50, 2);
    }

    [Fact]
    public async Task TheProjectedAverageReadsAnUnheldPeerChartAtTheCurvesPlate()
    {
        var ctx = new PageContext().WithPhoenix2Chart(out var chart, ChartType.Single, 22);
        ctx.WithPeerProjection(chart, 991_632, 366);
        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        var atTheCurve = scoring.GetScore(ChartType.Single, 22, 991_632,
            ScoringConfiguration.ExpectedPlateForScore(991_632));
        Assert.NotEqual(scoring.GetScore(ChartType.Single, 22, 991_632, PhoenixPlate.RoughGame), atTheCurve);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);
        Assert.Equal(atTheCurve, rail.ProjectedAverage!.Value * 50, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-009")]
    [Trait("Verifies", "PMBP1-010")]
    public async Task ABrokenRunHereDoesNotCountAsHavingScoredTheChart()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000);
        var broke = ctx.FirstPhoenixChart();
        ctx.WithPhoenix2Score(broke, 900_000, true);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);
        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId),
            CancellationToken.None);

        Assert.Equal(page.Targets.Max(t => t.Gain), page.Targets.Single(t => t.ChartId == broke).Gain);
        Assert.Equal(0, carry.ScoredHere);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-007")]
    public async Task TheCarryoverCountsWhatYouHaveNotScoredHereYet()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 22, 55, 985_000);

        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(0, carry.ScoredHere);
        Assert.Equal(50, carry.NotYetScored);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-002")]
    public async Task PhoenixHasNoTitleRailsBecauseItHasNoPumbilityLadders()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Empty(page.Rails!);
        Assert.Null(page.Totals);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-003")]
    [Trait("Verifies", "PMBBRK-004")]
    public async Task TheAskIsTheNextRungSpreadOverAFullPool()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);
        Assert.NotNull(rail.NextThreshold);
        Assert.Equal(rail.NextThreshold!.Value / 50.0, rail.Ask, 6);
        Assert.Equal(rail.Value / 50.0, rail.Average, 6);
        Assert.InRange(rail.Progress, 0, 1);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-004")]
    public async Task TheAverageIsOverTheChartsYouHoldNotAFullFifty()
    {
        var ctx = new PageContext().WithPool(10, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);
        Assert.Equal(rail.Value / 10.0, rail.Average, 6);
    }

    [Theory]
    [InlineData(null, PumbilityPool.Total)]
    [InlineData(ChartType.Single, PumbilityPool.Singles)]
    [InlineData(ChartType.Double, PumbilityPool.Doubles)]
    [Trait("Verifies", "PMBBRK-002")]
    [Trait("Verifies", "PMBBRK-021")]
    public async Task TheRailFollowsThePoolSelector(ChartType? scope, PumbilityPool expected)
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(
            new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, scope), CancellationToken.None);

        Assert.Equal(expected, Assert.Single(page.Rails!).Pool);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-002")]
    public async Task AnEmptyPoolStillGetsItsRailRatherThanNone()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(
            new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Double),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);
        Assert.Equal(0, rail.Value);
        Assert.Equal(0, rail.Average);
        Assert.Null(rail.Held);
        Assert.NotNull(rail.Next);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-005")]
    public async Task TheAskNamesAChartThatWouldMeetIt()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);

        Assert.Equal(new[] { PhoenixLetterGrade.SSSPlus, PhoenixLetterGrade.AAA, PhoenixLetterGrade.A },
            rail.Examples.Select(e => e.Grade));
        Assert.True(rail.Examples.Select(e => (int)e.Level).SequenceEqual(
            rail.Examples.Select(e => (int)e.Level).OrderBy(l => l)));

        var scoring = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false);
        Assert.All(rail.Examples, e => Assert.True(scoring.GetScore(e.Type, e.Level,
            e.Grade.GetMinimumScoreFor(MixEnum.Phoenix2), PhoenixPlate.RoughGame) >= rail.Ask));
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-004")]
    public async Task TheProjectedPoolSaysWhetherTheSuggestionsCanReachTheRung()
    {
        var ctx = new PageContext().WithPhoenixScores(ChartType.Single, 24, 55, 995_000);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2, ChartType.Single),
            CancellationToken.None);

        var rail = Assert.Single(page.Rails!);
        Assert.Equal(0, rail.Average);
        Assert.NotNull(rail.ProjectedAverage);
        Assert.True(rail.ProjectedAverage!.Value > rail.Average,
            "the suggestions should build a pool better than the empty one they start from");
        Assert.Equal(rail.ProjectedAverage.Value >= rail.Ask, rail.ProjectionReaches);
    }

    [Fact]
    public async Task ThePoolSelectorTotalsComeBackOnTheRecord()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.NotNull(page.Totals);
        Assert.Equal(page.Total, page.Totals!.All);
        Assert.Equal(page.Total, page.Totals.Singles);
        Assert.Equal(0, page.Totals.Doubles);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-007")]
    public async Task OnPhoenixTheBreakdownAttributesNothingToPlates()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix),
            CancellationToken.None);

        Assert.NotNull(page.Breakdown);
        Assert.Equal(0, page.Breakdown!.FromPlate);
        Assert.Equal(0, page.Breakdown.PlateHeadroom);
        Assert.False(page.Breakdown.PlatesCount);
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-006")]
    public async Task TheBreakdownIsTheTotalItSplitsAndTheChartsAreMostOfIt()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.NotNull(page.Breakdown);
        Assert.InRange(page.Breakdown!.Total, page.Total, page.Total + page.Pool.Count);
        Assert.True(page.Breakdown.Level > page.Breakdown.FromScore,
            "the charts should be the larger share of a pool");
        Assert.True(page.Breakdown.FromScore > page.Breakdown.FromPlate,
            "grades should outweigh plates by a wide margin");
    }

    [Fact]
    [Trait("Verifies", "PMBBRK-007")]
    public async Task ThePlateCeilingIsWhatPerfectPlatesOnEveryChartWouldAdd()
    {
        var ctx = new PageContext().WithPool(50, ChartType.Single, 21);

        var page = await ctx.Saga.Handle(new GetPumbilityPageQuery(ctx.UserId, MixEnum.Phoenix2),
            CancellationToken.None);

        Assert.True(page.Breakdown!.PlateHeadroom > 0);
        Assert.InRange(page.Breakdown.ShareOf(page.Breakdown.PlateHeadroom), 0, 0.02);
        Assert.Equal(page.Breakdown.FromPlate + page.Breakdown.PlateHeadroom, page.Breakdown.PlateSpan, 6);
    }

    [Fact]
    [Trait("Verifies", "PMBP1-003")]
    [Trait("Verifies", "PMBP1-004")]
    public async Task AChartWorthNothingTakesNoSlotInTheRepricedPool()
    {
        var ctx = new PageContext()
            .WithPhoenixScores(ChartType.Single, 22, 45, 985_000)
            .WithPhoenixScores(ChartType.Single, 9, 10, 1_000_000);

        var carry = await ctx.Saga.Handle(new ProjectPhoenix2CarryoverQuery(ctx.UserId), CancellationToken.None);

        Assert.Equal(45, carry.Entries.Count);
        Assert.Equal(45, carry.SinglesInPool);
        Assert.Equal(45, carry.Phoenix1SinglesInPool);
        Assert.All(carry.Entries, e => Assert.True(e.Phoenix2Value > 0));
    }

    private sealed class PageContext
    {
        private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly List<Chart> _charts = new();
        private readonly Dictionary<Guid, RecordedPhoenixScore> _myBests = new();
        private readonly HashSet<Guid> _phoenix2Charts = new();
        private readonly Dictionary<Guid, int> _phoenix2Levels = new();
        private readonly Dictionary<Guid, RecordedPhoenixScore> _phoenix2Scores = new();
        private readonly Dictionary<Guid, PhoenixScore> _projected = new();
        private readonly Dictionary<Guid, double> _gains = new();
        private readonly List<RecordedPhoenixScore> _top = new();

        public PageContext()
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IRequest<IEnumerable<Chart>> request, CancellationToken _) =>
                {
                    var mix = ((GetChartsQuery)request).Mix;
                    return mix == MixEnum.Phoenix2
                        ? _charts.Where(c => _phoenix2Charts.Contains(c.Id))
                            .Select(c => _phoenix2Levels.TryGetValue(c.Id, out var level)
                                ? c with { Level = level, Mix = MixEnum.Phoenix2 }
                                : c with { Mix = MixEnum.Phoenix2 })
                            .ToArray()
                        : _charts.ToArray();
                });
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IRequest<IEnumerable<RecordedPhoenixScore>> request, CancellationToken _) =>
                {
                    var q = (GetTop50ForPlayerQuery)request;
                    return _top.Where(t => q.ChartType == null ||
                                           _charts.First(c => c.Id == t.ChartId).Type == q.ChartType);
                });
            Mediator.Setup(m => m.Send(It.IsAny<ProjectPumbilityGainsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => new PumbilityProjection(_projected, _gains,
                    new Dictionary<Guid, TierListCategory>()));

            Scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((MixEnum mix, Guid _, CancellationToken _) =>
                    mix == MixEnum.Phoenix2
                        ? _phoenix2Scores.Values.ToArray()
                        : _myBests.Values.ToArray());

            Saga = new PumbilityPageSaga(Mediator.Object, Scores.Object);
        }

        public Guid UserId { get; } = Guid.NewGuid();
        public Mock<IMediator> Mediator { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public PumbilityPageSaga Saga { get; }

        private Chart AddChart(ChartType type, int level, bool inPhoenix2 = true)
        {
            var chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix,
                new Song($"Song {_charts.Count}", SongType.Arcade, new Uri("https://piu.test/i.png"),
                    TimeSpan.FromMinutes(2), "Artist", 180),
                type, level, MixEnum.Phoenix, null, null);
            _charts.Add(chart);
            if (inPhoenix2) _phoenix2Charts.Add(chart.Id);
            return chart;
        }

        public PageContext WithPool(int count, ChartType type, int level)
        {
            for (var i = 0; i < count; i++)
            {
                var chart = AddChart(type, level);
                var score = new RecordedPhoenixScore(chart.Id, 995_000 - i * 500, PhoenixPlate.MarvelousGame,
                    false, Now.AddDays(-30));
                _top.Add(score);
                _myBests[chart.Id] = score;
            }

            return this;
        }

        public PageContext WithTarget(out Guid chartId, int gain, int projected, int? current = null)
        {
            var chart = AddChart(ChartType.Single, 21);
            chartId = chart.Id;
            _projected[chart.Id] = projected;
            _gains[chart.Id] = gain;
            if (current != null)
                _myBests[chart.Id] = new RecordedPhoenixScore(chart.Id, current.Value,
                    PhoenixPlate.TalentedGame, false, Now.AddDays(-200));
            return this;
        }

        public Guid FirstPhoenixChart() => _myBests.Keys.First();

        public PageContext WithPhoenix2Level(Guid chartId, int level)
        {
            _phoenix2Levels[chartId] = level;
            return this;
        }

        public PageContext WithPhoenix2Score(Guid chartId, int score, bool isBroken = false,
            PhoenixPlate plate = PhoenixPlate.TalentedGame)
        {
            _phoenix2Scores[chartId] = new RecordedPhoenixScore(chartId, score, plate,
                isBroken, Now.AddDays(-10));
            return this;
        }

        public PageContext WithPhoenix2Chart(out Guid chartId, ChartType type, int level)
        {
            chartId = AddChart(type, level).Id;
            return this;
        }

        public PageContext WithPeerProjection(Guid chartId, int projected, double gain)
        {
            _projected[chartId] = projected;
            _gains[chartId] = gain;
            return this;
        }

        public PageContext WithPhoenixScores(ChartType type, int level, int count, int score,
            bool availableInPhoenix2 = true, PhoenixPlate plate = PhoenixPlate.MarvelousGame)
        {
            for (var i = 0; i < count; i++)
            {
                var chart = AddChart(type, level, availableInPhoenix2);
                _myBests[chart.Id] = new RecordedPhoenixScore(chart.Id, score - i * 100,
                    plate, false, Now.AddDays(-60));
            }

            return this;
        }
    }
}
