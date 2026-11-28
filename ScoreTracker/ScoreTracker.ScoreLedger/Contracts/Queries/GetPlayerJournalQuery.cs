using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.ScoreLedger.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayerJournalQuery(
    Guid UserId,
    MixEnum Mix,
    DateTimeOffset? BeforeOccurredAt = null,
    Guid? BeforeChartId = null,
    DateTimeOffset? Since = null,
    int Limit = 100) : IQuery<IReadOnlyList<ScoreJournalEntry>>;
