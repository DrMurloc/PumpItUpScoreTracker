using System.Runtime.ExceptionServices;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Application;

internal sealed class DiscordRoleSaga : IDiscordRoleService
{
    internal const string DiscordProvider = "Discord";

    private const MixEnum RoleMix = MixEnum.Phoenix2;

    private static readonly IReadOnlyDictionary<string, Title> TitlesByName =
        Phoenix2TitleList.BuildList().ToDictionary(t => (string)t.Name, t => (Title)t, StringComparer.Ordinal);

    private readonly IBotClient _bot;
    private readonly ICommunityRepository _communities;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly ILogger<DiscordRoleSaga> _logger;
    private readonly IDiscordRoleRepository _roles;
    private readonly IMediator _mediator;
    private readonly ITitleRepository _titles;
    private readonly IUserReader _users;

    public DiscordRoleSaga(IDiscordRoleRepository roles, ICommunityRepository communities,
        ITitleRepository titles, IUserReader users, IBotClient bot, IMediator mediator,
        IDateTimeOffsetAccessor dateTime, ILogger<DiscordRoleSaga> logger)
    {
        _roles = roles;
        _communities = communities;
        _titles = titles;
        _users = users;
        _bot = bot;
        _mediator = mediator;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task ReconcileOne(Guid communityId, Guid userId, CancellationToken cancellationToken)
    {
        var context = await BuildContext(communityId, cancellationToken);
        if (context == null) return;

        await ReconcileMember(context, userId, await ResolveSnowflake(context, userId, cancellationToken),
            cancellationToken);
    }

    public async Task<DiscordRolePassResult> ReconcileCommunity(Guid communityId,
        CancellationToken cancellationToken, IProgress<DiscordRoleProgress>? progress = null)
    {
        var context = await BuildContext(communityId, cancellationToken, wholeCommunity: true);
        if (context == null)
        {
            progress?.Report(new DiscordRoleProgress(0, 0));
            return DiscordRolePassResult.Nothing;
        }

        var granted = (await _roles.GetGrants(communityId, cancellationToken))
            .ToDictionary(g => g.UserId, g => g.DiscordUserId);
        var candidates = Candidates(context, granted.Keys);

        var done = 0;
        progress?.Report(new DiscordRoleProgress(done, candidates.Length));

        var changed = 0;
        var failed = 0;
        foreach (var userId in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var snowflake = context.LinkedMembers.TryGetValue(userId, out var linked)
                ? linked
                : granted.TryGetValue(userId, out var previous) ? previous : (ulong?)null;
            try
            {
                if (await ReconcileMember(context, userId, snowflake, cancellationToken)) changed++;
            }
            catch (DiscordRoleRefusedException e) when (e.ServerWide)
            {
                _logger.LogWarning(e,
                    "Discord refused role changes in community {CommunityId} ({Refusal}, Discord code {DiscordCode})",
                    communityId, e.Reason, e.DiscordCode);
                return new DiscordRolePassResult(changed, failed + 1, e.Reason, e.DiscordCode);
            }
            catch (Exception e) when (e is not OperationCanceledException and not DiscordUnreachableException)
            {
                failed++;
                _logger.LogError(e, "Could not settle {UserId} in community {CommunityId}",
                    userId, communityId);
            }

            progress?.Report(new DiscordRoleProgress(++done, candidates.Length));
        }

        return new DiscordRolePassResult(changed, failed);
    }

    public async Task<IReadOnlyList<DiscordRolePlanRecord>> PreviewCommunity(Guid communityId,
        CancellationToken cancellationToken)
    {
        var context = await BuildContext(communityId, cancellationToken, wholeCommunity: true);
        if (context == null) return Array.Empty<DiscordRolePlanRecord>();

        var names = context.Mappings.ToDictionary(m => m.RoleId, m => m.TitleName);
        var granted = (await _roles.GetGrants(communityId, cancellationToken))
            .ToDictionary(g => g.UserId, g => g.DiscordUserId);
        var candidates = Candidates(context, granted.Keys);

        var pending = new List<DiscordRolePlanRecord>();
        foreach (var userId in candidates)
        {
            var snowflake = context.LinkedMembers.TryGetValue(userId, out var linked)
                ? linked
                : granted.TryGetValue(userId, out var previous) ? previous : (ulong?)null;
            var plan = await PlanMember(context, userId, snowflake, cancellationToken);
            if (plan == null || (!plan.HasWork && plan.Blocked.Count == 0)) continue;

            pending.Add(new DiscordRolePlanRecord(userId,
                plan.Grant.Select(r => names.GetValueOrDefault(r, string.Empty)).ToArray(),
                plan.Revoke.Select(r => names.GetValueOrDefault(r, string.Empty)).ToArray(),
                plan.Blocked.Count == 0
                    ? null
                    : names.GetValueOrDefault(plan.Blocked[0], string.Empty)));
        }

        return pending;
    }

    public async Task RevokeRole(Guid communityId, ulong roleId, CancellationToken cancellationToken,
        IProgress<DiscordRoleProgress>? progress = null)
    {
        var server = await _roles.GetServer(communityId, cancellationToken);
        if (server == null)
        {
            progress?.Report(new DiscordRoleProgress(0, 0));
            return;
        }

        var roster = await _bot.GetGuildMemberRoles(server.GuildId, cancellationToken)
                     ?? throw new DiscordUnreachableException();
        var holders = (await _roles.GetGrants(communityId, cancellationToken))
            .Where(g => roster.TryGetValue(g.DiscordUserId, out var held) && held.Contains(roleId))
            .ToArray();

        var done = 0;
        progress?.Report(new DiscordRoleProgress(done, holders.Length));
        foreach (var grant in holders)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _bot.RemoveRole(server.GuildId, grant.DiscordUserId, roleId, cancellationToken);
            progress?.Report(new DiscordRoleProgress(++done, holders.Length));
        }
    }

    public async Task<int> SweepAll(CancellationToken cancellationToken)
    {
        var servers = await _roles.GetAllServers(cancellationToken);
        foreach (var server in servers)
            try
            {
                await ReconcileCommunity(server.CommunityId, cancellationToken);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Sweep could not settle community {CommunityId}", server.CommunityId);
            }

        return servers.Count;
    }

    public async Task ReconcileUserEverywhere(Guid userId, CancellationToken cancellationToken)
    {
        var servers = await _roles.GetAllServers(cancellationToken);
        if (servers.Count == 0) return;

        var withServers = servers.Select(s => s.CommunityId).ToHashSet();
        var mine = (await _communities.GetUserRoles(userId, cancellationToken))
            .Where(r => r.Role != CommunityRole.Banned && withServers.Contains(r.CommunityId));

        foreach (var membership in mine)
            try
            {
                await ReconcileOne(membership.CommunityId, userId, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "Could not settle {UserId} in community {CommunityId}",
                    userId, membership.CommunityId);
            }
    }

    public async Task ReconcileGuildMember(ulong guildId, ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var servers = await _roles.GetServersByGuild(guildId, cancellationToken);
        if (servers.Count == 0) return;

        var user = await _mediator.Send(
            new GetUserByExternalLoginQuery(discordUserId.ToString(), DiscordProvider), cancellationToken);
        if (user == null) return;

        foreach (var server in servers)
            try
            {
                await ReconcileOne(server.CommunityId, user.Id, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "Could not settle a new arrival in community {CommunityId}",
                    server.CommunityId);
            }
    }

    public async Task RemoveAllForUser(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var grant in await _roles.GetGrantsForUser(userId, cancellationToken))
        {
            try
            {
                var context = await BuildContext(grant.CommunityId, cancellationToken);
                if (context != null) await Revoke(context, grant.DiscordUserId, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "Could not take roles back from purged account {UserId} in {CommunityId}",
                    userId, grant.CommunityId);
            }

            await _roles.DeleteGrant(grant.CommunityId, userId, cancellationToken);
        }
    }

    public async Task RevokeAll(Guid communityId, CancellationToken cancellationToken,
        IProgress<DiscordRoleProgress>? progress = null)
    {
        var context = await BuildContext(communityId, cancellationToken, wholeCommunity: true);
        if (context != null)
        {
            if (context.Roster == null) throw new DiscordUnreachableException();

            var grants = await _roles.GetGrants(communityId, cancellationToken);
            var done = 0;
            progress?.Report(new DiscordRoleProgress(done, grants.Count));
            foreach (var grant in grants)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await Revoke(context, grant.DiscordUserId, cancellationToken);
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    _logger.LogError(e, "Could not take roles back from {DiscordUserId} in {CommunityId}",
                        grant.DiscordUserId, communityId);
                }

                progress?.Report(new DiscordRoleProgress(++done, grants.Count));
            }
        }

        await _roles.DeleteGrantsForCommunity(communityId, cancellationToken);
    }

    private async Task<MemberPlan?> PlanMember(ReconcileContext context, Guid userId, ulong? discordUserId,
        CancellationToken cancellationToken)
    {
        if (discordUserId is not { } snowflake) return null;

        var eligible = IsMember(context, userId) && context.LinkedMembers.ContainsKey(userId) &&
                       !context.OptedOut.Contains(userId);
        var earned = eligible ? DesiredRoles(context, userId) : EarnedRoles.None;

        var current = await CurrentRoles(context, snowflake, cancellationToken);
        if (current == null)
            return new MemberPlan(userId, snowflake, Array.Empty<ulong>(), Array.Empty<ulong>(),
                Array.Empty<ulong>(), eligible, false);

        var keep = earned.Assignable.Concat(earned.Blocked).ToHashSet();
        var revoke = context.Managed.Where(r => current.Contains(r) && !keep.Contains(r)).ToArray();

        return new MemberPlan(userId, snowflake,
            earned.Assignable.Where(r => !current.Contains(r)).ToArray(),
            revoke,
            earned.Blocked, eligible, true,
            HoldsAnything: earned.Assignable.Count > 0 ||
                           context.Managed.Any(r => current.Contains(r) && !revoke.Contains(r)));
    }

    private async Task<bool> ReconcileMember(ReconcileContext context, Guid userId, ulong? discordUserId,
        CancellationToken cancellationToken)
    {
        var plan = await PlanMember(context, userId, discordUserId, cancellationToken);
        if (plan == null)
        {
            await ForgetGrant(context, userId, cancellationToken);
            return false;
        }

        foreach (var roleId in plan.Grant)
            await _bot.AddRole(context.GuildId, plan.DiscordUserId, roleId, cancellationToken);

        Exception? refused = null;
        foreach (var roleId in plan.Revoke)
            try
            {
                await _bot.RemoveRole(context.GuildId, plan.DiscordUserId, roleId, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                refused ??= e;
            }

        if (plan.HoldsAnything || refused != null)
            await _roles.SaveGrant(context.CommunityId, userId, plan.DiscordUserId, _dateTime.Now,
                cancellationToken);
        else
            await ForgetGrant(context, userId, cancellationToken);

        if (refused != null) ExceptionDispatchInfo.Throw(refused);
        return plan.HasWork;
    }

    private Task ForgetGrant(ReconcileContext context, Guid userId, CancellationToken cancellationToken)
    {
        if (context.GrantedUsers?.Contains(userId) == false) return Task.CompletedTask;
        return _roles.DeleteGrant(context.CommunityId, userId, cancellationToken);
    }

    private EarnedRoles DesiredRoles(ReconcileContext context, Guid userId)
    {
        var held = context.HoldersByUser.TryGetValue(userId, out var titles)
            ? titles
            : EmptyTitles;

        var earned = context.Mappings
            .Where(m => held.Contains(m.TitleName) && TitlesByName.ContainsKey(m.TitleName))
            .ToArray();

        var worn = TitleExclusivity.HighestOnly(earned, m => TitlesByName[m.TitleName])
            .Select(m => m.RoleId)
            .ToArray();

        return new EarnedRoles(worn.Where(context.Assignable.Contains).ToArray(),
            worn.Where(r => !context.Assignable.Contains(r)).ToArray());
    }

    private async Task Revoke(ReconcileContext context, ulong discordUserId,
        CancellationToken cancellationToken)
    {
        var current = await CurrentRoles(context, discordUserId, cancellationToken);
        if (current == null) return;

        Exception? refused = null;
        foreach (var roleId in context.Managed.Where(current.Contains))
            try
            {
                await _bot.RemoveRole(context.GuildId, discordUserId, roleId, cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                refused ??= e;
            }

        if (refused != null) ExceptionDispatchInfo.Throw(refused);
    }

    private async Task<ReconcileContext?> BuildContext(Guid communityId, CancellationToken cancellationToken,
        bool wholeCommunity = false)
    {
        var server = await _roles.GetServer(communityId, cancellationToken);
        if (server == null) return null;

        var mappings = await _roles.GetMappings(communityId, cancellationToken);
        if (mappings.Count == 0) return null;

        var roles = await _bot.GetGuildRoles(server.GuildId, cancellationToken);
        if (roles.Count == 0) throw new DiscordUnreachableException();

        var assignable = roles.Where(r => r.CanAssign).Select(r => r.Id).ToHashSet();
        var live = roles.Select(r => r.Id).ToHashSet();
        var members = (await _communities.GetMemberRoles(communityId, cancellationToken))
            .ToDictionary(m => m.UserId, m => m.Role);
        var linked = await _users.GetExternalLogins(members.Keys, DiscordProvider, cancellationToken);
        var optedOut = await _roles.GetOptedOutUsers(communityId, cancellationToken);

        var mapped = mappings.Select(m => m.TitleName).Where(TitlesByName.ContainsKey)
            .Select(Name.From).ToArray();
        var holders = (await _titles.GetUsersWithTitles(RoleMix, mapped, cancellationToken))
            .GroupBy(h => h.UserId)
            .ToDictionary(g => g.Key,
                g => (IReadOnlySet<string>)g.Select(h => (string)h.Title).ToHashSet(StringComparer.Ordinal));

        var roster = wholeCommunity
            ? await _bot.GetGuildMemberRoles(server.GuildId, cancellationToken)
            : null;
        var grantedUsers = wholeCommunity
            ? (await _roles.GetGrants(communityId, cancellationToken)).Select(g => g.UserId).ToHashSet()
            : null;

        return new ReconcileContext(communityId, server.GuildId, mappings, assignable,
            mappings.Select(m => m.RoleId).Where(live.Contains).ToHashSet(),
            members, Snowflakes(linked), optedOut, holders, roster, grantedUsers);
    }

    private async Task<ulong?> ResolveSnowflake(ReconcileContext context, Guid userId,
        CancellationToken cancellationToken)
    {
        if (context.LinkedMembers.TryGetValue(userId, out var linked)) return linked;

        var grants = await _roles.GetGrantsForUser(userId, cancellationToken);
        return grants.FirstOrDefault(g => g.CommunityId == context.CommunityId)?.DiscordUserId;
    }

    private async Task<IReadOnlyCollection<ulong>?> CurrentRoles(ReconcileContext context,
        ulong discordUserId, CancellationToken cancellationToken)
    {
        if (context.Roster is { } roster)
            return roster.TryGetValue(discordUserId, out var held) ? held : null;
        return await _bot.GetMemberRoles(context.GuildId, discordUserId, cancellationToken);
    }

    private static Guid[] Candidates(ReconcileContext context, IEnumerable<Guid> granted) =>
        context.LinkedMembers.Keys.Concat(granted).Distinct().ToArray();

    private static bool IsMember(ReconcileContext context, Guid userId) =>
        context.Members.TryGetValue(userId, out var role) && role != CommunityRole.Banned;

    private static IReadOnlyDictionary<Guid, ulong> Snowflakes(IReadOnlyDictionary<Guid, string> linked)
    {
        var parsed = new Dictionary<Guid, ulong>();
        foreach (var (userId, raw) in linked)
            if (ulong.TryParse(raw, out var id))
                parsed[userId] = id;
        return parsed;
    }

    private sealed record MemberPlan(Guid UserId, ulong DiscordUserId, IReadOnlyList<ulong> Grant,
        IReadOnlyList<ulong> Revoke, IReadOnlyList<ulong> Blocked, bool Eligible, bool InServer,
        bool HoldsAnything = false)
    {
        public bool HasWork => Grant.Count > 0 || Revoke.Count > 0;
    }

    private sealed record EarnedRoles(IReadOnlyList<ulong> Assignable, IReadOnlyList<ulong> Blocked)
    {
        public static readonly EarnedRoles None =
            new(Array.Empty<ulong>(), Array.Empty<ulong>());
    }

    private static readonly IReadOnlySet<string> EmptyTitles =
        new HashSet<string>(StringComparer.Ordinal);

    private sealed record ReconcileContext(
        Guid CommunityId,
        ulong GuildId,
        IReadOnlyList<CommunityTitleRoleRecord> Mappings,
        IReadOnlySet<ulong> Assignable,
        IReadOnlySet<ulong> Managed,
        IReadOnlyDictionary<Guid, CommunityRole> Members,
        IReadOnlyDictionary<Guid, ulong> LinkedMembers,
        IReadOnlySet<Guid> OptedOut,
        IReadOnlyDictionary<Guid, IReadOnlySet<string>> HoldersByUser,
        IReadOnlyDictionary<ulong, IReadOnlyCollection<ulong>>? Roster,
        IReadOnlySet<Guid>? GrantedUsers);
}
