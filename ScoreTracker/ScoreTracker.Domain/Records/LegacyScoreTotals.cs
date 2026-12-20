using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record LegacyScoreTotals(
    Guid UserId,
    long NetScore,
    int Scored,
    int Recorded,
    int Passed,
    int TripleS,
    int DoubleS,
    int SingleS,
    int A)
{
    public static LegacyScoreTotals Empty(Guid userId)
    {
        return new LegacyScoreTotals(userId, 0, 0, 0, 0, 0, 0, 0, 0);
    }

    public int CountOf(XXLetterGrade grade)
    {
        return grade switch
        {
            XXLetterGrade.SSS => TripleS,
            XXLetterGrade.SS => DoubleS,
            XXLetterGrade.S => SingleS,
            XXLetterGrade.A => A,
            _ => 0
        };
    }
}
