using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMoMSeasonPageQuery(MixEnum Mix, Guid? SeasonId = null, Guid? ViewerId = null)
    : IQuery<MoMSeasonPage?>;
