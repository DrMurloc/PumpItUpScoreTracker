using Microsoft.AspNetCore.Components;
using ScoreTracker.Leaderboards.Contracts;

namespace ScoreTracker.Web.Components.Leaderboards;

public sealed record LeaderboardColumn(string Head, RenderFragment<LeaderboardRow> Cell)
{
    public const string Unknown = "—";

    public bool IsText { get; init; }

    public bool IsLeftOutWhenNarrow { get; init; }

    public static LeaderboardColumn Figure(string head, Func<LeaderboardRow, string?> figure)
    {
        return new LeaderboardColumn(head, row => builder => builder.AddContent(0, figure(row) ?? Unknown));
    }
}
