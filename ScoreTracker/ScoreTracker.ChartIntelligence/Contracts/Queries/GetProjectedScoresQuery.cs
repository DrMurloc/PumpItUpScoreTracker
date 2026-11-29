using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartIntelligence.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetProjectedScoresQuery(ChartType ChartType, DifficultyLevel Level, MixEnum Mix,
    Guid? UserId = null) : IQuery<IReadOnlyDictionary<Guid, PhoenixScore>>;
