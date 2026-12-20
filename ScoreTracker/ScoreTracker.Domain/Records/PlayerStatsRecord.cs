using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record PlayerStatsRecord(Guid UserId, Rating TotalRating, DifficultyLevel HighestLevel,
        int ClearCount,
        double CoOpRating,
        PhoenixScore CoOpScore, double SkillRating, PhoenixScore SkillScore, double SkillLevel,
        double SinglesRating, PhoenixScore SinglesScore, double SinglesLevel, double DoublesRating,
        PhoenixScore DoublesScore, double DoublesLevel, double CompetitiveLevel, double SinglesCompetitiveLevel,
        double DoublesCompetitiveLevel,
        int? EstimatedPumbilityRank = null,
        int? EstimatedSinglesPumbilityRank = null,
        int? EstimatedDoublesPumbilityRank = null,
        DateTimeOffset? PumbilityBoardAsOf = null,
        double TotalPumbility = 0)
    {
    }
}
