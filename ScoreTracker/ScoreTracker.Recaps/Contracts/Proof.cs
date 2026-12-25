using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public abstract record Proof;

[ExcludeFromCodeCoverage]
public abstract record PlainProof : Proof
{
    public MixEnum Mix { get; init; } = MixEnum.Phoenix2;

    public sealed record PlaceInTheWorld(int Place, Guid ChartId) : PlainProof;

    public sealed record HardestPass(Guid ChartId, int Score) : PlainProof;

    public sealed record BestScore(int Score, Guid ChartId) : PlainProof;

    public sealed record AheadOf(int People, Guid ChartId) : PlainProof;

    public sealed record PerfectGame(Guid ChartId) : PlainProof;

    public sealed record PerfectGames(int Charts) : PlainProof;

    public sealed record TopScoresOnRise(int Charts) : PlainProof;

    public sealed record ChartsPassed(int Charts) : PlainProof;

    public sealed record ChartsPassedOnPhoenix(int Charts) : PlainProof;
}
