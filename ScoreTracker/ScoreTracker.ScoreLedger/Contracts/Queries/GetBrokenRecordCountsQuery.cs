using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetBrokenRecordCountsQuery(Guid UserId) : IQuery<IReadOnlyList<BrokenRecordCount>>;
