using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerProfileQuery(Guid UserId, MixEnum Mix) : IQuery<PlayerProfileRecord?>;
