using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUnacknowledgedInterruptedImportQuery(Guid UserId) : IQuery<ImportAttemptRecord?>;
