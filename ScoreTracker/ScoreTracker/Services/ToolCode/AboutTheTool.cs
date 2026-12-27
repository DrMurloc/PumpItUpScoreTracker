using ScoreTracker.CommunityTools.Contracts;

namespace ScoreTracker.Web.Services.ToolCode;

public sealed record AboutTheTool(string Name, int Players, bool TakesEverybody, WebhookMode Mode, CodeValues Values)
{
    private const UriComponents WithoutUserQueryOrFragment = UriComponents.SchemeAndServer | UriComponents.Path;

    public string? SendsTo { get; private init; }

    public bool IsVerified { get; private init; }

    public bool ChecksAHeader { get; private init; }

    public IReadOnlyList<string> Mixes { get; private init; } = [];

    public IReadOnlyList<NamedKey> Keys { get; private init; } = [];

    public DateTimeOffset AsOf { get; private init; }

    public static AboutTheTool Of(ToolRecord tool, IReadOnlyList<ApiKeyRecord> keys, string site, DateTimeOffset now) =>
        new(tool.Name, tool.ConnectedPlayers, tool.AcceptsAllToolsShare, tool.WebhookMode, CodeValues.Of(tool, keys, site))
        {
            SendsTo = tool.WebhookUrl == null ? null : new Uri(tool.WebhookUrl).GetComponents(WithoutUserQueryOrFragment, UriFormat.UriEscaped),
            IsVerified = tool.WebhookUrlVerifiedAt != null,
            ChecksAHeader = tool.HasOutboundHeaderValue,
            Mixes = tool.Mixes.Select(mix => mix.ToString()).ToArray(),
            Keys = keys.Where(key => !key.IsRevoked).Select(key => new NamedKey(key.Name, key.Last4, key.ExpiresAt, key.IsExpired(now))).ToArray(),
            AsOf = now
        };

    public sealed record NamedKey(string Name, string Last4, DateTimeOffset? ExpiresAt, bool IsExpired);
}
