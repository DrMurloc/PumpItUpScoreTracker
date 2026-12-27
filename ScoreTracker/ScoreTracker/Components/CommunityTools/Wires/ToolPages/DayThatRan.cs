namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record DayThatRan(DateOnly Day, bool IsWhole)
{
    public IReadOnlyDictionary<string, int> Calls { get; init; } = new Dictionary<string, int>();

    public int TurnedAway { get; init; }

    public int Delivered { get; init; }

    public int Failed { get; init; }

    public int Clicks { get; init; }
}
