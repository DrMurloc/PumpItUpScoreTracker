namespace ScoreTracker.Operations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record SiteStartRecord(DateTimeOffset At, string Commit, bool IsDeploy);
