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

    private const double MostHitByNobody = .05;

    public PhoenixLetterGrade? StoppedForGrade { get; init; }

    public PhoenixPlate? StoppedForPlate { get; init; }

    public bool HasJudgments => HasADate && Judgements != null;

    public bool IsAStop => IsBroken && IsNonLifebarBreak;

    public bool IsAFail => IsBroken && !IsNonLifebarBreak;

    public bool IsALostRun => IsAFail && !IsWalkOff;

    public bool IsAPerfectGame => !IsBroken && Score == PerfectScore;

    public bool IsARealFail => IsAFail && !NobodyWasOnThePad;

    private bool NobodyWasOnThePad => Judgements is { NoteCount: > 0 } judged
        && judged.Perfects + judged.Greats + judged.Goods <= MostHitByNobody * judged.NoteCount;
}
