using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Rivals.Contracts;

[ExcludeFromCodeCoverage]
public sealed record ScoresAmongPeers(
    IReadOnlyDictionary<PhoenixScore, PeerStanding> Standings,
    MiddleScore? HalfHave,
    PlayerAhead? JustAhead)
{
    public static ScoresAmongPeers None { get; } = new(new Dictionary<PhoenixScore, PeerStanding>(), null, null);
}

[ExcludeFromCodeCoverage]
public sealed record PlayerAhead(Guid? UserId, string Name, Uri? Avatar, PhoenixScore Score, bool IsRival, bool IsClubmate)
{
    public PhoenixScore ScoreToPass => Score + 1;
}
