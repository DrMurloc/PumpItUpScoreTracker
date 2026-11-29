namespace ScoreTracker.ScoreLedger.Contracts;

[ExcludeFromCodeCoverage]
public sealed record LevelScorePopulation(
    int Level,
    int Total,
    int Below900k,
    int From900k,
    int From950k,
    int From970k,
    int From980k,
    int From990k,
    int From995k);
