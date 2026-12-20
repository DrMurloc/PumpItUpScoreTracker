using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetHardmodeBoardQuery(MixEnum Mix, ChartType? Pool = null, Guid? ViewerId = null)
    : IQuery<HardmodeBoardRecord>;
