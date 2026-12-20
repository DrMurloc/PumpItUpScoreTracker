using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetHardmodeStandingQuery(MixEnum Mix, Guid ViewerId) : IQuery<HardmodeStandingRecord>;
