using Microsoft.EntityFrameworkCore;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Communities.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Infrastructure;

internal sealed class EFCommunityHighlightRepository : ICommunityHighlightRepository
{
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFCommunityHighlightRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    {
        _factory = factory;
    }

    public async Task AddForUserCommunities(Guid eventId, Guid userId, MixEnum mix, DateTimeOffset occurredAt,
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        if (await database.Set<CommunityHighlightEntity>().AnyAsync(h => h.EventId == eventId, cancellationToken))
            return;
        var communityIds = await database.Set<CommunityMembershipEntity>()
            .Where(m => m.UserId == userId)
            .Select(m => m.CommunityId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        if (communityIds.Length == 0) return;

        var mixId = MixIds.For(mix);
        var rows = communityIds.Select(communityId => new CommunityHighlightEntity
        {
            Id = Guid.NewGuid(),
            EventId = eventId,
            CommunityId = communityId,
            UserId = userId,
            MixId = mixId,
            OccurredAt = occurredAt
        });
        await database.Set<CommunityHighlightEntity>().AddRangeAsync(rows, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetVisibleEventIds(Guid requestingUserId,
        IReadOnlyCollection<Name> communityNames, bool showsPlaces, MixEnum mix, int take, CancellationToken cancellationToken)
    {
        if (communityNames.Count == 0 || take <= 0) return Array.Empty<Guid>();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var mixId = MixIds.For(mix);
        var nameStrings = communityNames.Select(n => n.ToString()).ToArray();
        var hidden = showsPlaces
            ? Array.Empty<string>()
            : Places.All.Where(place => !place.IsCountry)
                .SelectMany(place => new[] { place.Name, Places.NameUntilLive(place.Name) }).ToArray();

        var fetched = await (
                from highlight in database.Set<CommunityHighlightEntity>()
                where highlight.MixId == mixId
                join community in database.Set<CommunityEntity>() on highlight.CommunityId equals community.Id
                where nameStrings.Contains(community.Name)
                      && !(community.IsRegional && hidden.Contains(community.Name))
                join requesterMembership in database.Set<CommunityMembershipEntity>()
                    on new { highlight.CommunityId, UserId = requestingUserId }
                    equals new { requesterMembership.CommunityId, requesterMembership.UserId }
                orderby highlight.OccurredAt descending
                select highlight.EventId)
            .Take(Math.Max(take * 5, 100))
            .ToArrayAsync(cancellationToken);

        return fetched.Distinct().Take(take).ToArray();
    }

    public async Task<IReadOnlyList<Guid>> GetEventsSharedWith(Guid reader, IReadOnlyCollection<Guid> winners,
        MixEnum mix, DateTimeOffset since, CancellationToken cancellationToken)
    {
        if (winners.Count == 0) return Array.Empty<Guid>();
        var mixId = MixIds.For(mix);
        var banned = nameof(CommunityRole.Banned);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var members = database.Set<CommunityMembershipEntity>().Where(m => m.Role != banned);
        return await database.Set<CommunityHighlightEntity>()
            .Where(h => h.MixId == mixId && h.OccurredAt >= since && EF.Parameter(winners).Contains(h.UserId)
                        && members.Any(m => m.CommunityId == h.CommunityId && m.UserId == reader)
                        && members.Any(m => m.CommunityId == h.CommunityId && m.UserId == h.UserId))
            .Select(h => h.EventId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    public async Task<int> PurgeBefore(DateTimeOffset cutoff, CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<CommunityHighlightEntity>()
            .Where(h => h.OccurredAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LegacyHighlightPayload>> GetLegacyPayloads(
        CancellationToken cancellationToken)
    {
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var rows = await database.Set<CommunityHighlightEntity>()
            .AsNoTracking()
            .Where(h => h.Payload != "")
            .Select(h => new
            {
                h.EventId, h.UserId, h.MixId, h.OccurredAt, h.SessionId, h.Payload, h.SchemaVersion
            })
            .ToArrayAsync(cancellationToken);

        return rows
            .GroupBy(r => r.EventId)
            .Select(g => g.First())
            .Where(r => MixIds.IsKnown(r.MixId))
            .Select(r => new LegacyHighlightPayload(r.EventId, r.UserId, MixIds.ToEnum(r.MixId), r.OccurredAt,
                r.SessionId, r.Payload, r.SchemaVersion))
            .ToArray();
    }
}
