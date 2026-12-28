using MediatR;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolAccessSaga :
    IRequestHandler<ConnectToolCommand>,
    IRequestHandler<DisconnectToolCommand>,
    IRequestHandler<BlockToolCommand>,
    IRequestHandler<UnblockToolCommand>,
    IRequestHandler<SetShareWithAllToolsCommand>,
    IRequestHandler<GetMyToolConnectionsQuery, IReadOnlyList<PlayerToolConnectionRecord>>,
    IRequestHandler<GetToolsReadingMeQuery, ToolsReadingMe>,
    IRequestHandler<GetMyCommunityToolsQuery, MyCommunityTools>,
    IRequestHandler<GetShareWithAllToolsQuery, bool>,
    IRequestHandler<GetPublicToolsQuery, IReadOnlyList<PublicToolRecord>>,
    IRequestHandler<GetToolReadablePlayersQuery, IReadOnlyList<Guid>>,
    IRequestHandler<CanToolReadPlayerQuery, bool>
{
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ToolReach _reach;
    private readonly IToolRepository _tools;
    private readonly IUserReader _users;

    public ToolAccessSaga(IToolRepository tools, IUserReader users, ICurrentUserAccessor currentUser,
        IDateTimeOffsetAccessor dateTime, ToolReach reach)
    {
        _tools = tools;
        _users = users;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _reach = reach;
    }

    public async Task Handle(ConnectToolCommand request, CancellationToken cancellationToken)
    {
        var tool = await _tools.GetTool(request.ToolId, cancellationToken)
                   ?? throw new ToolNotFoundException();

        if (tool.RequiresExplicitShare && !request.AcceptedSessionSharing)
            throw new ToolConsentMismatchException();

        if (tool.OwnerUserId != _currentUser.User.Id && !await _reach.CanTakePlayers(tool, cancellationToken))
            throw ToolDiscordRequiredException.ForPlayer(tool.Name.ToString());

        if (await _tools.Connect(tool.Id, _currentUser.User.Id, request.AcceptedSessionSharing, _dateTime.Now,
                cancellationToken)) return;

        if (await _tools.GetOwnerId(tool.Id, cancellationToken) is null) throw new ToolNotFoundException();
        throw new ToolConsentMismatchException();
    }

    public async Task Handle(DisconnectToolCommand request, CancellationToken cancellationToken)
    {
        await _tools.RevokeShare(request.ToolId, _currentUser.User.Id, _dateTime.Now, cancellationToken);
    }

    public async Task Handle(BlockToolCommand request, CancellationToken cancellationToken)
    {
        await _tools.RevokeShare(request.ToolId, _currentUser.User.Id, _dateTime.Now, cancellationToken);
        await _tools.BlockTool(request.ToolId, _currentUser.User.Id, _dateTime.Now, cancellationToken);
    }

    public async Task Handle(UnblockToolCommand request, CancellationToken cancellationToken)
    {
        if (await _tools.GetOwnerId(request.ToolId, cancellationToken) is null) throw new ToolNotFoundException();

        await _tools.UnblockTool(request.ToolId, _currentUser.User.Id, cancellationToken);
    }

    public async Task Handle(SetShareWithAllToolsCommand request, CancellationToken cancellationToken)
    {
        await _tools.SetShareWithAllTools(_currentUser.User.Id, request.Share, _dateTime.Now,
            cancellationToken);
    }

    public async Task<IReadOnlyList<PlayerToolConnectionRecord>> Handle(GetMyToolConnectionsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.User.Id;
        var toolIds = await _reach.ToolIdsReading(userId, cancellationToken);
        var direct = (await _tools.GetSharesForUser(userId, cancellationToken))
            .ToDictionary(s => s.ToolId);

        var result = new List<PlayerToolConnectionRecord>();
        foreach (var toolId in toolIds)
        {
            var tool = await _tools.GetTool(toolId, cancellationToken);
            if (tool is null) continue;

            var share = direct.TryGetValue(toolId, out var found) ? found : null;
            result.Add(new PlayerToolConnectionRecord(tool.Id, tool.Name.ToString(), tool.Description,
                await OwnerName(tool.OwnerUserId, cancellationToken),
                share?.Source ?? ShareSource.AllTools,
                tool.RequiresExplicitShare,
                share?.GrantedAt ?? tool.CreatedAt));
        }

        return result.OrderBy(r => r.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<ToolsReadingMe> Handle(GetToolsReadingMeQuery request, CancellationToken cancellationToken)
    {
        var reading = await _reach.ToolsReading(_currentUser.User.Id, cancellationToken);
        var toolIds = reading.DirectToolIds.Union(reading.PooledTools.Select(t => t.ToolId)).ToArray();
        return new ToolsReadingMe(reading.SharesWithAllTools, (await _tools.GetNames(toolIds, cancellationToken))
            .Select(tool => new ToolReadingMe(tool.Value, reading.DirectToolIds.Contains(tool.Key)))
            .OrderByDescending(tool => tool.IsConnectedByMe).ThenBy(tool => tool.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray());
    }

    public async Task<MyCommunityTools> Handle(GetMyCommunityToolsQuery request, CancellationToken cancellationToken)
    {
        var me = _currentUser.User;
        var reading = await _reach.ToolsReading(me.Id, cancellationToken);
        var connectedAt = (await _tools.GetSharesForUser(me.Id, cancellationToken))
            .ToDictionary(s => s.ToolId, s => s.GrantedAt);
        var tools = await _tools.GetAllTools(cancellationToken);

        var pooled = reading.PooledTools.Select(t => t.ToolId).ToHashSet();
        var readingMe = tools.Where(t => t.OwnerUserId != me.Id)
            .Where(t => connectedAt.ContainsKey(t.Id) || pooled.Contains(t.Id)).ToArray();
        var listed = tools.Where(t => t.Visibility == ToolVisibility.Public).Except(readingMe).ToArray();
        var linked = await _reach.DiscordAccounts(listed.Select(t => t.OwnerUserId), cancellationToken);
        var others = listed.Where(t => t.CanTakePlayers(linked.ContainsKey(t.OwnerUserId))).ToArray();
        var players = await _tools.CountPlayersOf(others.Select(t => t.Id).ToArray(), cancellationToken);
        var makers = (await _users.GetUsers(readingMe.Concat(others).Select(t => t.OwnerUserId).Distinct().ToArray(),
            cancellationToken)).ToDictionary(u => u.Id, u => u.Name.ToString());

        return new MyCommunityTools(reading.SharesWithAllTools,
            readingMe.Select(OnMyPage).ToArray(),
            others.Select(t => OnMyPage(t) with { Players = players.GetValueOrDefault(t.Id) })
                .OrderByDescending(t => t.Players).ToArray(),
            tools.Count(t => t.OwnerUserId == me.Id),
            me.IsAdmin ? tools.Count(t => t.Visibility == ToolVisibility.PendingApproval) : 0);

        ToolOnMyPage OnMyPage(Tool tool)
        {
            return new ToolOnMyPage(tool.Id, tool.Name.ToString(), makers.GetValueOrDefault(tool.OwnerUserId, ""),
                tool.RequiresExplicitShare, ListingOf(tool))
            {
                ConnectedAt = connectedAt.TryGetValue(tool.Id, out var at) ? at : null,
                IsMine = tool.OwnerUserId == me.Id
            };
        }
    }

    private static ToolListing? ListingOf(Tool tool)
    {
        return tool.Visibility == ToolVisibility.Public
            ? new ToolListing(tool.Kind, tool.Description, tool.Url?.ToString(), tool.RepositoryUrl?.ToString())
            : null;
    }

    public async Task<bool> Handle(GetShareWithAllToolsQuery request, CancellationToken cancellationToken)
    {
        return await _tools.GetShareWithAllTools(_currentUser.User.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<PublicToolRecord>> Handle(GetPublicToolsQuery request,
        CancellationToken cancellationToken)
    {
        var listed = await _tools.GetToolsByVisibility(ToolVisibility.Public, cancellationToken);
        var linked = await _reach.DiscordAccounts(listed.Select(t => t.OwnerUserId), cancellationToken);
        var tools = listed.Where(t => t.CanTakePlayers(linked.ContainsKey(t.OwnerUserId)));
        var result = new List<PublicToolRecord>();
        foreach (var tool in tools)
            result.Add(new PublicToolRecord(tool.Id, tool.Name.ToString(), tool.Description,
                tool.Url?.ToString(), await OwnerName(tool.OwnerUserId, cancellationToken),
                tool.RequiresExplicitShare,
                await _reach.CountConnectedPlayers(tool, true, cancellationToken), tool.ApprovedAt,
                tool.RepositoryUrl?.ToString(), tool.Kind));

        return result.OrderByDescending(r => r.ConnectedPlayers).ToArray();
    }

    public async Task<IReadOnlyList<Guid>> Handle(GetToolReadablePlayersQuery request,
        CancellationToken cancellationToken)
    {
        return await _reach.ReadablePlayerIds(request.ToolId, cancellationToken);
    }

    public async Task<bool> Handle(CanToolReadPlayerQuery request, CancellationToken cancellationToken)
    {
        return await _reach.CanRead(request.ToolId, request.UserId, cancellationToken);
    }

    private async Task<string> OwnerName(Guid ownerUserId, CancellationToken cancellationToken)
    {
        var owner = await _users.GetUser(ownerUserId, cancellationToken);
        return owner?.Name.ToString() ?? string.Empty;
    }
}
