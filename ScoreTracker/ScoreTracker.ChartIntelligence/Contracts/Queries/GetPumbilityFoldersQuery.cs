using ScoreTracker.SharedKernel.Enums;

using ScoreTracker.ChartIntelligence.Contracts;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPumbilityFoldersQuery(bool Personalized = false, Guid? UserId = null,
    MixEnum Mix = MixEnum.Phoenix) : IQuery<IReadOnlyList<PumbilityFolderRecord>>
{
}
