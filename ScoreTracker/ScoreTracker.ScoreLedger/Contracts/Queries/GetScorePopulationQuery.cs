using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetScorePopulationQuery(MixEnum Mix) : IQuery<IReadOnlyList<LevelScorePopulation>?>;
