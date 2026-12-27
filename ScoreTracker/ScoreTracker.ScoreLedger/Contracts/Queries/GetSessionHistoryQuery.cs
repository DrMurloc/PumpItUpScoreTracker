using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetSessionHistoryQuery(Guid UserId, MixEnum Mix) : IQuery<SessionHistory>;
