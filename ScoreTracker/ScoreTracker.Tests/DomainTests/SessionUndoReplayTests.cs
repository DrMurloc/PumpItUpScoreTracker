using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class SessionUndoReplayTests
{
    private static readonly Guid Chart = Guid.NewGuid();
    private static readonly DateTimeOffset Start = new(2026, 8, 2, 18, 0, 0, TimeSpan.Zero);

    private static ScoreJournalEntry Play(int minutesIn, int score, bool isBroken = false,
        string source = ScoreJournalEntry.OfficialImportSource, PhoenixPlate? plate = null)
    {
        return new ScoreJournalEntry(Start.AddMinutes(minutesIn), source, Guid.NewGuid(), Chart,
            (PhoenixScore)score, plate, isBroken, MixEnum.Phoenix);
    }

    private static ScoreJournalEntry StageBreak(int minutesIn)
    {
        return new ScoreJournalEntry(Start.AddMinutes(minutesIn), ScoreJournalEntry.OfficialImportSource,
            Guid.NewGuid(), Chart, null, null, true, MixEnum.Phoenix, IsBest: false, IsStageBroken: true);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void NothingSurvivingMeansTheRecordGoesEntirely()
    {
        Assert.Null(SessionUndoReplay.BestOf(Array.Empty<ScoreJournalEntry>()));
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void AStageBreakIsNeverCrownedEvenAsTheOnlySurvivor()
    {
        Assert.Null(SessionUndoReplay.BestOf(new[] { StageBreak(0), StageBreak(5) }));

        var best = SessionUndoReplay.BestOf(new[] { StageBreak(0), Play(10, 900_000, isBroken: true), StageBreak(20) });
        Assert.Equal((PhoenixScore)900_000, best!.Score);
        Assert.False(best.IsStageBroken);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void TheBestSurvivingPlayBecomesTheRecord()
    {
        var best = SessionUndoReplay.BestOf(new[] { Play(0, 900_000), Play(10, 940_000), Play(20, 920_000) });

        Assert.Equal((PhoenixScore)940_000, best!.Score);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void ALaterSessionsPlayKeepsItsScore()
    {
        var best = SessionUndoReplay.BestOf(new[] { Play(0, 900_000), Play(500, 985_000) });

        Assert.Equal((PhoenixScore)985_000, best!.Score);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void OrderOfArrivalDoesNotChangeTheOutcome()
    {
        var plays = new[] { Play(0, 900_000), Play(10, 940_000), Play(20, 920_000) };

        var forwards = SessionUndoReplay.BestOf(plays);
        var backwards = SessionUndoReplay.BestOf(plays.Reverse());

        Assert.Equal(forwards!.Score, backwards!.Score);
        Assert.Equal(forwards.OccurredAt, backwards.OccurredAt);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void APassOutranksAHigherBreak()
    {
        var best = SessionUndoReplay.BestOf(new[]
        {
            Play(0, 850_000),
            Play(10, 990_000, isBroken: true)
        });

        Assert.False(best!.IsBroken);
        Assert.Equal((PhoenixScore)850_000, best.Score);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void AManualCorrectionDownwardIsNotUndoneByTheReplay()
    {
        var best = SessionUndoReplay.BestOf(new[]
        {
            Play(0, 980_000),
            Play(10, 700_000, source: ScoreJournalEntry.ManualSource)
        });

        Assert.Equal((PhoenixScore)700_000, best!.Score);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void AnImportCannotLowerARecordTheWayAManualEntryCan()
    {
        var best = SessionUndoReplay.BestOf(new[]
        {
            Play(0, 980_000),
            Play(10, 700_000)
        });

        Assert.Equal((PhoenixScore)980_000, best!.Score);
    }

    [Fact]
    [Trait("Verifies", "UNDO-010")]
    public void ANonBestObservationStillCountsWhenEverythingAboveItIsGone()
    {
        var observation = Play(5, 910_000) with { IsBest = false };

        var best = SessionUndoReplay.BestOf(new List<ScoreJournalEntry> { observation });

        Assert.Equal((PhoenixScore)910_000, best!.Score);
    }
}
