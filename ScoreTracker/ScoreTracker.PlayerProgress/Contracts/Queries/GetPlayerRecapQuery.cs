using ScoreTracker.PlayerProgress.Contracts.Recap;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerRecapQuery(Guid UserId, MixEnum Mix = MixEnum.Phoenix) : IQuery<PlayerRecap?>;
