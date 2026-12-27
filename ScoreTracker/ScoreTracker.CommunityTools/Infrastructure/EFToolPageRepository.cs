using Microsoft.EntityFrameworkCore;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Domain;
using ScoreTracker.CommunityTools.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;

namespace ScoreTracker.CommunityTools.Infrastructure;

internal sealed class EFToolPageRepository : IToolPageRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFToolPageRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<ToolPageFacts?> GetFacts(Guid toolId, CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var bans = database.Set<ToolMakerBanEntity>();
        var clicks = database.Set<ToolActivityEntity>()
            .Where(a => a.EventType == nameof(ToolActivityKind.DirectoryClicked));
        return await database.Set<ToolEntity>()
            .Where(t => t.Id == toolId)
            .Select(t => new ToolPageFacts(
                bans.Any(b => b.UserId == t.OwnerUserId),
                t.OutboundHeaderName,
                !string.IsNullOrWhiteSpace(t.OutboundHeaderValue),
                !string.IsNullOrWhiteSpace(t.WebhookVerificationSecretHash),
                clicks.Where(a => a.ToolId == t.Id).Sum(a => a.Count)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ToolNameRecord>> GetNamesOwnedBy(Guid ownerUserId,
        CancellationToken cancellationToken = default)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<ToolEntity>()
                .Where(t => t.OwnerUserId == ownerUserId)
                .OrderBy(t => t.CreatedAt)
                .Select(t => new { t.Id, t.Name, t.Visibility })
                .ToArrayAsync(cancellationToken))
            .Select(t => new ToolNameRecord(t.Id, t.Name, Enum.Parse<ToolVisibility>(t.Visibility)))
            .ToArray();
    }
}
