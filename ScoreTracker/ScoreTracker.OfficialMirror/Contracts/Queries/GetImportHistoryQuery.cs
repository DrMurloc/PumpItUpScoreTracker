using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetImportHistoryQuery(Guid UserId, int Take = 10)
    : IQuery<IReadOnlyList<ImportAttemptRecord>>;
