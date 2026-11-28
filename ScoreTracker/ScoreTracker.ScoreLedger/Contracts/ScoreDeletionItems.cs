namespace ScoreTracker.ScoreLedger.Contracts;

[Flags]
public enum ScoreDeletionItems
{
    None = 0,

    BestScores = 1,

    PlayHistory = 2,

    RatingHistory = 4,

    Highlights = 8,

    Milestones = 16,

    Everything = BestScores | PlayHistory | RatingHistory | Highlights | Milestones
}
