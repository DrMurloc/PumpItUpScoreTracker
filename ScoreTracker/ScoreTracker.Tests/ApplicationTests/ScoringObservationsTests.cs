using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using ScoreTracker.OfficialMirror.Infrastructure;
using ScoreTracker.OfficialMirror.Infrastructure.Apis.Dtos;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ScoringObservationsTests
{
    private sealed class CapturingLogger : ILogger
    {
        public CapturingLogger(bool enabled = true) => Enabled = enabled;

        private bool Enabled { get; }

        public List<string> Lines { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => Enabled;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Lines.Add(formatter(state, exception));
    }

    private static PiuGameGetPumbilityResult.Entry Row(ChartType type, int level, PhoenixLetterGrade grade,
        PhoenixPlate plate, double value) =>
        new()
        {
            SongName = "Song",
            ChartType = type,
            Level = DifficultyLevel.From(level),
            Grade = grade,
            Plate = plate,
            Value = value
        };

    [Fact]
    public void PumbilityRowThatMatchesTheShippedTableStillLogsWithItsVerdict()
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObservePumbility(logger, MixEnum.Phoenix2,
            new[] { Row(ChartType.Single, 22, PhoenixLetterGrade.AA, PhoenixPlate.MarvelousGame, 334.67) });

        var line = Assert.Single(logger.Lines);
        Assert.Contains("verdict match", line);
        Assert.Contains("MG Single", line);
    }

    [Fact]
    public void PumbilityRowNamesTheImpliedPlateBonusWhenOursIsWrong()
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObservePumbility(logger, MixEnum.Phoenix2,
            new[] { Row(ChartType.Double, 20, PhoenixLetterGrade.SSSPlus, PhoenixPlate.ExtremeGame, 349.60) });

        var line = Assert.Single(logger.Lines);
        Assert.Contains("verdict MISMATCH", line);
        Assert.Contains("implied plate bonus 0.0200", line);
        Assert.Contains("ship 0.012", line);
    }

    [Theory]
    [InlineData(20, PhoenixPlate.ExtremeGame, 355.79)]
    [InlineData(19, PhoenixPlate.UltimateGame, 348.91)]
    public void SinglesPlateRowsThatUsedToMispriceNowReconcile(int level, PhoenixPlate plate, double official)
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObservePumbility(logger, MixEnum.Phoenix2,
            new[] { Row(ChartType.Single, level, PhoenixLetterGrade.SSSPlus, plate, official) });

        var line = Assert.Single(logger.Lines);
        Assert.Contains("verdict match", line);
    }

    [Fact]
    public void PumbilityRowsPricedAtZeroAreSkipped()
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObservePumbility(logger, MixEnum.Phoenix2,
            new[] { Row(ChartType.Single, 9, PhoenixLetterGrade.SSSPlus, PhoenixPlate.UltimateGame, 0) });

        Assert.Empty(logger.Lines);
    }

    [Fact]
    public void NothingIsFormattedWhenTheLevelIsSwitchedOff()
    {
        var logger = new CapturingLogger(enabled: false);

        ScoringObservations.ObservePumbility(logger, MixEnum.Phoenix2,
            new[] { Row(ChartType.Single, 20, PhoenixLetterGrade.SSSPlus, PhoenixPlate.ExtremeGame, 355.79) });
        ScoringObservations.ObserveGrades(logger, MixEnum.Phoenix2, new[]
        {
            new PiuGameGetRecentScoresResult
            {
                SongName = "Song", Level = DifficultyLevel.From(21), ChartType = ChartType.Single,
                Score = PhoenixScore.From(448852), Grade = PhoenixLetterGrade.F, IsBroken = true
            }
        });

        Assert.Empty(logger.Lines);
    }

    [Fact]
    public void BrokenLowScoreIsObservedOnPhoenix2BecauseThatIsWhereTheFloorsAreGuesses()
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObserveGrades(logger, MixEnum.Phoenix2, new[]
        {
            new PiuGameGetRecentScoresResult
            {
                SongName = "Song", Level = DifficultyLevel.From(21), ChartType = ChartType.Single,
                Score = PhoenixScore.From(448852), Grade = PhoenixLetterGrade.F, IsBroken = true
            }
        });

        var line = Assert.Single(logger.Lines);
        Assert.Contains("LowBandGrade", line);
        Assert.Contains("448852", line);
        Assert.Contains("broken=True", line);
    }

    [Fact]
    public void AnAgreeingScoreAboveTheUnverifiedBandIsNotWorthALine()
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObserveGrades(logger, MixEnum.Phoenix2, new[]
        {
            new PiuGameGetRecentScoresResult
            {
                SongName = "Song", Level = DifficultyLevel.From(21), ChartType = ChartType.Single,
                Score = PhoenixScore.From(930000), Grade = PhoenixLetterGrade.AA, IsBroken = false
            }
        });

        Assert.Empty(logger.Lines);
    }

    [Fact]
    public void AGradeThatContradictsOurTableIsReportedEvenAboveTheUnverifiedBand()
    {
        var logger = new CapturingLogger();

        ScoringObservations.ObserveGrades(logger, MixEnum.Phoenix2, new[]
        {
            new PiuGameGetRecentScoresResult
            {
                SongName = "Song", Level = DifficultyLevel.From(21), ChartType = ChartType.Single,
                Score = PhoenixScore.From(930000), Grade = PhoenixLetterGrade.APlus, IsBroken = false
            }
        });

        var line = Assert.Single(logger.Lines);
        Assert.Contains("GradeDisagreement", line);
        Assert.Contains("MISMATCH", line);
    }
}
