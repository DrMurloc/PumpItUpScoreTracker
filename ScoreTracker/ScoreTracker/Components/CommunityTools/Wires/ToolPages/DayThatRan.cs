namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record DayThatRan(DateOnly Day, bool IsWhole)
{
    public IReadOnlyDictionary<string, int> Calls { get; init; } = new Dictionary<string, int>();

    public int TurnedAway { get; init; }

    public int Delivered { get; init; }

    public int Failed { get; init; }

    public int Clicks { get; init; }

    public bool HoldsNothing => Calls.Count + TurnedAway + Delivered + Failed + Clicks == 0;

    public static DayThatRan Together(IReadOnlyList<DayThatRan> days) => new(days[^1].Day, true)
    {
        Calls = days.SelectMany(day => day.Calls).GroupBy(key => key.Key).ToDictionary(key => key.Key, key => key.Sum(day => day.Value)),
        TurnedAway = days.Sum(day => day.TurnedAway),
        Delivered = days.Sum(day => day.Delivered),
        Failed = days.Sum(day => day.Failed),
        Clicks = days.Sum(day => day.Clicks)
    };
}
