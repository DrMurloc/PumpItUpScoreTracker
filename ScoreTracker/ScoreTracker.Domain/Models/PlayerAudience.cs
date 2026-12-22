using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models;

public sealed record PlayerAudience(
    Guid? ViewerId,
    IReadOnlyDictionary<Guid, IReadOnlyList<Name>> SharedCommunitiesByMember,
    IReadOnlySet<Guid> RivalTargetIds)
{
    public static PlayerAudience Anonymous { get; } = new(null,
        new Dictionary<Guid, IReadOnlyList<Name>>(), new HashSet<Guid>());

    public IReadOnlyList<Name> Communities { get; init; } = Array.Empty<Name>();

    public IReadOnlySet<Guid> VisibleUserIds { get; } = Build(ViewerId, SharedCommunitiesByMember, RivalTargetIds);

    private static IReadOnlySet<Guid> Build(Guid? viewerId,
        IReadOnlyDictionary<Guid, IReadOnlyList<Name>> sharedCommunitiesByMember, IReadOnlySet<Guid> rivalTargetIds)
    {
        var set = new HashSet<Guid>(sharedCommunitiesByMember.Keys);
        set.UnionWith(rivalTargetIds);
        if (viewerId is { } viewer) set.Add(viewer);
        return set;
    }

    public PlayerVisibility Describe(Guid targetId, bool targetIsPublic)
    {
        var isYou = ViewerId == targetId;
        var isRival = RivalTargetIds.Contains(targetId);
        var shared = SharedCommunitiesByMember.TryGetValue(targetId, out var communities)
            ? communities
            : Array.Empty<Name>();
        var canView = isYou || targetIsPublic || isRival || shared.Count > 0;
        return new PlayerVisibility(canView, isYou, targetIsPublic, isRival, shared);
    }
}
