using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record UserLegacyScore(Guid UserId, Guid ChartId, Name UserName,
    XXLetterGrade LetterGrade, int? Score, bool IsBroken, bool IsPublic = true,
    DateTimeOffset? RecordedAt = null)
{
}
