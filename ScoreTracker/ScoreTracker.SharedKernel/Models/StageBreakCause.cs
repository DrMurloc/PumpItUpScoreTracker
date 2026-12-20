using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.SharedKernel.Models;

[ExcludeFromCodeCoverage]
public readonly record struct StageBreakCause(
    bool IsNonLifebarBreak,
    PhoenixPlate? PassPlate,
    PhoenixLetterGrade? PassGrade,
    bool IsWalkOff = false)
{
    public static readonly StageBreakCause Unattributed = new(false, null, null);

    public static readonly StageBreakCause WalkedOff = new(false, null, null, true);

    public bool IsNamed => PassPlate != null || PassGrade != null;
}
