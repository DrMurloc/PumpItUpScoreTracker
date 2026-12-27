using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;

namespace ScoreTracker.CommunityTools.Application;

internal static class ToolRecords
{
    public static ToolRecord Of(Tool tool, string ownerName, DiscordLinkRecord? discord, int connectedPlayers,
        bool hasKeys, string? outboundHeaderName, bool hasOutboundHeaderValue, bool hasVerificationSecret)
    {
        return new ToolRecord(tool.Id, tool.OwnerUserId, ownerName,
            tool.Name.ToString(), tool.Description,
            tool.Url?.ToString(), tool.Visibility, tool.AcceptsAllToolsShare, tool.WebhookMode,
            tool.WebhookUrl?.ToString(), tool.Mixes.ToArray(),
            connectedPlayers,
            tool.CreatedAt, tool.ApprovedAt, tool.RejectionReason, tool.WebhookUrlVerifiedAt,
            outboundHeaderName, hasOutboundHeaderValue,
            hasVerificationSecret,
            tool.RepositoryUrl?.ToString(), tool.RepositoryOwner, tool.AgreedToRulesAt,
            tool.CanTakePlayers(discord is not null),
            discord?.DiscordId, discord?.Handle, tool.Kind,
            hasKeys, tool.WebhookMode != WebhookMode.None);
    }
}
