namespace ScoreTracker.Operations.Contracts;

public abstract record Trouble(bool IsRed);

[ExcludeFromCodeCoverage]
public sealed record OutOfMemory(DateTimeOffset Since, TimeSpan? Slowest, double FailedShare) : Trouble(true);

[ExcludeFromCodeCoverage]
public sealed record SlowDatabase(bool IsRed, SiteHourRecord? WorstHour, int TimeoutsInADay, IReadOnlyList<LastRunRecord> Crashes) : Trouble(IsRed);

[ExcludeFromCodeCoverage]
public sealed record SilentPiuGame(DateTimeOffset Since, double FailedShare, TimeSpan Slowest) : Trouble(true);

[ExcludeFromCodeCoverage]
public sealed record CrashedWork(LastRunRecord Last) : Trouble(true);

[ExcludeFromCodeCoverage]
public sealed record SlowPages(TimeSpan Slowest) : Trouble(false);

[ExcludeFromCodeCoverage]
public sealed record LosingTool(ToolLossRecord Tool, double Share) : Trouble(false);
