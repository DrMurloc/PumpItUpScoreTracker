using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.Review;

public sealed class ReviewLists
{
    public ReviewLists(IEnumerable<ToolRecord> tools, IEnumerable<ToolMakerBanRecord> bans)
    {
        var bannedAt = bans.ToDictionary(ban => ban.UserId, ban => (DateTimeOffset?)ban.BannedAt);
        All = tools.Select(tool => new ReviewedTool(tool, bannedAt.GetValueOrDefault(tool.OwnerUserId)))
            .OrderByDescending(each => each.Tool.ConnectedPlayers).ThenBy(each => each.Tool.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        Waiting = All.Where(each => each.Tool.Visibility == ToolVisibility.PendingApproval).OrderBy(each => each.Tool.CreatedAt).ToArray();
    }

    public IReadOnlyList<ReviewedTool> All { get; }

    public IReadOnlyList<ReviewedTool> Waiting { get; }

    public IReadOnlyList<ReviewedTool> ReadWhoConnected => [.. With(LineKind.Careful), .. With(LineKind.Picked)];

    public IReadOnlyList<ReviewedTool> ReadWhoeverShares => With(LineKind.Shared);

    public IReadOnlyList<ReviewedTool> ReadNobody => With(null);

    private ReviewedTool[] With(LineKind? line) => All.Where(each => each.Line == line).ToArray();
}
