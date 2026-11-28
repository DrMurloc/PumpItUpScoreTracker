using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Web.Components;

public sealed record PeerBoardRequest(Guid ChartId, ChartLeaderboardScopes.LeaderboardScope Scope, Name? Community,
    Guid? Subject = null)
{
    public static PeerBoardRequest For(Guid chartId, PeerStandingSource source) => source.Kind switch
    {
        PeerSourceKind.Rivals => new PeerBoardRequest(chartId, ChartLeaderboardScopes.LeaderboardScope.Rivals, null),
        PeerSourceKind.CompetitiveLevel => new PeerBoardRequest(chartId,
            ChartLeaderboardScopes.LeaderboardScope.CompetitivePeers, null),
        PeerSourceKind.Pumbility => new PeerBoardRequest(chartId,
            ChartLeaderboardScopes.LeaderboardScope.PumbilityPeers, null),
        _ when source.IsWorld => new PeerBoardRequest(chartId, ChartLeaderboardScopes.LeaderboardScope.World, null),
        _ when source.IsRegional => new PeerBoardRequest(chartId, ChartLeaderboardScopes.LeaderboardScope.Region,
            null),
        _ => new PeerBoardRequest(chartId, ChartLeaderboardScopes.LeaderboardScope.Community,
            source.CommunityName == null ? null : Name.From(source.CommunityName))
    };
}
