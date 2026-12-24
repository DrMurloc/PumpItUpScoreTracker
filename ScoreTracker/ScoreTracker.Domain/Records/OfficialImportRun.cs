namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record OfficialImportRun(Guid UserId, DateTimeOffset StartedAt);
