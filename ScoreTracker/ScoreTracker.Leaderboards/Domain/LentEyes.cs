using ScoreTracker.Domain.Models;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Leaderboards.Domain;

internal static class LentEyes
{
    public static PlayerAudience Lend(this PlayerAudience own, BorrowedEyes eyes)
    {
        return eyes switch
        {
            { Whose: WhoseEyes.You } => own,
            { Whose: WhoseEyes.Community, Community: { } community } when own.Communities.Contains(community) =>
                AVisitorAmong(community, own),
            _ => PlayerAudience.Anonymous
        };
    }

    private static PlayerAudience AVisitorAmong(Name community, PlayerAudience own)
    {
        IReadOnlyList<Name> shared = new[] { community };
        var members = own.SharedCommunitiesByMember.Where(member => member.Value.Contains(community))
            .Select(member => member.Key).Append(own.ViewerId!.Value);
        return new PlayerAudience(null, members.ToDictionary(member => member, _ => shared), new HashSet<Guid>());
    }
}
