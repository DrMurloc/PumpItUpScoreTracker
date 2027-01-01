namespace ScoreTracker.Operations.Contracts;

public sealed record ToolLossRecord(Guid Id, string Name, IReadOnlyList<LossDayRecord> Days)
{
    public const int AWeek = 7;

    public string Key => $"tool:{Id}";

    public (int Sent, int Lost) WeekUntil(DateOnly day)
    {
        var week = Days.Where(each => each.Day <= day && each.Day > day.AddDays(-AWeek)).ToArray();
        return (week.Sum(each => each.Sent), week.Sum(each => each.Lost));
    }
}

[ExcludeFromCodeCoverage]
public sealed record LossDayRecord(DateOnly Day, int Sent, int Lost);
