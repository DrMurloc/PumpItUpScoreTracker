using ScoreTracker.SharedKernel.ValueTypes;
using LeaderboardScope = ScoreTracker.Web.Components.ChartLeaderboardScopes.LeaderboardScope;

namespace ScoreTracker.Web.Components.ChartDetails;

public sealed record BoardPick(LeaderboardScope Scope)
{
    public static BoardPick World { get; } = new(LeaderboardScope.World);

    public static BoardPick YourPeers { get; } = new(LeaderboardScope.World) { IsYourPeers = true };

    public Name? Community { get; init; }

    public Guid? Subject { get; init; }

    public bool IsSupplemented { get; init; }

    public bool IsYourPeers { get; init; }
}
