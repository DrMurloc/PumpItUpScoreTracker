using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMoMSeasonsQuery(MixEnum Mix, Guid? ViewerId = null) : IQuery<IReadOnlyList<MoMSeasonListing>>;
