using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.CommunityTools.Domain;

internal sealed class Tool
{
    private readonly HashSet<MixEnum> _mixes;

    private Tool(Guid id, Guid ownerUserId, Name name, string? description, Uri? url,
        ToolVisibility visibility, bool acceptsAllToolsShare, WebhookMode webhookMode, Uri? webhookUrl,
        IEnumerable<MixEnum> mixes, DateTimeOffset createdAt, DateTimeOffset? approvedAt,
        string? rejectionReason, DateTimeOffset? webhookUrlVerifiedAt, Uri? repositoryUrl,
        string? repositoryOwner, DateTimeOffset? agreedToRulesAt, ToolKind kind)
    {
        Kind = kind;
        Id = id;
        OwnerUserId = ownerUserId;
        Name = name;
        Description = description;
        Url = url;
        Visibility = visibility;
        AcceptsAllToolsShare = acceptsAllToolsShare;
        WebhookMode = webhookMode;
        WebhookUrl = webhookUrl;
        _mixes = mixes.ToHashSet();
        CreatedAt = createdAt;
        ApprovedAt = approvedAt;
        RejectionReason = rejectionReason;
        WebhookUrlVerifiedAt = webhookUrlVerifiedAt;
        RepositoryUrl = repositoryUrl;
        RepositoryOwner = repositoryOwner;
        AgreedToRulesAt = agreedToRulesAt;
    }

    public Guid Id { get; }
    public Guid OwnerUserId { get; }

    public ToolKind Kind { get; }
    public Name Name { get; private set; }
    public string? Description { get; private set; }
    public Uri? Url { get; private set; }
    public ToolVisibility Visibility { get; private set; }
    public bool AcceptsAllToolsShare { get; private set; }
    public WebhookMode WebhookMode { get; private set; }
    public Uri? WebhookUrl { get; private set; }
    public IReadOnlySet<MixEnum> Mixes => _mixes;
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }

    public DateTimeOffset? WebhookUrlVerifiedAt { get; private set; }

    public Uri? RepositoryUrl { get; private set; }

    public string? RepositoryOwner { get; private set; }

    public DateTimeOffset? AgreedToRulesAt { get; private set; }

    public bool RequiresExplicitShare => WebhookMode == WebhookMode.PiuGameSession;

    public bool CanTakePlayers(bool makerHasDiscord)
    {
        return TakesPlayers(Id, makerHasDiscord);
    }

    public static bool TakesPlayers(Guid toolId, bool makerHasDiscord)
    {
        return GrandfatheredTools.Exempt(toolId) || makerHasDiscord;
    }

    public bool CanDeliver => WebhookMode != WebhookMode.None
                              && WebhookUrl is not null
                              && WebhookUrlVerifiedAt is not null;

    public static Tool Create(Guid id, Guid ownerUserId, Name name, DateTimeOffset createdAt,
        Uri? repositoryUrl = null, DateTimeOffset? agreedToRulesAt = null, ToolKind kind = ToolKind.Integrated)
    {
        return new Tool(id, ownerUserId, name, null, null, ToolVisibility.Private, true,
            WebhookMode.None, null, Array.Empty<MixEnum>(), createdAt, null, null, null,
            repositoryUrl, OwnerOf(repositoryUrl), agreedToRulesAt, kind);
    }

    public static Tool Rehydrate(Guid id, Guid ownerUserId, Name name, string? description, Uri? url,
        ToolVisibility visibility, bool acceptsAllToolsShare, WebhookMode webhookMode, Uri? webhookUrl,
        IEnumerable<MixEnum> mixes, DateTimeOffset createdAt, DateTimeOffset? approvedAt,
        string? rejectionReason, DateTimeOffset? webhookUrlVerifiedAt, Uri? repositoryUrl,
        string? repositoryOwner, DateTimeOffset? agreedToRulesAt, ToolKind kind)
    {
        return new Tool(id, ownerUserId, name, description, url, visibility, acceptsAllToolsShare,
            webhookMode, webhookUrl, mixes, createdAt, approvedAt, rejectionReason, webhookUrlVerifiedAt,
            repositoryUrl, repositoryOwner, agreedToRulesAt, kind);
    }

    public void Describe(Name name, string? description, Uri? url, Uri? repositoryUrl)
    {
        var identityChanged = name != Name || description != Description
                                           || url?.ToString() != Url?.ToString()
                                           || repositoryUrl?.ToString() != RepositoryUrl?.ToString();

        if (repositoryUrl?.ToString() != RepositoryUrl?.ToString())
            RepositoryOwner = OwnerOf(repositoryUrl);

        Name = name;
        Description = description;
        Url = url;
        RepositoryUrl = repositoryUrl;

        if (identityChanged && Visibility == ToolVisibility.Public)
        {
            Visibility = ToolVisibility.PendingApproval;
            ApprovedAt = null;
        }
    }

    private static string? OwnerOf(Uri? repositoryUrl)
    {
        var segment = repositoryUrl?.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        return string.IsNullOrWhiteSpace(segment) ? null : segment;
    }

    public void RequestListing(bool makerHasDiscord)
    {
        if (Visibility == ToolVisibility.Public) return;

        if (string.IsNullOrWhiteSpace(Description))
            throw new ToolListingException("A listed tool needs a description — it is what players read " +
                                           "before they decide to connect.");

        if (Kind == ToolKind.ListingOnly && Url is null)
            throw new ToolListingException("A listing-only tool needs a link — it is the whole " +
                                           "thing a player is being sent to.");

        if (RepositoryUrl is null)
            throw new ToolListingException("A listed tool needs a public source repository link. I read " +
                                           "the source before approving it.");

        if (!CanTakePlayers(makerHasDiscord)) throw ToolDiscordRequiredException.ForMaker();

        Visibility = ToolVisibility.PendingApproval;
        RejectionReason = null;
    }

    public bool ReadsAs(string name, string? description, string? url, string? repositoryUrl)
    {
        return (Name.ToString(), Description, Url?.ToString(), RepositoryUrl?.ToString()) ==
               (name, description, url, repositoryUrl);
    }

    public void Approve(DateTimeOffset at)
    {
        if (Visibility != ToolVisibility.PendingApproval)
            throw new ToolListingException("Only a tool awaiting review can be approved.");

        Visibility = ToolVisibility.Public;
        ApprovedAt = at;
        RejectionReason = null;
    }

    public void Reject(string reason)
    {
        if (Visibility != ToolVisibility.PendingApproval)
            throw new ToolListingException("Only a tool awaiting review can be rejected.");

        if (string.IsNullOrWhiteSpace(reason))
            throw new ToolListingException("A rejection needs a reason the maker can act on.");

        Visibility = ToolVisibility.Rejected;
        RejectionReason = reason;
        ApprovedAt = null;
    }

    public void SetAcceptsAllToolsShare(bool accepts)
    {
        AcceptsAllToolsShare = accepts;
    }

    public void SetMixes(IEnumerable<MixEnum> mixes)
    {
        _mixes.Clear();
        foreach (var mix in mixes) _mixes.Add(mix);
    }

    public void SetWebhook(WebhookMode mode, Uri? url, int connectedPlayerCount, bool hasOutboundHeader)
    {
        var enteringSessionMode = mode == Contracts.WebhookMode.PiuGameSession
                                  && WebhookMode != Contracts.WebhookMode.PiuGameSession;

        if (enteringSessionMode && connectedPlayerCount > 0)
            throw AlreadyConnected(connectedPlayerCount);

        if (enteringSessionMode && !hasOutboundHeader)
            throw new ToolWebhookModeException(
                "PIUGame session mode needs an outbound header first. It is the only way your server " +
                "can tell our call from anyone else's, and this mode hands over a live piugame.com key.");

        if (mode != Contracts.WebhookMode.None && url is null)
            throw new ToolWebhookModeException("A delivery mode needs a URL to deliver to.");

        var target = mode == Contracts.WebhookMode.None ? null : url;
        if (target?.ToString() != WebhookUrl?.ToString()) WebhookUrlVerifiedAt = null;

        WebhookMode = mode;
        WebhookUrl = target;
    }

    public static PlayersAreConnectedException AlreadyConnected(int players)
    {
        return new PlayersAreConnectedException(
            $"Switching to PIUGame session mode needs no connected players — {players} " +
            "already agreed to something else. They would each have to accept the new terms.");
    }

    public void MarkWebhookVerified(DateTimeOffset at)
    {
        if (WebhookUrl is null)
            throw new ToolWebhookModeException("There is no webhook URL to verify.");

        WebhookUrlVerifiedAt = at;
    }

    public void ClearWebhookVerification()
    {
        WebhookUrlVerifiedAt = null;
    }
}
