using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record CommunityLeaderboardRecord(Name PlayerName, bool IsPublic, Uri ProfileImage, Guid UserId,
        Rating TotalRating,
        DifficultyLevel HighestLevel, int ClearCount,
        double CoOpRating,
        PhoenixScore CoOpScore, double SkillRating, PhoenixScore SkillScore, double SkillLevel,
        double SinglesRating, PhoenixScore SinglesScore, double SinglesLevel, double DoublesRating,
        PhoenixScore DoublesScore, double DoublesLevel, double CompetitiveLevel, double SinglesCompetitiveLevel,
        double DoublesCompetitiveLevel,
        LegacyScoreTotals? Legacy = null)
    {
        public static CommunityLeaderboardRecord ForLegacy(Name playerName, bool isPublic, Uri profileImage,
            Guid userId, LegacyScoreTotals totals)
        {
            return new CommunityLeaderboardRecord(playerName, isPublic, profileImage, userId,
                Rating.Min, DifficultyLevel.Min, totals.Passed,
                0, PhoenixScore.Min, 0, PhoenixScore.Min, 0,
                0, PhoenixScore.Min, 0, 0,
                PhoenixScore.Min, 0, 0, 0, 0,
                totals);
        }
    }
}
