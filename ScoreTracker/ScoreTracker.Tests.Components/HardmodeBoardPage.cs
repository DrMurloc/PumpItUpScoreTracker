using System;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.Components;

internal static class HardmodeBoardPage
{
    public static LeaderboardPage Of(LeaderboardKind board, int? place, int players, PlayerFigures? yours = null)
    {
        return new LeaderboardPage(new LeaderboardsSummary(new DateTimeOffset(2026, 12, 23, 9, 0, 0, TimeSpan.Zero), players),
            new[] { board }, board, LeaderboardFilter.Everyone, Array.Empty<LeaderboardRow>(), players, 1, 1,
            place is { } yourPlace ? new LeaderboardStanding(yourPlace, 1) : null, null, Array.Empty<Name>(),
            new BoardsSoFar(0, 0)) { Yours = yours };
    }
}
