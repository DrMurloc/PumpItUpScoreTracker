using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

public sealed record RiseSlide(int PassedCharts, int PerfectGames, ScoreOnRise Hardest)
{
    private const int EnoughToCompare = 5;

    public BothWays? PlayedBothWays { get; init; }

    public int TopScores { get; init; }

    public IReadOnlyList<TopScore> HardestTopScores { get; init; } = Array.Empty<TopScore>();

    public bool PassedChartsAreToldElsewhere { get; init; }

    public IEnumerable<MixEnum> MixesOfItsCharts()
    {
        return HardestTopScores.Select(top => top.Score.Mode).Append(Hardest.Mode)
            .Concat(PlayedBothWays == null ? [] : [MixEnum.Phoenix2, MixEnum.Phoenix]);
    }

    public BothWays? HandsAgainstFeet()
    {
        return PlayedBothWays is { Charts: >= EnoughToCompare } ? PlayedBothWays : null;
    }
}

[ExcludeFromCodeCoverage]
public sealed record ScoreOnRise(Guid ChartId, MixEnum Mode, int Score);

[ExcludeFromCodeCoverage]
public sealed record TopScore(ScoreOnRise Score, int Others);

public sealed record BothWays(int Charts, int FeetWon, int HandsWon, IReadOnlyList<FeetAndHands> WidestForTheFeet,
    IReadOnlyList<FeetAndHands> WidestForTheHands)
{
    public int Ties()
    {
        return Charts - FeetWon - HandsWon;
    }
}

[ExcludeFromCodeCoverage]
public sealed record FeetAndHands(Guid ChartId, int Feet, int Hands);
