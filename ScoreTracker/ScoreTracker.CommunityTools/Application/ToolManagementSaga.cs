using MediatR;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using System.Net;
using Microsoft.Extensions.Options;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Wiring;
using ScoreTracker.CommunityTools.Infrastructure;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolManagementSaga :
    IRequestHandler<CreateToolCommand, Guid>,
    IRequestHandler<UpdateToolCommand>,
    IRequestHandler<SetToolAllToolsShareCommand>,
    IRequestHandler<SetToolWebhookCommand>,
    IRequestHandler<SetToolOutboundHeaderCommand>,
    IRequestHandler<SetToolVerificationSecretCommand>,
    IRequestHandler<VerifyToolWebhookCommand, WebhookVerificationResult>,
    IRequestHandler<RequestToolListingCommand>,
    IRequestHandler<ApproveToolCommand>,
    IRequestHandler<RejectToolCommand>,
    IRequestHandler<DeleteToolCommand>,
    IRequestHandler<GetMyDiscordLinkQuery, DiscordLinkRecord?>,
    IRequestHandler<GetMyToolsQuery, IReadOnlyList<ToolRecord>>,
    IRequestHandler<GetAllToolsQuery, IReadOnlyList<ToolRecord>>,
    IRequestHandler<GetToolQuery, ToolRecord?>,
    IRequestHandler<GetToolOwnerQuery, Guid?>,
    IRequestHandler<GetToolsAwaitingReviewQuery, IReadOnlyList<ToolRecord>>,
    IRequestHandler<GetToolsAwaitingReviewCountQuery, int>,
    IRequestHandler<GetToolsInBriefQuery, IReadOnlyList<ToolInBriefRecord>>
{
    private readonly IWebhookDeliveryClient _client;
    private readonly IOptions<CommunityToolsConfiguration> _configuration;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IMediator _mediator;
    private readonly IToolSecretReader _secrets;
    private readonly IToolMakerBanRepository _bans;
    private readonly DiscordNames _discordNames;
    private readonly ToolReach _reach;
    private readonly IToolRepository _tools;
    private readonly IUserReader _users;

    public ToolManagementSaga(IToolRepository tools, IUserReader users, ICurrentUserAccessor currentUser,
        IDateTimeOffsetAccessor dateTime, IMediator mediator, IToolSecretReader secrets,
        IWebhookDeliveryClient client, IOptions<CommunityToolsConfiguration> configuration,
        IToolMakerBanRepository bans, ToolReach reach,
        DiscordNames discordNames)
    {
        _bans = bans;
        _reach = reach;
        _discordNames = discordNames;
        _configuration = configuration;
        _tools = tools;
        _users = users;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _mediator = mediator;
        _secrets = secrets;
        _client = client;
    }

    public async Task Handle(SetToolOutboundHeaderCommand request, CancellationToken cancellationToken)
    {
        await Manageable(request.ToolId, cancellationToken);

        var (_, existing) = await _secrets.GetOutboundHeader(request.ToolId, cancellationToken);
        var value = string.IsNullOrWhiteSpace(request.Value) ? existing : request.Value;

        await _secrets.SetOutboundHeader(request.ToolId,
            string.IsNullOrWhiteSpace(value) ? null : WebhookHeaders.Outbound,
            string.IsNullOrWhiteSpace(value) ? null : value, cancellationToken);
    }

    public async Task Handle(SetToolVerificationSecretCommand request, CancellationToken cancellationToken)
    {
        var tool = await Manageable(request.ToolId, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Secret))
        {
            await _secrets.SetVerificationSecretHash(tool.Id, null, cancellationToken);
            tool.ClearWebhookVerification();
            await _tools.Save(tool, cancellationToken);
            return;
        }

        await _secrets.SetVerificationSecretHash(tool.Id, WebhookSecrets.HashOf(request.Secret),
            cancellationToken);

        tool.ClearWebhookVerification();
        await _tools.Save(tool, cancellationToken);
    }

    public async Task<WebhookVerificationResult> Handle(VerifyToolWebhookCommand request,
        CancellationToken cancellationToken)
    {
        var tool = await Manageable(request.ToolId, cancellationToken);
        if (tool.WebhookUrl is null)
            throw new ToolWebhookModeException("Set a webhook URL before verifying it.");

        await CheckedTarget(tool.WebhookUrl.ToString(), cancellationToken);

        var expected = await _secrets.GetVerificationSecretHash(tool.Id, cancellationToken);
        if (string.IsNullOrWhiteSpace(expected))
            throw new ToolWebhookModeException(
                "Set a verification secret first, and have your endpoint answer with it. We never " +
                "send it to your server — that is what makes answering with it proof.");

        var (headerName, headerValue) = await _secrets.GetOutboundHeader(tool.Id, cancellationToken);
        var outcome = await _client.Verify(tool.WebhookUrl, expected, headerName, headerValue,
            cancellationToken);

        if (!outcome.Succeeded)
            return new WebhookVerificationResult(false, outcome.Reason.ToString(), outcome.StatusCode,
                outcome.RemoteBodySnippet);

        tool.MarkWebhookVerified(_dateTime.Now);
        if (await _tools.SaveVerification(tool, expected, cancellationToken))
            return new WebhookVerificationResult(true, null, outcome.StatusCode, null);

        await Manageable(request.ToolId, cancellationToken);
        throw new ToolWebhookModeException(
            "The address or the secret changed while your server was answering. Verify again.");
    }

    public async Task<Guid> Handle(CreateToolCommand request, CancellationToken cancellationToken)
    {
        var pending = await _mediator.Send(new GetPendingAccountDeletionQuery(_currentUser.User.Id),
            cancellationToken);
        if (pending is not null)
            throw new ToolListingException(
                "Your account is scheduled for deletion, so you can't register a tool right now. " +
                "Cancel the deletion first if you've changed your mind.");

        if (await _bans.GetBan(_currentUser.User.Id, cancellationToken) is not null)
            throw new ToolListingException(
                "You can't register a tool. If you think that's wrong, ask in the PIU Scores Discord.");

        var tool = Tool.Create(Guid.NewGuid(), _currentUser.User.Id, Name.From(request.Name),
            _dateTime.Now, Link(request.RepositoryUrl), _dateTime.Now, request.Kind);
        await _tools.Save(tool, cancellationToken);

        await _tools.GrantShare(tool.Id, _currentUser.User.Id, ShareSource.Direct, _dateTime.Now,
            cancellationToken);
        return tool.Id;
    }

    public async Task<DiscordLinkRecord?> Handle(GetMyDiscordLinkQuery request, CancellationToken cancellationToken)
    {
        var me = _currentUser.User.Id;
        var discordId = (await _reach.DiscordAccounts(new[] { me }, cancellationToken)).GetValueOrDefault(me);
        return discordId is null
            ? null
            : new DiscordLinkRecord(discordId, await _discordNames.HandleOf(discordId, cancellationToken));
    }

    public async Task Handle(UpdateToolCommand request, CancellationToken cancellationToken)
    {
        var tool = await Manageable(request.ToolId, cancellationToken);
        tool.Describe(Name.From(request.Name), request.Description, Link(request.Url),
            Link(request.RepositoryUrl));
        await _tools.Save(tool, cancellationToken);
    }

    private static Uri? Link(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : new Uri(value);
    }

    public async Task Handle(SetToolAllToolsShareCommand request, CancellationToken cancellationToken)
    {
        var tool = await Manageable(request.ToolId, cancellationToken);
        tool.SetAcceptsAllToolsShare(request.Accepts);
        await _tools.Save(tool, cancellationToken);
    }

    public async Task Handle(SetToolWebhookCommand request, CancellationToken cancellationToken)
    {
        await Manageable(request.ToolId, cancellationToken);
        var target = await CheckedTarget(request.Url, cancellationToken);

        var tool = await Manageable(request.ToolId, cancellationToken);
        var wasInSessionMode = tool.WebhookMode == WebhookMode.PiuGameSession;
        var connected = await _reach.CountConnectedPlayers(tool, cancellationToken);
        tool.SetWebhook(request.Mode, target, connected,
            hasOutboundHeader: !string.IsNullOrWhiteSpace(
                (await _secrets.GetOutboundHeader(request.ToolId, cancellationToken)).Name));
        tool.SetMixes(request.Mixes);

        if (wasInSessionMode || request.Mode != WebhookMode.PiuGameSession)
        {
            await _tools.Save(tool, cancellationToken);
            return;
        }

        var alreadyConnected = await _tools.SaveUnlessConnected(tool, cancellationToken);
        if (alreadyConnected > 0) throw Tool.AlreadyConnected(alreadyConnected);
    }

    public async Task Handle(RequestToolListingCommand request, CancellationToken cancellationToken)
    {
        var tool = await Manageable(request.ToolId, cancellationToken);
        tool.RequestListing(await _reach.MakerHasDiscord(tool.OwnerUserId, cancellationToken));
        await _tools.Save(tool, cancellationToken);
    }

    public async Task Handle(ApproveToolCommand request, CancellationToken cancellationToken)
    {
        var tool = await AdminOnly(request.ToolId, cancellationToken);
        if (!tool.ReadsAs(request.Name, request.Description, request.Url, request.RepositoryUrl))
            throw new ToolListingException(
                $"{tool.Name} changed after you opened this page, so it isn't listed. Read it again, then approve it.");

        tool.Approve(_dateTime.Now);
        await _tools.Save(tool, cancellationToken);
    }

    public async Task Handle(RejectToolCommand request, CancellationToken cancellationToken)
    {
        var tool = await AdminOnly(request.ToolId, cancellationToken);
        tool.Reject(request.Reason);
        await _tools.Save(tool, cancellationToken);
    }

    public async Task Handle(DeleteToolCommand request, CancellationToken cancellationToken)
    {
        await Manageable(request.ToolId, cancellationToken);
        await _tools.DeleteTool(request.ToolId, cancellationToken);
    }

    public async Task<IReadOnlyList<ToolRecord>> Handle(GetMyToolsQuery request,
        CancellationToken cancellationToken)
    {
        var tools = await _tools.GetToolsOwnedBy(_currentUser.User.Id, cancellationToken);
        return await ProjectAll(tools, cancellationToken);
    }

    public async Task<IReadOnlyList<ToolRecord>> Handle(GetAllToolsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.User.IsAdmin) return Array.Empty<ToolRecord>();

        var tools = await _tools.GetAllTools(cancellationToken);
        return await ProjectAll(tools, cancellationToken);
    }

    public async Task<ToolRecord?> Handle(GetToolQuery request, CancellationToken cancellationToken)
    {
        var tool = await _tools.GetTool(request.ToolId, cancellationToken);
        if (tool is null || (tool.OwnerUserId != _currentUser.User.Id && !_currentUser.User.IsAdmin))
            return null;

        return await Project(tool, cancellationToken);
    }

    public async Task<Guid?> Handle(GetToolOwnerQuery request, CancellationToken cancellationToken)
    {
        return (await _tools.GetTool(request.ToolId, cancellationToken))?.OwnerUserId;
    }

    public async Task<IReadOnlyList<ToolRecord>> Handle(GetToolsAwaitingReviewQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.User.IsAdmin) return Array.Empty<ToolRecord>();

        var tools = await _tools.GetToolsByVisibility(ToolVisibility.PendingApproval, cancellationToken);
        return await Task.WhenAll(tools.Select(t => Project(t, cancellationToken)));
    }

    public async Task<int> Handle(GetToolsAwaitingReviewCountQuery request, CancellationToken cancellationToken) =>
        _currentUser.User.IsAdmin ? await _tools.CountByVisibility(ToolVisibility.PendingApproval, cancellationToken) : 0;

    public async Task<IReadOnlyList<ToolInBriefRecord>> Handle(GetToolsInBriefQuery request, CancellationToken cancellationToken) =>
        _currentUser.User.IsAdmin ? await _tools.GetAllInBrief(cancellationToken) : [];

    private async Task<IReadOnlyList<ToolRecord>> ProjectAll(IReadOnlyList<Tool> tools,
        CancellationToken cancellationToken)
    {
        var keyCounts = await _tools.CountKeysFor(tools.Select(t => t.Id).ToArray(), _dateTime.Now,
            cancellationToken);
        var discordAccounts = await _reach.DiscordAccounts(tools.Select(t => t.OwnerUserId), cancellationToken);
        return await Task.WhenAll(tools.Select(t => Project(t, cancellationToken, keyCounts, discordAccounts)));
    }

    private async Task<ToolRecord> Project(Tool tool, CancellationToken cancellationToken,
        IReadOnlyDictionary<Guid, int>? keyCounts = null,
        IReadOnlyDictionary<Guid, string>? discordAccounts = null)
    {
        discordAccounts ??= await _reach.DiscordAccounts(new[] { tool.OwnerUserId }, cancellationToken);
        var makerDiscordId = discordAccounts.GetValueOrDefault(tool.OwnerUserId);
        var makerDiscordHandle = makerDiscordId is null
            ? null
            : await _discordNames.HandleOf(makerDiscordId, cancellationToken);
        var takesPlayers = tool.CanTakePlayers(makerDiscordId is not null);

        var keyCount = keyCounts is not null && keyCounts.TryGetValue(tool.Id, out var n)
            ? n
            : keyCounts is not null
                ? 0
                : (await _tools.CountKeysFor(new[] { tool.Id }, _dateTime.Now, cancellationToken))
                .GetValueOrDefault(tool.Id);

        var owner = await _users.GetUser(tool.OwnerUserId, cancellationToken);
        var (headerName, headerValue) = await _secrets.GetOutboundHeader(tool.Id, cancellationToken);
        var verificationHash = await _secrets.GetVerificationSecretHash(tool.Id, cancellationToken);
        return ToolRecords.Of(tool, owner?.Name.ToString() ?? string.Empty,
            makerDiscordId is null ? null : new DiscordLinkRecord(makerDiscordId, makerDiscordHandle),
            await _reach.CountConnectedPlayers(tool, takesPlayers, cancellationToken),
            keyCount > 0, headerName, !string.IsNullOrWhiteSpace(headerValue),
            !string.IsNullOrWhiteSpace(verificationHash));
    }

    private async Task<Uri?> CheckedTarget(string? url, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || !WebhookTarget.HasUsableScheme(parsed))
            throw new ToolWebhookModeException(
                "A webhook URL has to start with https:// (or http://). Other schemes cannot be " +
                "delivered to.");

        if (_configuration.Value.AllowPrivateWebhookTargets) return parsed;

        if (WebhookTarget.HasPrivateHostname(parsed))
            throw new PrivateWebhookAddressException(PrivateTargetMessage);

        IPAddress[] addresses;
        try
        {
            addresses = await Dns.GetHostAddressesAsync(parsed.Host, cancellationToken);
        }
        catch (Exception)
        {
            return parsed;
        }

        if (addresses.Any(WebhookTarget.IsPrivate))
            throw new PrivateWebhookAddressException(PrivateTargetMessage);

        return parsed;
    }

    private const string PrivateTargetMessage =
        "That address is on a private network, so we won't deliver to it — from our servers it " +
        "would point at our own infrastructure rather than yours. Use a public hostname, or run " +
        "PIU Scores locally to develop against localhost.";

    private async Task<Tool> Manageable(Guid toolId, CancellationToken cancellationToken)
    {
        var tool = await _tools.GetTool(toolId, cancellationToken)
                   ?? throw new ToolNotFoundException();
        if (tool.OwnerUserId != _currentUser.User.Id && !_currentUser.User.IsAdmin)
            throw new ToolNotFoundException();

        return tool;
    }

    private async Task<Tool> AdminOnly(Guid toolId, CancellationToken cancellationToken)
    {
        if (!_currentUser.User.IsAdmin) throw new ToolNotFoundException();

        return await _tools.GetTool(toolId, cancellationToken) ?? throw new ToolNotFoundException();
    }
}
