using System;
using System.Collections.Generic;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class ScoreChangeFoldTests
{
    private static readonly Guid Chart = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "BATCH-004")]
    public void AChartThatBecameAPassIsANewPassEvenIfItWentUpFirst()
    {
        var fold = new ScoreChangeFold();

        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.Upscore, 900000));
        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.NewPass));

        var batch = fold.ToBatch(MixEnum.Phoenix2, null);
        Assert.Equal(new[] { Chart }, batch.NewChartIds);
        Assert.Empty(batch.UpscoredChartIds);
    }

    [Fact]
    [Trait("Verifies", "BATCH-004")]
    public void AnUpscoreAfterANewPassDoesNotTurnItBackIntoAnUpscore()
    {
        var fold = new ScoreChangeFold();

        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.NewPass));
        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.Upscore, 950000));

        var batch = fold.ToBatch(MixEnum.Phoenix2, null);
        Assert.Equal(new[] { Chart }, batch.NewChartIds);
        Assert.Empty(batch.UpscoredChartIds);
    }

    [Fact]
    [Trait("Verifies", "BATCH-004")]
    public void AChartRaisedTwiceReadsAsOneStepFromWhereThePlayerStarted()
    {
        var fold = new ScoreChangeFold();

        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.Upscore, 950000));
        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.Upscore, 960000));

        Assert.Equal(950000, fold.ToBatch(MixEnum.Phoenix2, null).UpscoredChartIds[Chart]);
    }

    [Fact]
    public void SavesThatChangedNothingLeaveTheFoldEmpty()
    {
        var fold = new ScoreChangeFold();

        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.None));
        fold.Add(default(ScoreSaveResult));

        Assert.True(fold.IsEmpty);
    }

    [Fact]
    public void AnOpenBatchFoldsInBeforeTheRunsOwnSaves()
    {
        var fold = new ScoreChangeFold();
        var other = Guid.NewGuid();

        fold.Add(new PendingScoreBatch(MixEnum.Phoenix2, new[] { other },
            new Dictionary<Guid, int> { [Chart] = 940000 }));
        fold.Add(new ScoreSaveResult(Chart, ScoreSaveChange.Upscore, 955000));

        var batch = fold.ToBatch(MixEnum.Phoenix2, Guid.Empty);
        Assert.Equal(new[] { other }, batch.NewChartIds);
        Assert.Equal(940000, batch.UpscoredChartIds[Chart]);
    }
}
