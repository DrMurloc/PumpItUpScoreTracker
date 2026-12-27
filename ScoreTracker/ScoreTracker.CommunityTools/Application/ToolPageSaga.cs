using MediatR;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class ToolPageSaga :
    IRequestHandler<GetToolPageQuery, ToolPageRecord?>,
    IRequestHandler<GetMyToolNamesQuery, IReadOnlyList<ToolNameRecord>>
{
    private readonly IToolActivityRepository _activity;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly DiscordNames _discordNames;
    private readonly IToolKeyRepository _keys;
    private readonly IToolPageRepository _pages;
    private readonly ToolReach _reach;
    private readonly IToolRepository _tools;
    private readonly IUserReader _users;

    public ToolPageSaga(IToolPageRepository pages, IToolRepository tools, IToolKeyRepository keys,
        IToolActivityRepository activity, IUserReader users, ICurrentUserAccessor currentUser,
        IDateTimeOffsetAccessor dateTime, ToolReach reach, DiscordNames discordNames)
    {
        _pages = pages;
        _tools = tools;
        _keys = keys;
        _activity = activity;
        _users = users;
        _currentUser = currentUser;
        _dateTime = dateTime;
        _reach = reach;
        _discordNames = discordNames;
    }

    public async Task<ToolPageRecord?> Handle(GetToolPageQuery request, CancellationToken cancellationToken)
    {
        var tool = await _tools.GetTool(request.ToolId, cancellationToken);
        if (tool is null) return null;

        var isMine = tool.OwnerUserId == _currentUser.User.Id;
        if (!isMine && !_currentUser.User.IsAdmin) return null;

        var factsRead = _pages.GetFacts(tool.Id, cancellationToken);
        var ownerRead = _users.GetUser(tool.OwnerUserId, cancellationToken);
        var playersRead = PlayersOf(tool, cancellationToken);
        var keysRead = _keys.GetKeys(tool.Id, cancellationToken);
        var linksRead = _keys.GetInviteCodes(tool.Id, cancellationToken);
        var activityRead = _activity.GetRecent(tool.Id, ToolPageRecord.MostActivity, cancellationToken);
        var mineRead = isMine
            ? _pages.GetNamesOwnedBy(tool.OwnerUserId, cancellationToken)
            : Task.FromResult<IReadOnlyList<ToolNameRecord>>(Array.Empty<ToolNameRecord>());
        await Task.WhenAll(factsRead, ownerRead, playersRead, keysRead, linksRead, activityRead, mineRead);

        if (await factsRead is not { } facts) return null;

        var (discord, players) = await playersRead;
        var keys = (await keysRead).Where(k => k.RevokedAt is null)
            .Select(k => new ApiKeyRecord(k.Id, k.Name, k.Last4, k.CreatedAt, k.ExpiresAt, k.LastUsedAt, false))
            .ToArray();
        return new ToolPageRecord(
            ToolRecords.Of(tool, (await ownerRead)?.Name.ToString() ?? string.Empty, discord, players,
                keys.Any(k => !k.IsExpired(_dateTime.Now)), facts.OutboundHeaderName, facts.HasOutboundHeaderValue,
                facts.HasVerificationSecret),
            facts.IsMakerBanned,
            keys,
            (await linksRead).Select(i => new ToolInviteLinkRecord(i.Code, i.Note, i.CreatedAt)).ToArray(),
            await activityRead,
            facts.Clicks,
            (await mineRead).Where(t => t.Id != tool.Id).ToArray());
    }

    public async Task<IReadOnlyList<ToolNameRecord>> Handle(GetMyToolNamesQuery request,
        CancellationToken cancellationToken)
    {
        return await _pages.GetNamesOwnedBy(_currentUser.User.Id, cancellationToken);
    }

    private async Task<(DiscordLinkRecord? Discord, int Players)> PlayersOf(Tool tool,
        CancellationToken cancellationToken)
    {
        var accounts = await _reach.DiscordAccounts(new[] { tool.OwnerUserId }, cancellationToken);
        var discord = accounts.TryGetValue(tool.OwnerUserId, out var id)
            ? new DiscordLinkRecord(id, await _discordNames.HandleOf(id, cancellationToken))
            : null;
        return (discord, tool.CanTakePlayers(discord is not null)
            ? (await _tools.CountPlayersOf(new[] { tool.Id }, cancellationToken)).GetValueOrDefault(tool.Id)
            : await _reach.CountConnectedPlayers(tool, false, cancellationToken));
    }
}
