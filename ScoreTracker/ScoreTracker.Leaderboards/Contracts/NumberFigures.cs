namespace ScoreTracker.Leaderboards.Contracts;

[ExcludeFromCodeCoverage]
public sealed record NumberFigures
{
    public double ArrowsPressed { get; init; }

    public double Steps { get; init; }

    public double Perfects { get; init; }

    public double PerfectsShare { get; init; }

    public double Bads { get; init; }

    public double BadsPerPlay { get; init; }

    public double Misses { get; init; }

    public double MissesPerPlay { get; init; }

    public TimeSpan TimePlayed { get; init; }

    public TimeSpan TimePerDay { get; init; }

    public int Plays { get; init; }

    public double PlaysPerDay { get; init; }

    public int PlaysWithJudgments { get; init; }

    public int PlaysWithoutJudgments { get; init; }

    public double ArrowsWithoutJudgments { get; init; }

    public int FullImports { get; init; }

    public int DaysPlayed { get; init; }

    public int StageBreaks { get; init; }

    public double StageBreaksShare { get; init; }

    public int RoughGames { get; init; }

    public double RoughGamesShare { get; init; }

    public int MostTries { get; init; }

    public Guid? MostTriesChartId { get; init; }

    public int LongestStreak { get; init; }

    public int StreakLowestLevel { get; init; }

    public int StreakHighestLevel { get; init; }

    public int PerfectGames { get; init; }

    public int FullCombos { get; init; }
}
