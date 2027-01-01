namespace ScoreTracker.CommunityTools.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ToolHealthRecord(Guid Id, string Name, ToolVisibility Visibility, WebhookMode Mode, int Players, IReadOnlyList<ToolDayRecord> Days);

[ExcludeFromCodeCoverage]
public sealed record ToolDayRecord(DateOnly Day, int Sent, int Lost, int TimedOut, int Calls, TimeSpan? Slowest);
