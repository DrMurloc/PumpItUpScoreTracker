using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.Review;

public sealed record ReviewedTool(ToolRecord Tool, DateTimeOffset? BannedAt)
{
    public bool IsMakerBanned => BannedAt != null;

    public bool IsOnlyASite => Tool.Kind == ToolKind.ListingOnly;

    public bool WantsTheSession => Tool.WebhookMode == WebhookMode.PiuGameSession;

    public bool WaitsForDiscord => !Tool.CanTakePlayers && !IsOnlyASite && !IsMakerBanned;

    public LineKind? Line => IsMakerBanned || Tool is { ConnectedPlayers: 0, CanTakePlayers: false } ? null
        : WantsTheSession ? LineKind.Careful
        : IsOnlyASite ? null
        : Tool is { CanTakePlayers: true, AcceptsAllToolsShare: true } ? LineKind.Shared
        : Tool.ConnectedPlayers > 0 ? LineKind.Picked
        : null;
}
