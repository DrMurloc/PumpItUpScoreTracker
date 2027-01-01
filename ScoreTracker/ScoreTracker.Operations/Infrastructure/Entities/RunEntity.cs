namespace ScoreTracker.Operations.Infrastructure.Entities;

internal sealed class RunEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public DateTimeOffset BeganAt { get; set; }

    public DateTimeOffset? EndedAt { get; set; }

    public string? Outcome { get; set; }

    public int Times { get; set; }

    public long? LongestMs { get; set; }

    public string? ErrorsJson { get; set; }

    public int MoreCrashes { get; set; }

    public int MoreWentOn { get; set; }

    public DateTimeOffset? HiddenAt { get; set; }
}
