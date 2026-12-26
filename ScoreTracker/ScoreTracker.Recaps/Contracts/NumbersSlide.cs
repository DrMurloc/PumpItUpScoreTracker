using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

public sealed record NumbersSlide(IReadOnlyList<MixInNumbers> Mixes, bool IsOnKeyboard)
{
    public int? PercentOfPlayersWithFewerSteps { get; init; }

    public JudgedPlays? Judged { get; init; }

    public LongestCombo? LongestCombo { get; init; }

    public int Passes { get; init; }

    public IReadOnlyDictionary<PhoenixLetterGrade, int> Grades { get; init; } = new Dictionary<PhoenixLetterGrade, int>();

    public MixEnum PlatesOf { get; init; } = MixEnum.Phoenix2;

    public IReadOnlyDictionary<PhoenixPlate, int> Plates { get; init; } = new Dictionary<PhoenixPlate, int>();

    public TimeInNumbers? Time { get; init; }

    public IReadOnlyDictionary<ChartType, IReadOnlyDictionary<int, int>> Levels { get; init; } =
        new Dictionary<ChartType, IReadOnlyDictionary<int, int>>();

    public int CoOps { get; init; }

    public int Songs { get; init; }

    public int Charts { get; init; }

    public int Artists { get; init; }

    public int StepArtists { get; init; }

    public int PerfectGames { get; init; }

    public int WithoutABadOrAMiss { get; init; }

    public long Points { get; init; }

    public int Plays()
    {
        return Mixes.Sum(mix => mix.Plays);
    }

    public int Steps()
    {
        return Mixes.Sum(mix => mix.Steps);
    }

    public int Minutes()
    {
        return Mixes.Sum(mix => mix.Minutes);
    }

    public int Fails()
    {
        return Plays() - Passes;
    }

    public int? AverageScore()
    {
        return Grades.Values.Sum() is > 0 and var scored ? (int)(Points / scored) : null;
    }

    public double? AverageLevel()
    {
        var levels = Levels.Values.SelectMany(type => type).ToArray();
        return levels.Length > 0 ? levels.Sum(level => (double)level.Key * level.Value) / levels.Sum(level => level.Value) : null;
    }
}

[ExcludeFromCodeCoverage]
public sealed record MixInNumbers(MixEnum Mix, int Plays, int Steps, int Minutes);

public sealed record JudgedPlays(int Plays, int Perfects, int Greats, int Goods, int Bads, int Misses)
{
    public int Steps()
    {
        return Perfects + Greats + Goods + Bads + Misses;
    }
}

[ExcludeFromCodeCoverage]
public sealed record LongestCombo(int Combo, MixEnum Mix, Guid ChartId);

[ExcludeFromCodeCoverage]
public sealed record TimeInNumbers(int Plays, int Sessions)
{
    public int? Days { get; init; }

    public int? MinutesAtTheArcade { get; init; }

    public SessionInNumbers? LongestSession { get; init; }

    public DayInNumbers? DayWithTheMostSteps { get; init; }

    public IReadOnlyList<MonthInNumbers> Months { get; init; } = Array.Empty<MonthInNumbers>();
}

[ExcludeFromCodeCoverage]
public sealed record SessionInNumbers(int Minutes, int Plays, int Steps);

[ExcludeFromCodeCoverage]
public sealed record DayInNumbers(DateOnly Day, int Steps);

[ExcludeFromCodeCoverage]
public sealed record MonthInNumbers(int Month, int Plays);
