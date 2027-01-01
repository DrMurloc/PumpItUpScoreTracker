using Microsoft.EntityFrameworkCore;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class EFToolRepository : IToolRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFToolRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<Tool?> GetTool(Guid toolId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entity = await database.Set<ToolEntity>().FirstOrDefaultAsync(t => t.Id == toolId, cancellationToken);
        if (entity is null) return null;

        var mixIds = await database.Set<ToolMixSubscriptionEntity>()
            .Where(m => m.ToolId == toolId).Select(m => m.MixId).ToArrayAsync(cancellationToken);
        return Map(entity, mixIds);
    }

    public async Task<IReadOnlyList<Tool>> GetToolsOwnedBy(Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        return await LoadTools(t => t.OwnerUserId == ownerUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<Tool>> GetAllTools(CancellationToken cancellationToken = default)
    {
        return await LoadTools(_ => true, cancellationToken);
    }

    public async Task<IReadOnlyList<Tool>> GetToolsByVisibility(ToolVisibility visibility,
        CancellationToken cancellationToken = default)
    {
        var name = visibility.ToString();
        return await LoadTools(t => t.Visibility == name, cancellationToken);
    }

    public async Task<int> CountByVisibility(ToolVisibility visibility, CancellationToken cancellationToken = default)
    {
        var name = visibility.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolEntity>().CountAsync(t => t.Visibility == name, cancellationToken);
    }

    public async Task<IReadOnlyList<ToolInBriefRecord>> GetAllInBrief(CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolEntity>().OrderBy(t => t.Name).Select(t => new ToolInBriefRecord(t.Name, t.Description)).ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetNames(IReadOnlyCollection<Guid> toolIds,
        CancellationToken cancellationToken = default)
    {
        if (toolIds.Count == 0) return new Dictionary<Guid, string>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolEntity>().Where(t => toolIds.Contains(t.Id))
            .ToDictionaryAsync(t => t.Id, t => t.Name, cancellationToken);
    }

    public async Task Save(Tool tool, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await Hold(database.Set<ToolEntity>().Where(t => t.Id == tool.Id), cancellationToken);
        await Write(database, tool, mayEnterSessionMode: false, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<int> SaveUnlessConnected(Tool tool, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        if (await Hold(database.Set<ToolEntity>().Where(t => t.Id == tool.Id), cancellationToken) == 0)
            throw new ToolNotFoundException();

        var connected = await database.Set<ToolShareEntity>()
            .CountAsync(s => s.ToolId == tool.Id && s.RevokedAt == null && s.UserId != tool.OwnerUserId,
                cancellationToken);
        if (connected > 0) return connected;

        await Write(database, tool, mayEnterSessionMode: true, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return 0;
    }

    public async Task<bool> SaveVerification(Tool tool, string secretHash,
        CancellationToken cancellationToken = default)
    {
        var url = tool.WebhookUrl?.ToString();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolEntity>()
            .Where(t => t.Id == tool.Id && t.WebhookUrl == url && t.WebhookVerificationSecretHash == secretHash)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.WebhookUrlVerifiedAt, tool.WebhookUrlVerifiedAt),
                cancellationToken) > 0;
    }

    private static Task<int> Hold(IQueryable<ToolEntity> tool, CancellationToken cancellationToken)
    {
        return tool.ExecuteUpdateAsync(s => s.SetProperty(t => t.WebhookMode, t => t.WebhookMode), cancellationToken);
    }

    private static async Task Write(ChartAttemptDbContext database, Tool tool, bool mayEnterSessionMode,
        CancellationToken cancellationToken)
    {
        var entity = await database.Set<ToolEntity>().FirstOrDefaultAsync(t => t.Id == tool.Id, cancellationToken);
        if (entity is null)
        {
            entity = new ToolEntity { Id = tool.Id, OwnerUserId = tool.OwnerUserId, CreatedAt = tool.CreatedAt };
            await database.Set<ToolEntity>().AddAsync(entity, cancellationToken);
        }
        else if (!mayEnterSessionMode && tool.WebhookMode == WebhookMode.PiuGameSession
                                      && entity.WebhookMode != nameof(WebhookMode.PiuGameSession))
            throw new ToolWebhookModeException(
                "The deliveries of this tool changed at the same moment, so nothing was saved. Try again.");

        entity.Name = tool.Name.ToString();
        entity.Description = tool.Description;
        entity.Url = tool.Url?.ToString();
        entity.Visibility = tool.Visibility.ToString();
        entity.Kind = tool.Kind.ToString();
        entity.AcceptsAllToolsShare = tool.AcceptsAllToolsShare;
        entity.WebhookMode = tool.WebhookMode.ToString();
        entity.WebhookUrl = tool.WebhookUrl?.ToString();
        entity.ApprovedAt = tool.ApprovedAt;
        entity.RejectionReason = tool.RejectionReason;
        entity.WebhookUrlVerifiedAt = tool.WebhookUrlVerifiedAt;
        entity.RepositoryUrl = tool.RepositoryUrl?.ToString();
        entity.RepositoryOwner = tool.RepositoryOwner;
        entity.AgreedToRulesAt = tool.AgreedToRulesAt;

        var wanted = tool.Mixes.Select(MixIds.For).ToHashSet();
        var existing = await database.Set<ToolMixSubscriptionEntity>()
            .Where(m => m.ToolId == tool.Id).ToArrayAsync(cancellationToken);
        database.Set<ToolMixSubscriptionEntity>().RemoveRange(existing.Where(e => !wanted.Contains(e.MixId)));
        var have = existing.Select(e => e.MixId).ToHashSet();
        await database.Set<ToolMixSubscriptionEntity>().AddRangeAsync(
            wanted.Where(m => !have.Contains(m))
                .Select(m => new ToolMixSubscriptionEntity { Id = Guid.NewGuid(), ToolId = tool.Id, MixId = m }),
            cancellationToken);

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> MoveTools(Guid fromUserId, Guid toUserId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var toolIds = await database.Set<ToolEntity>()
            .Where(t => t.OwnerUserId == fromUserId).Select(t => t.Id).ToArrayAsync(cancellationToken);

        await database.Set<ToolEntity>().Where(t => toolIds.Contains(t.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.OwnerUserId, toUserId), cancellationToken);
        return toolIds;
    }

    public async Task DeleteTool(Guid toolId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ToolMixSubscriptionEntity>().Where(m => m.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ToolInviteCodeEntity>().Where(i => i.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ToolShareEntity>().Where(s => s.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ToolBlockEntity>().Where(b => b.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ToolApiKeyEntity>().Where(k => k.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<WebhookDeliveryEntity>().Where(d => d.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ToolActivityEntity>().Where(a => a.ToolId == toolId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.Set<ToolEntity>().Where(t => t.Id == toolId).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<Guid?> GetOwnerId(Guid toolId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolEntity>().Where(t => t.Id == toolId)
            .Select(t => (Guid?)t.OwnerUserId).FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ToolShareRecord>> GetSharesForTool(Guid toolId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ToolShareEntity>()
            .Where(s => s.ToolId == toolId && s.RevokedAt == null)
            .ToArrayAsync(cancellationToken)).Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<ToolShareRecord>> GetSharesForUser(Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ToolShareEntity>()
            .Where(s => s.UserId == userId && s.RevokedAt == null)
            .ToArrayAsync(cancellationToken)).Select(Map).ToArray();
    }

    public async Task GrantShare(Guid toolId, Guid userId, ShareSource source, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await Grant(database, toolId, userId, source, at, cancellationToken);
    }

    public async Task<bool> Connect(Guid toolId, Guid userId, bool acceptsSession, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var asAgreed = database.Set<ToolEntity>().Where(t => t.Id == toolId)
            .Where(t => acceptsSession || t.WebhookMode != nameof(WebhookMode.PiuGameSession));
        if (await Hold(asAgreed, cancellationToken) == 0) return false;

        await Grant(database, toolId, userId, ShareSource.Direct, at, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static async Task Grant(ChartAttemptDbContext database, Guid toolId, Guid userId, ShareSource source,
        DateTimeOffset at, CancellationToken cancellationToken)
    {
        var existing = await database.Set<ToolShareEntity>()
            .FirstOrDefaultAsync(s => s.ToolId == toolId && s.UserId == userId, cancellationToken);

        if (existing is null)
            await database.Set<ToolShareEntity>().AddAsync(new ToolShareEntity
            {
                Id = Guid.NewGuid(), ToolId = toolId, UserId = userId,
                Source = source.ToString(), GrantedAt = at
            }, cancellationToken);
        else
        {
            existing.RevokedAt = null;
            existing.Source = source.ToString();
            existing.GrantedAt = at;
        }

        await database.Set<ToolBlockEntity>().Where(b => b.ToolId == toolId && b.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeShare(Guid toolId, Guid userId, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ToolShareEntity>()
            .Where(s => s.ToolId == toolId && s.UserId == userId && s.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.RevokedAt, at), cancellationToken);
    }

    public async Task BlockTool(Guid toolId, Guid userId, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        if (!await database.Set<ToolBlockEntity>()
                .AnyAsync(b => b.ToolId == toolId && b.UserId == userId, cancellationToken))
            await database.Set<ToolBlockEntity>().AddAsync(new ToolBlockEntity
            {
                Id = Guid.NewGuid(), ToolId = toolId, UserId = userId, BlockedAt = at
            }, cancellationToken);

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task UnblockTool(Guid toolId, Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        await database.Set<ToolBlockEntity>().Where(b => b.ToolId == toolId && b.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<bool> GetShareWithAllTools(Guid userId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var preference = await database.Set<ToolSharePreferenceEntity>()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);
        return preference?.ShareWithAllTools ?? false;
    }

    public async Task SetShareWithAllTools(Guid userId, bool share, DateTimeOffset at,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var preference = await database.Set<ToolSharePreferenceEntity>()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (preference is null)
            await database.Set<ToolSharePreferenceEntity>().AddAsync(new ToolSharePreferenceEntity
            {
                UserId = userId, ShareWithAllTools = share, SetAt = at
            }, cancellationToken);
        else
        {
            preference.ShareWithAllTools = share;
            preference.SetAt = at;
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<ToolsReaching> GetToolsReaching(Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var direct = await database.Set<ToolShareEntity>()
            .Where(s => s.UserId == userId && s.RevokedAt == null)
            .Select(s => s.ToolId).ToArrayAsync(cancellationToken);

        if (!await ShareWithAllTools(database, userId, cancellationToken))
            return new ToolsReaching(direct, Array.Empty<PooledTool>());

        var blocked = (await database.Set<ToolBlockEntity>()
            .Where(b => b.UserId == userId).Select(b => b.ToolId).ToArrayAsync(cancellationToken)).ToHashSet();

        var candidates = await TakingEverybody(database.Set<ToolEntity>())
            .Select(t => new PooledTool(t.Id, t.OwnerUserId))
            .ToArrayAsync(cancellationToken);

        var banned = await BannedOwners(database, candidates.Select(t => t.OwnerUserId), cancellationToken);
        var pooled = candidates
            .Where(t => !banned.Contains(t.OwnerUserId))
            .Where(t => !blocked.Contains(t.ToolId))
            .ToArray();

        return new ToolsReaching(direct, pooled) { SharesWithAllTools = true };
    }

    public async Task<IReadOnlyList<Guid>> GetReadablePlayerIds(Guid toolId, bool takesPlayers,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var tool = await database.Set<ToolEntity>().FirstOrDefaultAsync(t => t.Id == toolId, cancellationToken);
        if (tool is null) return Array.Empty<Guid>();

        if ((await BannedOwners(database, new[] { tool.OwnerUserId }, cancellationToken)).Count > 0)
            return Array.Empty<Guid>();

        var direct = await database.Set<ToolShareEntity>()
            .Where(s => s.ToolId == toolId && s.RevokedAt == null)
            .Select(s => s.UserId).ToArrayAsync(cancellationToken);

        if (!takesPlayers
            || !tool.AcceptsAllToolsShare
            || tool.WebhookMode == nameof(WebhookMode.PiuGameSession)
            || tool.Kind == nameof(ToolKind.ListingOnly))
            return direct.Distinct().ToArray();

        var blocked = await database.Set<ToolBlockEntity>()
            .Where(b => b.ToolId == toolId).Select(b => b.UserId).ToArrayAsync(cancellationToken);
        var pool = await database.Set<ToolSharePreferenceEntity>()
            .Where(p => p.ShareWithAllTools).Select(p => p.UserId).ToArrayAsync(cancellationToken);

        return direct.Union(pool.Except(blocked)).Distinct().ToArray();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountPlayersOf(IReadOnlyCollection<Guid> toolIds,
        CancellationToken cancellationToken = default)
    {
        if (toolIds.Count == 0) return new Dictionary<Guid, int>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var takingEverybody = TakingEverybody(database.Set<ToolEntity>());
        return await database.Set<ToolEntity>()
            .Where(t => toolIds.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                Players = database.Set<ToolMakerBanEntity>().Any(b => b.UserId == t.OwnerUserId)
                    ? 0
                    : database.Set<ToolShareEntity>()
                        .Where(s => s.ToolId == t.Id && s.RevokedAt == null)
                        .Select(s => s.UserId)
                        .Union(database.Set<ToolSharePreferenceEntity>()
                            .Where(p => p.ShareWithAllTools && takingEverybody.Any(open => open.Id == t.Id))
                            .Where(p => !database.Set<ToolBlockEntity>()
                                .Any(b => b.ToolId == t.Id && b.UserId == p.UserId))
                            .Select(p => p.UserId))
                        .Count(userId => userId != t.OwnerUserId)
            })
            .ToDictionaryAsync(t => t.Id, t => t.Players, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountKeysFor(IReadOnlyCollection<Guid> toolIds,
        DateTimeOffset asOf, CancellationToken cancellationToken = default)
    {
        if (toolIds.Count == 0) return new Dictionary<Guid, int>();

        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<ToolApiKeyEntity>()
            .Where(k => toolIds.Contains(k.ToolId))
            .Where(k => k.RevokedAt == null && (k.ExpiresAt == null || k.ExpiresAt > asOf))
            .GroupBy(k => k.ToolId)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);
    }

    private static IQueryable<ToolEntity> TakingEverybody(IQueryable<ToolEntity> tools)
    {
        return tools
            .Where(t => t.AcceptsAllToolsShare)
            .Where(t => t.WebhookMode != nameof(WebhookMode.PiuGameSession))
            .Where(t => t.Kind != nameof(ToolKind.ListingOnly));
    }

    private static async Task<IReadOnlySet<Guid>> BannedOwners(ChartAttemptDbContext database,
        IEnumerable<Guid> ownerUserIds, CancellationToken cancellationToken)
    {
        var ids = ownerUserIds.Distinct().ToArray();
        if (ids.Length == 0) return new HashSet<Guid>();

        return (await database.Set<ToolMakerBanEntity>()
            .Where(b => ids.Contains(b.UserId))
            .Select(b => b.UserId)
            .ToArrayAsync(cancellationToken)).ToHashSet();
    }

    private static async Task<bool> ShareWithAllTools(ChartAttemptDbContext database, Guid userId,
        CancellationToken cancellationToken)
    {
        return await database.Set<ToolSharePreferenceEntity>()
            .AnyAsync(p => p.UserId == userId && p.ShareWithAllTools, cancellationToken);
    }

    private async Task<IReadOnlyList<Tool>> LoadTools(
        System.Linq.Expressions.Expression<Func<ToolEntity, bool>> predicate,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var entities = await database.Set<ToolEntity>().Where(predicate).ToArrayAsync(cancellationToken);
        var ids = entities.Select(e => e.Id).ToArray();
        var mixes = (await database.Set<ToolMixSubscriptionEntity>()
                .Where(m => ids.Contains(m.ToolId)).ToArrayAsync(cancellationToken))
            .GroupBy(m => m.ToolId)
            .ToDictionary(g => g.Key, g => g.Select(m => m.MixId).ToArray());

        return entities
            .Select(e => Map(e, mixes.TryGetValue(e.Id, out var ids2) ? ids2 : Array.Empty<Guid>()))
            .ToArray();
    }

    private static ToolShareRecord Map(ToolShareEntity entity)
    {
        return new ToolShareRecord(entity.ToolId, entity.UserId,
            Enum.Parse<ShareSource>(entity.Source), entity.GrantedAt);
    }

    private static Tool Map(ToolEntity entity, IReadOnlyCollection<Guid> mixIds)
    {
        return Tool.Rehydrate(entity.Id, entity.OwnerUserId, Name.From(entity.Name), entity.Description,
            entity.Url is null ? null : new Uri(entity.Url),
            Enum.Parse<ToolVisibility>(entity.Visibility),
            entity.AcceptsAllToolsShare,
            Enum.Parse<WebhookMode>(entity.WebhookMode),
            entity.WebhookUrl is null ? null : new Uri(entity.WebhookUrl),
            mixIds.Where(MixIds.IsKnown).Select(MixIds.ToEnum),
            entity.CreatedAt, entity.ApprovedAt, entity.RejectionReason, entity.WebhookUrlVerifiedAt,
            entity.RepositoryUrl is null ? null : new Uri(entity.RepositoryUrl),
            entity.RepositoryOwner, entity.AgreedToRulesAt,
            string.IsNullOrEmpty(entity.Kind) ? ToolKind.Integrated : Enum.Parse<ToolKind>(entity.Kind));
    }
}
