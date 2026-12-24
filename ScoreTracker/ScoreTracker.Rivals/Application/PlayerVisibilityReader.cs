using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Rivals.Domain;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Rivals.Application;

internal sealed class PlayerVisibilityReader : IPlayerVisibilityReader
{
    private readonly ICommunityReader _communities;
    private readonly IRivalRepository _rivals;

    public PlayerVisibilityReader(ICommunityReader communities, IRivalRepository rivals)
    {
        _communities = communities;
        _rivals = rivals;
    }

    public async Task<PlayerAudience> GetAudience(Guid? viewerId, CancellationToken cancellationToken = default)
    {
        if (viewerId is not { } viewer) return PlayerAudience.Anonymous;

        var membersRead = _communities.GetUserCommunityMembers(viewer, cancellationToken);
        var rivalsRead = _rivals.GetRivalsOwnedBy(viewer, cancellationToken);
        await Task.WhenAll(membersRead, rivalsRead);

        var byCommunity = await membersRead;
        var byMember = new Dictionary<Guid, List<Name>>();
        foreach (var (community, members) in byCommunity)
        foreach (var member in members)
        {
            if (member == viewer) continue;
            if (!byMember.TryGetValue(member, out var names)) byMember[member] = names = new List<Name>();
            names.Add(community);
        }

        var rivalTargets = (await rivalsRead)
            .Where(e => e.TargetUserId != null)
            .Select(e => e.TargetUserId!.Value)
            .ToHashSet();

        return new PlayerAudience(viewer,
            byMember.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<Name>)kv.Value.OrderBy(n => n).ToArray()),
            rivalTargets)
        {
            Communities = byCommunity.Keys.Order().ToArray()
        };
    }
}
