namespace ScoreTracker.Operations.Infrastructure.Entities;

internal sealed class PutAwayIssueEntity
{
    public string Key { get; set; } = "";

    public DateTimeOffset At { get; set; }

    public double Amount { get; set; }
}
