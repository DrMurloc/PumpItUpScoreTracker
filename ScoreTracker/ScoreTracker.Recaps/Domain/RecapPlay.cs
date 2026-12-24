using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain;

internal sealed record RecapPlay(
    Chart Chart,
    DateTimeOffset At,
    bool HasADate,
    int? Score,
    PhoenixPlate? Plate,
    bool IsBroken,
    bool IsStageBroken,
    bool IsWalkOff,
    bool IsNonLifebarBreak,
    JudgementCounts? Judgements)
{
    public const int PerfectScore = 1_000_000;

    public bool HasJudgments => HasADate && Judgements != null;

    public bool IsAStop => IsBroken && IsNonLifebarBreak;

    public bool IsAFail => IsBroken && !IsNonLifebarBreak;

    public bool IsALostRun => IsAFail && !IsWalkOff;

    public bool IsAPerfectGame => !IsBroken && Score == PerfectScore;
}
