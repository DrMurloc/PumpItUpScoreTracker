namespace ScoreTracker.Operations.Infrastructure.Entities;

internal sealed class SiteStartEntity
{
    public int Id { get; set; }

    public DateTimeOffset At { get; set; }

    public string Commit { get; set; } = string.Empty;
}
