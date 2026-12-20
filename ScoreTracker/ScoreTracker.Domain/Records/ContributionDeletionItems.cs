namespace ScoreTracker.Domain.Records;

[Flags]
public enum ContributionDeletionItems
{
    None = 0,
    ChartDifficultyRatings = 2,
    ChartPreferenceRatings = 4,
    CoOpRatings = 8,
    WeeklyAndDailyStep = 16,
    TournamentResults = 32,
    CommunityMemberships = 64,

    Everything = ChartDifficultyRatings | ChartPreferenceRatings | CoOpRatings |
                 WeeklyAndDailyStep | TournamentResults | CommunityMemberships
}
