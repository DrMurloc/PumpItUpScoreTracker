using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetHardmodePageQuery(Guid UserId, MixEnum Mix, ChartType? Pool = null)
    : IQuery<HardmodePageRecord>;
