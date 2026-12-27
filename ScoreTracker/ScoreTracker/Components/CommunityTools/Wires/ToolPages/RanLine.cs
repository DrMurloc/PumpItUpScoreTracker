using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record RanLine(Guid Id, IconName Icon, string Words, DateTimeOffset At)
{
    public int? StatusCode { get; init; }

    public bool IsBad { get; init; }
}
