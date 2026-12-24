using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Contracts;

public static class MixBoards
{
    public static bool HasBoard(this MixEnum mix, LeaderboardKind board)
    {
        return board.IsOn(mix);
    }
}
