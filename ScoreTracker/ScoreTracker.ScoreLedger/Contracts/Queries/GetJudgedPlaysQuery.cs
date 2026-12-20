using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetJudgedPlaysQuery(Guid UserId, MixEnum Mix, int Limit = 300)
    : IQuery<IReadOnlyList<ScoreJournalEntry>>;
