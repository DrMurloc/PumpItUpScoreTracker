using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMixesWithScoresQuery(Guid UserId) : IQuery<IReadOnlyList<MixScoreCount>>;
