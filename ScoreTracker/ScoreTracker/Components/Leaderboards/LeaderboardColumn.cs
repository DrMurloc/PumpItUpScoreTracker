using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Components.Leaderboards;

public sealed record LeaderboardColumn(string Head, RenderFragment<LeaderboardLine> Cell)
{
    public const string Unknown = "—";

    public bool IsText { get; init; }

    public bool IsLeftOutWhenNarrow { get; init; }

    public string Width { get; init; } = "1fr";

    public static LeaderboardColumn Figure(string head, Func<LeaderboardLine, string?> figure)
    {
        return new LeaderboardColumn(head, line => builder => builder.AddContent(0, figure(line) ?? Unknown));
    }
}
