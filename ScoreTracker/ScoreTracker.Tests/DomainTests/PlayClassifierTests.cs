using System;
using System.Collections.Generic;
using System.Linq;
using ScoreTracker.Domain.Records;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.DomainTests;

public sealed class PlayClassifierTests
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly Guid Chart = Guid.NewGuid();

    private static PlayBuilder Play(int minute)
    {
        return new PlayBuilder().On(Chart).At(Evening.AddMinutes(minute));
    }

    private static PlayBuilder Record(int minute, int score)
    {
        return Play(minute).Scoring(score).AsTheRecord();
    }

    private static RecentSessionsPage.ScoreEventRecord[] Classify(params ScoreJournalEntry[] plays)
    {
        return Classify(new HashSet<Guid>(), plays);
    }

    private static RecentSessionsPage.ScoreEventRecord[] Classify(IReadOnlySet<Guid> passedOnOtherMixes,
        params ScoreJournalEntry[] plays)
    {
        return PlayClassifier.Classify(plays, passedOnOtherMixes).OrderBy(play => play.OccurredAt).ToArray();
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public void EachPlayIsToldByTheRecordsBeforeIt()
    {
        var told = Classify(Record(5, 960_000), Record(1, 940_000).Broken(), Record(2, 900_000),
            Play(3).Scoring(890_000), Play(4).StageBroken(), Record(6, 955_000));

        Assert.Equal(new[]
        {
            (ScoreEventClassification.Break, (int?)null), (ScoreEventClassification.NewPass, null),
            (ScoreEventClassification.Played, 900_000), (ScoreEventClassification.Played, 900_000),
            (ScoreEventClassification.Upscore, 900_000), (ScoreEventClassification.Played, 960_000)
        }, told.Select(play => (play.Classification, play.PreviousBest)));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public void ABetterPlateOnTheSameScoreIsABetterScore()
    {
        var told = Classify(Record(1, 950_000).WithPlate(PhoenixPlate.FairGame),
            Record(2, 950_000).WithPlate(PhoenixPlate.SuperbGame), Record(3, 950_000).WithPlate(PhoenixPlate.FairGame));

        Assert.Equal(
            new[] { ScoreEventClassification.NewPass, ScoreEventClassification.Upscore, ScoreEventClassification.Played },
            told.Select(play => play.Classification));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    public void OnlyANewPassSaysTheChartWasPassedOnAnotherMix()
    {
        var told = Classify(new HashSet<Guid> { Chart }, Record(1, 900_000).Broken(), Record(2, 930_000),
            Record(3, 940_000));

        Assert.Equal(new[] { false, true, false }, told.Select(play => play.IsReclear));
        Assert.False(Classify(Record(2, 930_000)).Single().IsReclear);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-012")]
    public void APlaysNumberCountsEveryPlayOfItsChart()
    {
        var told = Classify(Play(1).StageBroken(), Record(2, 900_000).Broken(), Play(3).Scoring(880_000),
            Play(2).On(Guid.NewGuid()), Record(4, 930_000));

        Assert.Equal(new[] { 1, 2, 3, 4 },
            told.Where(play => play.ChartId == Chart).Select(play => play.PlayNumber));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-011")]
    [Trait("Verifies", "HISTORY-012")]
    public void OfTwoPlaysAtTheSameMomentNeitherIsEarlier()
    {
        var told = Classify(Record(1, 900_000), Record(2, 930_000), Record(2, 950_000), Record(3, 940_000));

        Assert.Equal(new[] { 1, 3, 3, 4 }, told.Select(play => play.PlayNumber));
        Assert.Equal(new int?[] { null, 900_000, 900_000, 950_000 }, told.Select(play => play.PreviousBest));
    }

    [Fact]
    public void AStageBreakSaysHowFarItGotAndWhatEndedIt()
    {
        var judgements = new JudgementCounts(244, 5, 2, 1, 110);
        ScoreJournalEntry stopped = Play(1).StageBroken().Judged(judgements);

        var told = Classify(stopped with
        {
            Cause = new StageBreakCause(true, PhoenixPlate.SuperbGame, PhoenixLetterGrade.SSS, false)
        }).Single();

        Assert.True(told is { IsStageBroken: true, IsBroken: true, IsNonLifebarBreak: true, IsWalkOff: false });
        Assert.Equal((362, judgements), (told.JudgedNotes, told.Judgements));
        Assert.Equal((PhoenixPlate.SuperbGame.GetName(), PhoenixLetterGrade.SSS.GetName()),
            (told.PassPlate, told.PassGrade));
    }
}
